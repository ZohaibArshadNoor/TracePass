using Microsoft.EntityFrameworkCore;
using TracePass.Application.AuditLogs;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Common.Paging;
using TracePass.Application.Traceability;
using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Services;

public class TraceabilityService : ITraceabilityService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly ITimelineMergeService _timelineMergeService;

    public TraceabilityService(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser,
        IAuditLogService auditLogService,
        ITimelineMergeService timelineMergeService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _timelineMergeService = timelineMergeService;
    }

    public async Task<PagedResult<SupplyChainEventDto>> GetEventsAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? batchId = null,
        SupplyChainEventType? eventType = null,
        Guid? organizationId = null,
        DateTimeOffset? fromDate = null,
        DateTimeOffset? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleEventsQueryAsync(cancellationToken);

        if (productId.HasValue)
        {
            query = query.Where(e => e.ProductId == productId.Value);
        }

        if (batchId.HasValue)
        {
            query = query.Where(e => e.BatchId == batchId.Value);
        }

        if (eventType.HasValue)
        {
            query = query.Where(e => e.EventType == eventType.Value);
        }

        if (organizationId.HasValue)
        {
            query = query.Where(e => e.OrganizationId == organizationId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(e => e.EventDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(e => e.EventDate <= toDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(e =>
                e.Location.ToLower().Contains(search) ||
                (e.ReferenceNo != null && e.ReferenceNo.ToLower().Contains(search)) ||
                (e.Notes != null && e.Notes.ToLower().Contains(search)));
        }

        var isDescending = request.SortDescending.GetValueOrDefault(true);
        query = isDescending
            ? query.OrderByDescending(e => e.EventDate)
            : query.OrderBy(e => e.EventDate);

        var totalCount = await query.CountAsync(cancellationToken);
        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var items = await query
            .Select(e => new SupplyChainEventDto
            {
                Id = e.Id,
                ProductId = e.ProductId,
                ProductName = e.Product != null ? e.Product.Name : string.Empty,
                PassportCode = e.Product != null ? e.Product.PassportCode : string.Empty,
                BatchId = e.BatchId,
                BatchNo = e.Batch != null ? e.Batch.BatchNo : null,
                EventType = e.EventType,
                EventDate = e.EventDate,
                Location = e.Location,
                OrganizationId = e.OrganizationId,
                OrganizationName = e.Organization != null ? e.Organization.Name : string.Empty,
                ReferenceNo = e.ReferenceNo,
                Notes = e.Notes,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<SupplyChainEventDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public async Task<SupplyChainEventDto> CreateEventAsync(
        CreateSupplyChainEventRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .Include(p => p.Materials)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new DomainRuleException("PRODUCT_NOT_FOUND", $"Product '{request.ProductId}' was not found.");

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

        var actorOrgId = await ResolveOrganizationForEventAsync(product, request.OrganizationId, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        var entity = new SupplyChainEvent
        {
            ProductId = product.Id,
            BatchId = request.BatchId,
            EventType = request.EventType,
            EventDate = request.EventDate.ToUniversalTime(),
            Location = request.Location.Trim(),
            OrganizationId = actorOrgId,
            ReferenceNo = request.ReferenceNo?.Trim(),
            Notes = request.Notes?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.SupplyChainEvents.Add(entity);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "SupplyChainEventCreated",
            nameof(SupplyChainEvent),
            entity.Id.ToString(),
            null,
            new { entity.ProductId, entity.BatchId, EventType = entity.EventType.ToString(), entity.EventDate, entity.Location, entity.OrganizationId });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await _dbContext.SupplyChainEvents
            .AsNoTracking()
            .Where(e => e.Id == entity.Id)
            .Select(e => new SupplyChainEventDto
            {
                Id = e.Id,
                ProductId = e.ProductId,
                ProductName = e.Product!.Name,
                PassportCode = e.Product.PassportCode,
                BatchId = e.BatchId,
                BatchNo = e.Batch != null ? e.Batch.BatchNo : null,
                EventType = e.EventType,
                EventDate = e.EventDate,
                Location = e.Location,
                OrganizationId = e.OrganizationId,
                OrganizationName = e.Organization!.Name,
                ReferenceNo = e.ReferenceNo,
                Notes = e.Notes,
                CreatedAt = e.CreatedAt
            })
            .FirstAsync(cancellationToken);
    }

    public async Task<PagedResult<ShipmentDto>> GetShipmentsAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? batchId = null,
        ShipmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleShipmentsQueryAsync(cancellationToken);

        if (productId.HasValue)
        {
            query = query.Where(s => s.ProductId == productId.Value);
        }

        if (batchId.HasValue)
        {
            query = query.Where(s => s.BatchId == batchId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(s => s.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(s =>
                (s.ReferenceNo != null && s.ReferenceNo.ToLower().Contains(search)) ||
                (s.FromOrg != null && s.FromOrg.Name.ToLower().Contains(search)) ||
                (s.ToOrg != null && s.ToOrg.Name.ToLower().Contains(search)));
        }

        var isDescending = request.SortDescending.GetValueOrDefault(true);
        query = isDescending
            ? query.OrderByDescending(s => s.ShippedDate)
            : query.OrderBy(s => s.ShippedDate);

        var totalCount = await query.CountAsync(cancellationToken);
        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var items = await query
            .Select(s => new ShipmentDto
            {
                Id = s.Id,
                ProductId = s.ProductId,
                ProductName = s.Product != null ? s.Product.Name : string.Empty,
                PassportCode = s.Product != null ? s.Product.PassportCode : string.Empty,
                BatchId = s.BatchId,
                BatchNo = s.Batch != null ? s.Batch.BatchNo : null,
                FromOrgId = s.FromOrgId,
                FromOrgName = s.FromOrg != null ? s.FromOrg.Name : string.Empty,
                ToOrgId = s.ToOrgId,
                ToOrgName = s.ToOrg != null ? s.ToOrg.Name : string.Empty,
                ShippedDate = s.ShippedDate,
                ReceivedDate = s.ReceivedDate,
                Quantity = s.Quantity,
                Status = s.Status,
                ReferenceNo = s.ReferenceNo,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<ShipmentDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public async Task<ShipmentDto> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .Include(p => p.Materials)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new DomainRuleException("PRODUCT_NOT_FOUND", $"Product '{request.ProductId}' was not found.");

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

        var fromOrgId = await ResolveOrganizationForEventAsync(product, request.FromOrgId, cancellationToken);

        var toOrgExists = await _dbContext.Organizations
            .AsNoTracking()
            .AnyAsync(o => o.Id == request.ToOrgId && o.IsActive, cancellationToken);
        if (!toOrgExists)
        {
            throw new DomainRuleException("TARGET_ORG_NOT_FOUND", "Destination organization does not exist or is inactive.");
        }

        if (fromOrgId == request.ToOrgId)
        {
            throw new DomainRuleException("SAME_SHIPMENT_ORGS", "Source and destination organizations cannot be the same.");
        }

        var shippedDate = request.ShippedDate.ToUniversalTime();
        var receivedDate = request.ReceivedDate?.ToUniversalTime();
        if (receivedDate.HasValue && receivedDate.Value < shippedDate)
        {
            throw new DomainRuleException("INVALID_SHIPMENT_DATES", "Received date cannot be earlier than shipped date.");
        }

        var now = DateTimeOffset.UtcNow;
        var shipment = new Shipment
        {
            ProductId = product.Id,
            BatchId = request.BatchId,
            FromOrgId = fromOrgId,
            ToOrgId = request.ToOrgId,
            ShippedDate = shippedDate,
            ReceivedDate = receivedDate,
            Quantity = request.Quantity,
            Status = receivedDate.HasValue ? ShipmentStatus.Received : ShipmentStatus.InTransit,
            ReferenceNo = request.ReferenceNo?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Shipments.Add(shipment);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ShipmentCreated",
            nameof(Shipment),
            shipment.Id.ToString(),
            null,
            new { shipment.ProductId, shipment.FromOrgId, shipment.ToOrgId, shipment.Quantity, Status = shipment.Status.ToString() });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await MapSingleShipmentAsync(shipment.Id, cancellationToken);
    }

    public async Task<ShipmentDto?> ReceiveShipmentAsync(
        Guid shipmentId,
        ReceiveShipmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment is null)
        {
            return null;
        }

        if (!_currentUser.IsAdministrator)
        {
            var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
            if (!orgId.HasValue || (shipment.ToOrgId != orgId.Value && shipment.FromOrgId != orgId.Value))
            {
                throw new UnauthorizedAccessException("You do not have permission to mark this shipment as received.");
            }
        }

        var receivedAt = request.ReceivedDate.ToUniversalTime();
        if (receivedAt < shipment.ShippedDate)
        {
            throw new DomainRuleException("INVALID_SHIPMENT_DATES", "Received date cannot be earlier than shipped date.");
        }

        var oldStatus = shipment.Status;
        shipment.ReceivedDate = receivedAt;
        shipment.Status = ShipmentStatus.Received;
        shipment.UpdatedAt = DateTimeOffset.UtcNow;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ShipmentReceived",
            nameof(Shipment),
            shipment.Id.ToString(),
            new { Status = oldStatus.ToString() },
            new { Status = shipment.Status.ToString(), shipment.ReceivedDate });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await MapSingleShipmentAsync(shipment.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<TimelineEntryDto>?> GetProductTimelineAsync(
        Guid productId,
        TimelineFilterQuery? filter = null,
        CancellationToken cancellationToken = default)
    {
        var hasAccess = await CanAccessProductAsync(productId, cancellationToken);
        if (!hasAccess)
        {
            return null;
        }

        var events = await _dbContext.SupplyChainEvents
            .AsNoTracking()
            .Where(e => e.ProductId == productId)
            .Select(e => new SupplyChainEventDto
            {
                Id = e.Id,
                ProductId = e.ProductId,
                BatchId = e.BatchId,
                BatchNo = e.Batch != null ? e.Batch.BatchNo : null,
                EventType = e.EventType,
                EventDate = e.EventDate,
                Location = e.Location,
                OrganizationId = e.OrganizationId,
                OrganizationName = e.Organization != null ? e.Organization.Name : string.Empty,
                ReferenceNo = e.ReferenceNo,
                Notes = e.Notes,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var shipments = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.ProductId == productId)
            .Select(s => new ShipmentDto
            {
                Id = s.Id,
                ProductId = s.ProductId,
                BatchId = s.BatchId,
                BatchNo = s.Batch != null ? s.Batch.BatchNo : null,
                FromOrgId = s.FromOrgId,
                FromOrgName = s.FromOrg != null ? s.FromOrg.Name : string.Empty,
                ToOrgId = s.ToOrgId,
                ToOrgName = s.ToOrg != null ? s.ToOrg.Name : string.Empty,
                ShippedDate = s.ShippedDate,
                ReceivedDate = s.ReceivedDate,
                Quantity = s.Quantity,
                Status = s.Status,
                ReferenceNo = s.ReferenceNo,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return _timelineMergeService.Merge(events, shipments, filter);
    }

    private async Task<Guid> ResolveOrganizationForEventAsync(
        Product product,
        Guid? requestedOrgId,
        CancellationToken cancellationToken)
    {
        if (_currentUser.IsAdministrator)
        {
            var targetOrgId = requestedOrgId ?? product.ManufacturerOrgId;
            var orgExists = await _dbContext.Organizations
                .AsNoTracking()
                .AnyAsync(o => o.Id == targetOrgId && o.IsActive, cancellationToken);

            if (!orgExists)
            {
                throw new DomainRuleException("ORGANIZATION_NOT_FOUND", "Specified organization does not exist or is inactive.");
            }

            return targetOrgId;
        }

        var userOrgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!userOrgId.HasValue)
        {
            throw new DomainRuleException("ORGANIZATION_NOT_ASSIGNED", "Current user does not belong to an active organization.");
        }

        if (requestedOrgId.HasValue && requestedOrgId.Value != userOrgId.Value)
        {
            throw new UnauthorizedAccessException("You can only record supply chain entries for your own organization.");
        }

        var isLinked = product.ManufacturerOrgId == userOrgId.Value ||
                       product.Materials.Any(m => m.SupplierOrgId == userOrgId.Value) ||
                       await _dbContext.Shipments.AnyAsync(s => s.ProductId == product.Id && (s.ToOrgId == userOrgId.Value || s.FromOrgId == userOrgId.Value), cancellationToken);

        if (!isLinked)
        {
            throw new UnauthorizedAccessException("Your organization is not linked to this product passport.");
        }

        return userOrgId.Value;
    }

    private async Task<bool> CanAccessProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .Select(p => new { p.Id, p.ManufacturerOrgId, p.PassportStatus })
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return false;
        }

        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return true;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (_currentUser.IsInRole(TracePassRoles.Manufacturer))
        {
            return orgId.HasValue && product.ManufacturerOrgId == orgId.Value;
        }

        if (_currentUser.IsInRole(TracePassRoles.Supplier))
        {
            return orgId.HasValue && await _dbContext.ProductMaterials
                .AnyAsync(m => m.ProductId == productId && m.SupplierOrgId == orgId.Value, cancellationToken);
        }

        return product.PassportStatus == PassportStatus.Published;
    }

    private async Task<IQueryable<SupplyChainEvent>> BuildAccessibleEventsQueryAsync(CancellationToken cancellationToken)
    {
        var query = _dbContext.SupplyChainEvents.AsNoTracking().AsQueryable();

        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return query;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue)
        {
            return query.Where(_ => false);
        }

        if (_currentUser.IsInRole(TracePassRoles.Manufacturer))
        {
            return query.Where(e => e.Product != null && e.Product.ManufacturerOrgId == orgId.Value);
        }

        if (_currentUser.IsInRole(TracePassRoles.Supplier))
        {
            return query.Where(e =>
                e.OrganizationId == orgId.Value ||
                (e.Product != null && e.Product.Materials.Any(m => m.SupplierOrgId == orgId.Value)));
        }

        return query.Where(e => e.Product != null && e.Product.PassportStatus == PassportStatus.Published);
    }

    private async Task<IQueryable<Shipment>> BuildAccessibleShipmentsQueryAsync(CancellationToken cancellationToken)
    {
        var query = _dbContext.Shipments.AsNoTracking().AsQueryable();

        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return query;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue)
        {
            return query.Where(_ => false);
        }

        return query.Where(s =>
            s.FromOrgId == orgId.Value ||
            s.ToOrgId == orgId.Value ||
            (s.Product != null && s.Product.ManufacturerOrgId == orgId.Value));
    }

    private Task<ShipmentDto> MapSingleShipmentAsync(Guid shipmentId, CancellationToken cancellationToken) =>
        _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.Id == shipmentId)
            .Select(s => new ShipmentDto
            {
                Id = s.Id,
                ProductId = s.ProductId,
                ProductName = s.Product!.Name,
                PassportCode = s.Product.PassportCode,
                BatchId = s.BatchId,
                BatchNo = s.Batch != null ? s.Batch.BatchNo : null,
                FromOrgId = s.FromOrgId,
                FromOrgName = s.FromOrg!.Name,
                ToOrgId = s.ToOrgId,
                ToOrgName = s.ToOrg!.Name,
                ShippedDate = s.ShippedDate,
                ReceivedDate = s.ReceivedDate,
                Quantity = s.Quantity,
                Status = s.Status,
                ReferenceNo = s.ReferenceNo,
                CreatedAt = s.CreatedAt
            })
            .FirstAsync(cancellationToken);
}
