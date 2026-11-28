using Microsoft.EntityFrameworkCore;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Operations;
using TracePass.Domain.Entities;
using TracePass.Domain.Rules;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public DashboardService(ApplicationDbContext dbContext, ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var productsQuery = _dbContext.Products.AsNoTracking().AsQueryable();
        var certsQuery = _dbContext.Certificates.AsNoTracking().AsQueryable();
        var recallsQuery = _dbContext.Recalls.AsNoTracking().AsQueryable();
        var incidentsQuery = _dbContext.Incidents.AsNoTracking().AsQueryable();

        if (!_currentUser.IsAdministrator && !_currentUser.IsInRole(TracePassRoles.Auditor))
        {
            var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
            if (!orgId.HasValue)
            {
                return new DashboardSummaryDto();
            }

            if (_currentUser.IsInRole(TracePassRoles.Manufacturer))
            {
                productsQuery = productsQuery.Where(p => p.ManufacturerOrgId == orgId.Value);
                certsQuery = certsQuery.Where(c =>
                    c.OrganizationId == orgId.Value ||
                    (c.Product != null && c.Product.ManufacturerOrgId == orgId.Value));
                recallsQuery = recallsQuery.Where(r => r.Product != null && r.Product.ManufacturerOrgId == orgId.Value);
                incidentsQuery = incidentsQuery.Where(i => i.Product != null && i.Product.ManufacturerOrgId == orgId.Value);
            }
            else if (_currentUser.IsInRole(TracePassRoles.Supplier))
            {
                productsQuery = productsQuery.Where(p => p.Materials.Any(m => m.SupplierOrgId == orgId.Value));
                certsQuery = certsQuery.Where(c => c.OrganizationId == orgId.Value);
                recallsQuery = recallsQuery.Where(r => r.Notices.Any(n => n.OrganizationId == orgId.Value));
                incidentsQuery = incidentsQuery.Where(_ => false);
            }
            else
            {
                productsQuery = productsQuery.Where(p => p.PassportStatus == PassportStatus.Published);
                certsQuery = certsQuery.Where(_ => false);
                recallsQuery = recallsQuery.Where(r => r.Notices.Any(n => n.OrganizationId == orgId.Value));
                incidentsQuery = incidentsQuery.Where(_ => false);
            }
        }

        var products = await productsQuery
            .Select(p => new { p.Id, p.PassportStatus, p.ComplianceStatus, p.CreatedAt })
            .ToListAsync(cancellationToken);

        var totalPassports = products.Count;
        var compliantCount = products.Count(p => p.ComplianceStatus == ComplianceStatus.Compliant);
        var warningCount = products.Count(p => p.ComplianceStatus == ComplianceStatus.Warning);
        var nonCompliantCount = products.Count(p => p.ComplianceStatus == ComplianceStatus.NonCompliant);
        var notEvaluatedCount = products.Count(p => p.ComplianceStatus == ComplianceStatus.NotEvaluated);

        var compliantPercentage = totalPassports == 0
            ? 0m
            : Math.Round((decimal)compliantCount / totalPassports * 100m, 1);

        var now = DateTimeOffset.UtcNow;
        var horizon = now.AddDays(CertificateExpiryRules.DefaultExpiringSoonDays);

        var expiringCerts = await certsQuery.CountAsync(c => c.ExpiryDate > now && c.ExpiryDate <= horizon, cancellationToken);
        var expiredCerts = await certsQuery.CountAsync(c => c.ExpiryDate <= now, cancellationToken);
        var openRecalls = await recallsQuery.CountAsync(r => r.Status == RecallStatus.Open, cancellationToken);
        var openIncidents = await incidentsQuery.CountAsync(i => i.Status != IncidentStatus.Resolved, cancellationToken);

        var productIds = products.Select(p => p.Id).ToList();
        var approvedReviews = await _dbContext.ComplianceReviews
            .AsNoTracking()
            .Where(r => productIds.Contains(r.ProductId) && r.Decision == ReviewDecision.Approved)
            .Select(r => new { r.ProductId, r.ReviewedAt })
            .ToListAsync(cancellationToken);

        var productCreatedMap = products.ToDictionary(p => p.Id, p => p.CreatedAt);
        var approvalDurations = approvedReviews
            .Where(r => productCreatedMap.ContainsKey(r.ProductId))
            .Select(r => Math.Max(0, (r.ReviewedAt - productCreatedMap[r.ProductId]).TotalDays))
            .ToList();

        var avgApprovalDays = approvalDurations.Count == 0 ? 0.0 : Math.Round(approvalDurations.Average(), 1);

        var monthlyApprovals = Enumerable.Range(0, 6)
            .Select(offset => now.AddMonths(-5 + offset))
            .Select(monthDate =>
            {
                var count = approvedReviews.Count(r =>
                    r.ReviewedAt.Year == monthDate.Year &&
                    r.ReviewedAt.Month == monthDate.Month);
                return new MonthlyApprovalPointDto
                {
                    Month = monthDate.ToString("MMM"),
                    Approvals = count
                };
            })
            .ToList();

        return new DashboardSummaryDto
        {
            TotalPassports = totalPassports,
            PublishedPassports = products.Count(p => p.PassportStatus == PassportStatus.Published),
            CompliantPercentage = compliantPercentage,
            ExpiringCertificates = expiringCerts,
            ExpiredCertificates = expiredCerts,
            AverageTimeToApprovalDays = avgApprovalDays,
            OpenRecalls = openRecalls,
            OpenIncidents = openIncidents,
            PendingReviews = products.Count(p => p.PassportStatus is PassportStatus.Submitted or PassportStatus.UnderReview),
            CorrectionsRequested = products.Count(p => p.PassportStatus == PassportStatus.CorrectionsRequested),
            ComplianceBreakdown = new ComplianceBreakdownDto
            {
                Compliant = compliantCount,
                Warning = warningCount,
                NonCompliant = nonCompliantCount,
                NotEvaluated = notEvaluatedCount
            },
            MonthlyApprovals = monthlyApprovals
        };
    }
}
