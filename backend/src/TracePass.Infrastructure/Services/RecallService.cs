using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TracePass.Application.AuditLogs;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Common.Paging;
using TracePass.Application.Operations;
using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Services;

public class RecallService : IRecallService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;
    private readonly IEmailSender _emailSender;

    public RecallService(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser,
        IAuditLogService auditLogService,
        INotificationService notificationService,
        IEmailSender emailSender)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
        _emailSender = emailSender;
    }

    public async Task<PagedResult<RecallDto>> GetPagedAsync(
        PagedRequest request,
        RecallStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleRecallsQueryAsync(cancellationToken);

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(r =>
                r.RecallCode.ToLower().Contains(search) ||
                r.Reason.ToLower().Contains(search) ||
                (r.Product != null && (r.Product.Name.ToLower().Contains(search) || r.Product.PassportCode.ToLower().Contains(search))));
        }

        query = query.OrderByDescending(r => r.InitiatedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var recalls = await query
            .Include(r => r.Product).ThenInclude(p => p!.Batches)
            .Include(r => r.Batch)
            .Include(r => r.Notices).ThenInclude(n => n.Organization)
            .ToListAsync(cancellationToken);

        var items = recalls.Select(MapDto).ToList();
        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<RecallDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public async Task<RecallDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleRecallsQueryAsync(cancellationToken);
        var recall = await query
            .Include(r => r.Product).ThenInclude(p => p!.Batches)
            .Include(r => r.Batch)
            .Include(r => r.Notices).ThenInclude(n => n.Organization)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        return recall is null ? null : MapDto(recall);
    }

    public async Task<RecallDto> CreateAsync(
        CreateRecallRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .Include(p => p.Materials)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new DomainRuleException("PRODUCT_NOT_FOUND", $"Product '{request.ProductId}' was not found.");

        if (!_currentUser.IsAdministrator && !_currentUser.IsInRole(TracePassRoles.Auditor))
        {
            var userOrgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
            if (!userOrgId.HasValue || product.ManufacturerOrgId != userOrgId.Value)
            {
                throw new UnauthorizedAccessException("Only the product's manufacturer, an auditor, or an administrator can initiate a recall.");
            }
        }

        if (request.BatchId.HasValue)
        {
            var batchExists = await _dbContext.ProductBatches
                .AsNoTracking()
                .AnyAsync(b => b.Id == request.BatchId.Value && b.ProductId == product.Id, cancellationToken);
            if (!batchExists)
            {
                throw new DomainRuleException("BATCH_NOT_FOUND", "Specified batch does not belong to this product.");
            }
        }

        // Trace all affected organizations: manufacturer, material suppliers, and shipment sources/destinations.
        var affectedOrgIds = new HashSet<Guid> { product.ManufacturerOrgId };
        foreach (var mat in product.Materials)
        {
            affectedOrgIds.Add(mat.SupplierOrgId);
        }

        var shipmentOrgPairs = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.ProductId == product.Id && (!request.BatchId.HasValue || s.BatchId == request.BatchId.Value))
            .Select(s => new { s.FromOrgId, s.ToOrgId })
            .ToListAsync(cancellationToken);

        foreach (var pair in shipmentOrgPairs)
        {
            affectedOrgIds.Add(pair.FromOrgId);
            affectedOrgIds.Add(pair.ToOrgId);
        }

        var now = DateTimeOffset.UtcNow;
        var recallCode = $"RC-{now:yyyy}-{RandomNumberGenerator.GetInt32(100, 999)}";

        var recall = new Recall
        {
            ProductId = product.Id,
            BatchId = request.BatchId,
            RecallCode = recallCode,
            Reason = request.Reason.Trim(),
            Status = RecallStatus.Open,
            InitiatedBy = _currentUser.UserId ?? "system",
            InitiatedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var orgId in affectedOrgIds)
        {
            recall.Notices.Add(new RecallNotice
            {
                RecallId = recall.Id,
                OrganizationId = orgId,
                SentAt = now
            });
        }

        _dbContext.Recalls.Add(recall);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "RecallInitiated",
            nameof(Recall),
            recall.Id.ToString(),
            null,
            new { recall.RecallCode, recall.ProductId, recall.BatchId, recall.Reason, AffectedOrganizations = affectedOrgIds.Count });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var affectedOrgs = await _dbContext.Organizations
            .AsNoTracking()
            .Where(o => affectedOrgIds.Contains(o.Id))
            .ToListAsync(cancellationToken);

        foreach (var org in affectedOrgs)
        {
            await _notificationService.CreateForOrganizationAsync(
                org.Id,
                NotificationType.RecallIssued,
                $"Recall {recall.RecallCode} issued for {product.Name} ({product.PassportCode}): {recall.Reason}",
                nameof(Recall),
                recall.Id.ToString(),
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(org.ContactEmail))
            {
                await _emailSender.SendAsync(
                    org.ContactEmail,
                    $"[TracePass Recall Notice] {recall.RecallCode} - {product.Name}",
                    $"A recall ({recall.RecallCode}) has been issued for {product.Name} ({product.PassportCode}).\nReason: {recall.Reason}",
                    cancellationToken);
            }
        }

        return (await GetByIdAsync(recall.Id, cancellationToken))!;
    }

    public async Task<RecallDto?> AcknowledgeAsync(Guid recallId, CancellationToken cancellationToken = default)
    {
        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue)
        {
            throw new DomainRuleException("ORGANIZATION_NOT_ASSIGNED", "Current user does not belong to an organization.");
        }

        var notice = await _dbContext.RecallNotices
            .FirstOrDefaultAsync(n => n.RecallId == recallId && n.OrganizationId == orgId.Value, cancellationToken);

        if (notice is null)
        {
            return null;
        }

        if (!notice.AcknowledgedAt.HasValue)
        {
            notice.AcknowledgedAt = DateTimeOffset.UtcNow;
            _auditLogService.StageEntry(
                _currentUser.UserId,
                AuditSource.User,
                "RecallNoticeAcknowledged",
                nameof(RecallNotice),
                notice.Id.ToString(),
                null,
                new { notice.RecallId, notice.OrganizationId, notice.AcknowledgedAt });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return await GetByIdAsync(recallId, cancellationToken);
    }

    public async Task<RecallDto?> CloseAsync(Guid recallId, CancellationToken cancellationToken = default)
    {
        var recall = await _dbContext.Recalls
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == recallId, cancellationToken);

        if (recall is null)
        {
            return null;
        }

        if (!_currentUser.IsAdministrator && !_currentUser.IsInRole(TracePassRoles.Auditor))
        {
            var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
            if (!orgId.HasValue || recall.Product?.ManufacturerOrgId != orgId.Value)
            {
                throw new UnauthorizedAccessException("You do not have permission to close this recall.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        recall.Status = RecallStatus.Closed;
        recall.ClosedAt = now;
        recall.UpdatedAt = now;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "RecallClosed",
            nameof(Recall),
            recall.Id.ToString(),
            new { Status = nameof(RecallStatus.Open) },
            new { Status = nameof(RecallStatus.Closed), recall.ClosedAt });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(recall.Id, cancellationToken);
    }

    private async Task<IQueryable<Recall>> BuildAccessibleRecallsQueryAsync(CancellationToken cancellationToken)
    {
        var query = _dbContext.Recalls.AsNoTracking().AsQueryable();

        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return query;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue)
        {
            return query.Where(_ => false);
        }

        return query.Where(r =>
            (r.Product != null && r.Product.ManufacturerOrgId == orgId.Value) ||
            r.Notices.Any(n => n.OrganizationId == orgId.Value));
    }

    private static RecallDto MapDto(Recall r)
    {
        var affectedQty = r.Batch is not null
            ? r.Batch.Quantity
            : r.Product?.Batches.Sum(b => b.Quantity) ?? 0;

        return new RecallDto
        {
            Id = r.Id,
            RecallCode = r.RecallCode,
            ProductId = r.ProductId,
            ProductName = r.Product?.Name ?? string.Empty,
            PassportCode = r.Product?.PassportCode ?? string.Empty,
            BatchId = r.BatchId,
            BatchNo = r.Batch?.BatchNo,
            AffectedQuantity = affectedQty,
            Reason = r.Reason,
            Status = r.Status,
            InitiatedBy = r.InitiatedBy,
            InitiatedAt = r.InitiatedAt,
            ClosedAt = r.ClosedAt,
            Notices = r.Notices.OrderBy(n => n.Organization?.Name).Select(n => new RecallNoticeDto
            {
                Id = n.Id,
                OrganizationId = n.OrganizationId,
                OrganizationName = n.Organization?.Name ?? string.Empty,
                OrganizationType = n.Organization?.Type.ToString() ?? string.Empty,
                SentAt = n.SentAt,
                AcknowledgedAt = n.AcknowledgedAt
            }).ToList()
        };
    }
}
