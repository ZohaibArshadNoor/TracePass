using Microsoft.EntityFrameworkCore;
using TracePass.Application.AuditLogs;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Compliance;
using TracePass.Application.Operations;
using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;
using TracePass.Domain.Rules;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Services;

public class ComplianceService : IComplianceService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;
    private readonly IReadOnlyDictionary<string, IRuleEvaluator> _evaluatorsByType;

    public ComplianceService(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser,
        IAuditLogService auditLogService,
        INotificationService notificationService,
        IEnumerable<IRuleEvaluator> evaluators)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
        _evaluatorsByType = evaluators.ToDictionary(e => e.RuleType, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<ComplianceRuleDto>> GetRulesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ComplianceRules
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new ComplianceRuleDto
            {
                Id = r.Id,
                Name = r.Name,
                RuleType = r.RuleType,
                ConfigJson = r.ConfigJson,
                Severity = r.Severity,
                IsActive = r.IsActive,
                UpdatedAt = r.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ComplianceRuleDto?> UpdateRuleAsync(
        Guid ruleId,
        UpdateComplianceRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var rule = await _dbContext.ComplianceRules.FirstOrDefaultAsync(r => r.Id == ruleId, cancellationToken);
        if (rule is null)
        {
            return null;
        }

        var oldState = new { rule.Name, rule.ConfigJson, Severity = rule.Severity.ToString(), rule.IsActive };

        rule.Name = request.Name.Trim();
        rule.ConfigJson = request.ConfigJson.Trim();
        rule.Severity = request.Severity;
        rule.IsActive = request.IsActive;
        rule.UpdatedAt = DateTimeOffset.UtcNow;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ComplianceRuleUpdated",
            nameof(ComplianceRule),
            rule.Id.ToString(),
            oldState,
            new { rule.Name, rule.ConfigJson, Severity = rule.Severity.ToString(), rule.IsActive });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ComplianceRuleDto
        {
            Id = rule.Id,
            Name = rule.Name,
            RuleType = rule.RuleType,
            ConfigJson = rule.ConfigJson,
            Severity = rule.Severity,
            IsActive = rule.IsActive,
            UpdatedAt = rule.UpdatedAt
        };
    }

    public async Task<ComplianceCheckRunDto?> RunCheckAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .Include(p => p.Materials).ThenInclude(pm => pm.Material)
            .Include(p => p.Materials).ThenInclude(pm => pm.SupplierOrg)
            .Include(p => p.Claims)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return null;
        }

        await EnsureCanAccessProductAsync(product, cancellationToken);

        var supplierOrgIds = product.Materials.Select(m => m.SupplierOrgId).Distinct().ToList();
        var materialIds = product.Materials.Select(m => m.MaterialId).Distinct().ToList();

        var certificates = await _dbContext.Certificates
            .AsNoTracking()
            .Where(c =>
                c.ProductId == product.Id ||
                c.OrganizationId == product.ManufacturerOrgId ||
                (c.MaterialId.HasValue && materialIds.Contains(c.MaterialId.Value)) ||
                supplierOrgIds.Contains(c.OrganizationId))
            .Select(c => new CertificateSnapshot(
                c.Id,
                c.OrganizationId,
                c.ProductId,
                c.MaterialId,
                c.CertType,
                c.CertificateNo,
                c.ExpiryDate,
                c.VerificationStatus))
            .ToListAsync(cancellationToken);

        var events = await _dbContext.SupplyChainEvents
            .AsNoTracking()
            .Where(e => e.ProductId == product.Id)
            .Select(e => new SupplyChainEventSnapshot(e.Id, e.EventType, e.EventDate, e.Location))
            .ToListAsync(cancellationToken);

        var shipments = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.ProductId == product.Id)
            .Select(s => new ShipmentSnapshot(s.Id, s.ShippedDate, s.ReceivedDate, s.Status))
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var snapshot = new ProductComplianceSnapshot(
            product.Id,
            product.Name,
            product.StyleNumber,
            product.Category,
            product.Brand,
            product.Description,
            product.Materials.Select(m => new ProductMaterialSnapshot(
                m.MaterialId,
                m.Material?.Name ?? string.Empty,
                m.Material?.Category ?? MaterialCategory.Fibre,
                m.Material?.OriginCountry ?? string.Empty,
                m.SupplierOrgId,
                m.SupplierOrg?.Name ?? string.Empty,
                m.SupplierOrg?.IsVerified ?? false,
                m.Percentage)).ToList(),
            product.Claims.Select(c => c.ClaimType).ToList(),
            certificates,
            events,
            shipments,
            now);

        var activeRules = await _dbContext.ComplianceRules
            .Include(r => r.Requirements)
            .Where(r => r.IsActive)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var run = new ComplianceCheckRun
        {
            ProductId = product.Id,
            StartedBy = _currentUser.UserId ?? "system",
            StartedAt = now,
            CreatedAt = now
        };

        var checks = new List<ComplianceCheck>();
        var hasBlockingFailure = false;
        var hasWarning = false;

        foreach (var rule in activeRules)
        {
            if (rule.Requirements.Count > 0 &&
                !rule.Requirements.Any(req =>
                    string.Equals(req.ProductCategory, product.Category, StringComparison.OrdinalIgnoreCase) &&
                    (!req.ClaimType.HasValue || snapshot.Claims.Contains(req.ClaimType.Value))))
            {
                continue;
            }

            if (!_evaluatorsByType.TryGetValue(rule.RuleType, out var evaluator))
            {
                continue;
            }

            var evalResult = evaluator.Evaluate(snapshot, rule);

            if (evalResult.Result == CheckResult.Fail && rule.Severity == RuleSeverity.Blocking)
            {
                hasBlockingFailure = true;
            }
            else if (evalResult.Result == CheckResult.Warning ||
                     (evalResult.Result == CheckResult.Fail && rule.Severity == RuleSeverity.Warning))
            {
                hasWarning = true;
            }

            checks.Add(new ComplianceCheck
            {
                RunId = run.Id,
                ProductId = product.Id,
                RuleId = rule.Id,
                RuleName = rule.Name,
                RuleType = rule.RuleType,
                Severity = rule.Severity,
                Result = evalResult.Result,
                ReasonCode = evalResult.ReasonCode,
                Details = evalResult.Details,
                CheckedAt = now
            });
        }

        run.OverallResult = hasBlockingFailure
            ? ComplianceStatus.NonCompliant
            : hasWarning
                ? ComplianceStatus.Warning
                : ComplianceStatus.Compliant;

        var oldComplianceStatus = product.ComplianceStatus;
        product.ComplianceStatus = run.OverallResult;
        product.UpdatedAt = now;

        _dbContext.ComplianceCheckRuns.Add(run);
        _dbContext.ComplianceChecks.AddRange(checks);

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ComplianceCheckRunExecuted",
            nameof(ComplianceCheckRun),
            run.Id.ToString(),
            new { ComplianceStatus = oldComplianceStatus.ToString() },
            new { productId = product.Id, OverallResult = run.OverallResult.ToString(), CheckCount = checks.Count });

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (run.OverallResult == ComplianceStatus.NonCompliant)
        {
            await _notificationService.CreateForOrganizationAsync(
                product.ManufacturerOrgId,
                NotificationType.CheckFailed,
                $"Compliance check failed for {product.Name} ({product.PassportCode}).",
                nameof(Product),
                product.Id.ToString(),
                cancellationToken);
        }

        return MapRunDto(run, checks);
    }

    public async Task<ComplianceHistoryDto?> GetHistoryAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return null;
        }

        await EnsureCanAccessProductAsync(product, cancellationToken);

        var runs = await _dbContext.ComplianceCheckRuns
            .AsNoTracking()
            .Include(r => r.Checks)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.StartedAt)
            .ToListAsync(cancellationToken);

        var reviews = await _dbContext.ComplianceReviews
            .AsNoTracking()
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.ReviewedAt)
            .Select(r => new ComplianceReviewDto
            {
                Id = r.Id,
                ProductId = r.ProductId,
                RunId = r.RunId,
                ReviewerId = r.ReviewerId,
                Decision = r.Decision,
                Comments = r.Comments,
                ReviewedAt = r.ReviewedAt
            })
            .ToListAsync(cancellationToken);

        return new ComplianceHistoryDto
        {
            ProductId = product.Id,
            PassportStatus = product.PassportStatus,
            ComplianceStatus = product.ComplianceStatus,
            Runs = runs.Select(r => MapRunDto(r, r.Checks)).ToList(),
            Reviews = reviews
        };
    }

    public async Task<ComplianceReviewDto?> SubmitReviewAsync(
        SubmitComplianceReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken);

        if (product is null)
        {
            return null;
        }

        // Automatically move Submitted -> UnderReview when an auditor begins reviewing.
        if (product.PassportStatus == PassportStatus.Submitted)
        {
            PassportStateMachine.EnsureValidTransition(product.PassportStatus, PassportStatus.UnderReview);
            product.PassportStatus = PassportStatus.UnderReview;
        }

        if (product.PassportStatus != PassportStatus.UnderReview)
        {
            throw new DomainRuleException(
                "PASSPORT_NOT_UNDER_REVIEW",
                $"Passport must be in Submitted or UnderReview status to be reviewed (current: '{product.PassportStatus}').");
        }

        var targetRun = request.RunId.HasValue
            ? await _dbContext.ComplianceCheckRuns.Include(r => r.Checks).FirstOrDefaultAsync(r => r.Id == request.RunId.Value && r.ProductId == product.Id, cancellationToken)
            : await _dbContext.ComplianceCheckRuns.Include(r => r.Checks).Where(r => r.ProductId == product.Id).OrderByDescending(r => r.StartedAt).FirstOrDefaultAsync(cancellationToken);

        if (targetRun is null)
        {
            throw new DomainRuleException(
                "COMPLIANCE_CHECK_REQUIRED",
                "Run an automated compliance check before submitting an auditor review.");
        }

        if (request.Decision == ReviewDecision.Approved)
        {
            var hasBlockingFailures = targetRun.Checks.Any(c =>
                c.Severity == RuleSeverity.Blocking && c.Result == CheckResult.Fail);

            if (hasBlockingFailures || targetRun.OverallResult == ComplianceStatus.NonCompliant)
            {
                throw new DomainRuleException(
                    "APPROVAL_BLOCKED_BY_FAILURES",
                    "Cannot approve a product passport while its latest compliance check run has blocking failures.");
            }
        }

        var oldPassportStatus = product.PassportStatus;
        var nextStatus = request.Decision switch
        {
            ReviewDecision.Approved => PassportStatus.Approved,
            ReviewDecision.CorrectionsRequested => PassportStatus.CorrectionsRequested,
            ReviewDecision.Rejected => PassportStatus.Draft,
            _ => throw new ArgumentOutOfRangeException(nameof(request.Decision))
        };

        PassportStateMachine.EnsureValidTransition(product.PassportStatus, nextStatus);

        var now = DateTimeOffset.UtcNow;
        product.PassportStatus = nextStatus;
        product.UpdatedAt = now;

        var review = new ComplianceReview
        {
            ProductId = product.Id,
            RunId = targetRun.Id,
            ReviewerId = _currentUser.UserId ?? "system",
            Decision = request.Decision,
            Comments = request.Comments.Trim(),
            ReviewedAt = now
        };

        _dbContext.ComplianceReviews.Add(review);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            $"ComplianceReview_{request.Decision}",
            nameof(ComplianceReview),
            review.Id.ToString(),
            new { PassportStatus = oldPassportStatus.ToString() },
            new { PassportStatus = nextStatus.ToString(), Decision = request.Decision.ToString(), review.RunId, review.Comments });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var notifType = request.Decision == ReviewDecision.CorrectionsRequested
            ? NotificationType.CorrectionsRequested
            : NotificationType.General;
        await _notificationService.CreateForOrganizationAsync(
            product.ManufacturerOrgId,
            notifType,
            $"Auditor review ({request.Decision}) for {product.Name} ({product.PassportCode}): {review.Comments}",
            nameof(Product),
            product.Id.ToString(),
            cancellationToken);

        return new ComplianceReviewDto
        {
            Id = review.Id,
            ProductId = review.ProductId,
            RunId = review.RunId,
            ReviewerId = review.ReviewerId,
            Decision = review.Decision,
            Comments = review.Comments,
            ReviewedAt = review.ReviewedAt
        };
    }

    private async Task EnsureCanAccessProductAsync(Product product, CancellationToken cancellationToken)
    {
        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue || product.ManufacturerOrgId != orgId.Value)
        {
            throw new UnauthorizedAccessException("You do not have permission to access compliance checks for this product.");
        }
    }

    private static ComplianceCheckRunDto MapRunDto(ComplianceCheckRun run, IEnumerable<ComplianceCheck> checks) => new()
    {
        Id = run.Id,
        ProductId = run.ProductId,
        StartedBy = run.StartedBy,
        StartedAt = run.StartedAt,
        OverallResult = run.OverallResult,
        Checks = checks.OrderBy(c => c.RuleName).Select(c => new ComplianceCheckDto
        {
            Id = c.Id,
            RuleId = c.RuleId,
            RuleName = c.RuleName,
            RuleType = c.RuleType,
            Severity = c.Severity,
            Result = c.Result,
            ReasonCode = c.ReasonCode,
            Details = c.Details,
            Explanation = c.Explanation,
            CheckedAt = c.CheckedAt
        }).ToList()
    };
}
