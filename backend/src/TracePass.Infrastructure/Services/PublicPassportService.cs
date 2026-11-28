using Microsoft.EntityFrameworkCore;
using TracePass.Application.Public;
using TracePass.Domain.Entities;
using TracePass.Domain.Rules;
using TracePass.Infrastructure.Data;

namespace TracePass.Infrastructure.Services;

public class PublicPassportService : IPublicPassportService
{
    private readonly ApplicationDbContext _dbContext;

    public PublicPassportService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PublicPassportDto?> GetByPassportCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var normalizedCode = code.Trim().ToUpperInvariant();

        var product = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.ManufacturerOrg)
            .Include(p => p.Materials).ThenInclude(m => m.Material)
            .Include(p => p.Claims)
            .Include(p => p.SustainabilityInfo)
            .FirstOrDefaultAsync(
                p => p.PassportCode == normalizedCode &&
                     p.PassportStatus == PassportStatus.Published,
                cancellationToken);

        if (product is null)
        {
            return null;
        }

        var supplierIds = product.Materials.Select(m => m.SupplierOrgId).Distinct().ToList();
        var materialIds = product.Materials.Select(m => m.MaterialId).Distinct().ToList();
        var utcNow = DateTimeOffset.UtcNow;

        var verifiedCerts = await _dbContext.Certificates
            .AsNoTracking()
            .Where(c =>
                c.VerificationStatus == VerificationStatus.Verified &&
                (c.ProductId == product.Id ||
                 c.OrganizationId == product.ManufacturerOrgId ||
                 (c.MaterialId.HasValue && materialIds.Contains(c.MaterialId.Value)) ||
                 supplierIds.Contains(c.OrganizationId)))
            .OrderBy(c => c.CertType)
            .ToListAsync(cancellationToken);

        var stages = await _dbContext.SupplyChainEvents
            .AsNoTracking()
            .Where(e => e.ProductId == product.Id)
            .OrderBy(e => e.EventDate)
            .Select(e => new PublicSupplyChainStageDto
            {
                Stage = e.EventType.ToString(),
                Location = e.Location,
                EventDate = e.EventDate
            })
            .ToListAsync(cancellationToken);

        var verifiedOn = await _dbContext.ComplianceReviews
            .AsNoTracking()
            .Where(r => r.ProductId == product.Id && r.Decision == ReviewDecision.Approved)
            .OrderByDescending(r => r.ReviewedAt)
            .Select(r => (DateTimeOffset?)r.ReviewedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var openRecall = await _dbContext.Recalls
            .AsNoTracking()
            .Where(r => r.ProductId == product.Id && r.Status == RecallStatus.Open)
            .OrderByDescending(r => r.InitiatedAt)
            .Select(r => new { r.RecallCode, r.Reason })
            .FirstOrDefaultAsync(cancellationToken);

        return new PublicPassportDto
        {
            PassportCode = product.PassportCode,
            StyleNumber = product.StyleNumber,
            Name = product.Name,
            Category = product.Category,
            Brand = product.Brand,
            Description = product.Description,
            ManufacturerName = product.ManufacturerOrg?.Name ?? string.Empty,
            ManufacturerCountry = product.ManufacturerOrg?.Country ?? string.Empty,
            ComplianceStatus = product.ComplianceStatus,
            VerifiedOn = verifiedOn ?? product.PublishedAt,
            PublishedAt = product.PublishedAt,
            IsRecalled = openRecall is not null,
            RecallReason = openRecall is null ? null : $"{openRecall.RecallCode}: {openRecall.Reason}",
            Composition = product.Materials
                .OrderByDescending(m => m.Percentage)
                .Select(m => new PublicCompositionItemDto
                {
                    MaterialName = m.Material?.Name ?? string.Empty,
                    MaterialCategory = m.Material?.Category ?? MaterialCategory.Fibre,
                    OriginCountry = m.Material?.OriginCountry ?? string.Empty,
                    Percentage = m.Percentage
                })
                .ToList(),
            Claims = product.Claims
                .OrderBy(c => c.ClaimType)
                .Select(c => new PublicClaimDto
                {
                    ClaimType = c.ClaimType,
                    Description = c.Description
                })
                .ToList(),
            Certifications = verifiedCerts.Select(c => new PublicCertificateDto
            {
                CertType = c.CertType,
                Issuer = c.Issuer,
                IssueDate = c.IssueDate,
                ExpiryDate = c.ExpiryDate,
                ValidityStatus = CertificateExpiryRules.IsExpired(c.ExpiryDate, utcNow) ? "Expired" : "Valid"
            }).ToList(),
            SupplyChainJourney = stages,
            Sustainability = product.SustainabilityInfo is null
                ? null
                : new PublicSustainabilityDto
                {
                    RecycledContentPercent = product.SustainabilityInfo.RecycledContentPercent,
                    CarbonKgPerUnit = product.SustainabilityInfo.CarbonKgPerUnit,
                    RecyclabilityNotes = product.SustainabilityInfo.RecyclabilityNotes
                }
        };
    }
}
