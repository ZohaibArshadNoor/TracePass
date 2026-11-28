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

public class IncidentService : IIncidentService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public IncidentService(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<PagedResult<IncidentDto>> GetPagedAsync(
        PagedRequest request,
        IncidentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Incidents.AsNoTracking().AsQueryable();

        if (!_currentUser.IsAdministrator && !_currentUser.IsInRole(TracePassRoles.Auditor))
        {
            var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
            query = orgId.HasValue
                ? query.Where(i =>
                    (i.Product != null && i.Product.ManufacturerOrgId == orgId.Value) ||
                    i.ReportedBy == _currentUser.UserId)
                : query.Where(_ => false);
        }

        if (status.HasValue)
        {
            query = query.Where(i => i.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(i =>
                i.Description.ToLower().Contains(search) ||
                (i.Product != null && i.Product.Name.ToLower().Contains(search)));
        }

        query = query.OrderByDescending(i => i.ReportedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var items = await query
            .Select(i => new IncidentDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.Product != null ? i.Product.Name : string.Empty,
                PassportCode = i.Product != null ? i.Product.PassportCode : string.Empty,
                Description = i.Description,
                Severity = i.Severity,
                ReportedBy = i.ReportedBy,
                AssignedTo = i.AssignedTo,
                Status = i.Status,
                ResolutionNotes = i.ResolutionNotes,
                ReportedAt = i.ReportedAt,
                ResolvedAt = i.ResolvedAt
            })
            .ToListAsync(cancellationToken);

        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<IncidentDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public async Task<IncidentDto> CreateAsync(CreateIncidentRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new DomainRuleException("PRODUCT_NOT_FOUND", $"Product '{request.ProductId}' was not found.");

        var now = DateTimeOffset.UtcNow;
        var incident = new Incident
        {
            ProductId = product.Id,
            Description = request.Description.Trim(),
            Severity = request.Severity,
            ReportedBy = _currentUser.UserId ?? "system",
            Status = IncidentStatus.Open,
            ReportedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Incidents.Add(incident);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "IncidentReported",
            nameof(Incident),
            incident.Id.ToString(),
            null,
            new { incident.ProductId, Severity = incident.Severity.ToString(), incident.Description });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateForRolesAsync(
            [TracePassRoles.Auditor, TracePassRoles.Administrator],
            NotificationType.IncidentReported,
            $"New {incident.Severity} incident reported on {product.Name} ({product.PassportCode}).",
            nameof(Incident),
            incident.Id.ToString(),
            cancellationToken);

        return new IncidentDto
        {
            Id = incident.Id,
            ProductId = incident.ProductId,
            ProductName = product.Name,
            PassportCode = product.PassportCode,
            Description = incident.Description,
            Severity = incident.Severity,
            ReportedBy = incident.ReportedBy,
            Status = incident.Status,
            ReportedAt = incident.ReportedAt
        };
    }

    public async Task<IncidentDto?> AssignAsync(Guid id, AssignIncidentRequest request, CancellationToken cancellationToken = default)
    {
        var incident = await _dbContext.Incidents
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (incident is null)
        {
            return null;
        }

        incident.AssignedTo = request.AssignedTo.Trim();
        incident.Status = IncidentStatus.Investigating;
        incident.UpdatedAt = DateTimeOffset.UtcNow;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "IncidentAssigned",
            nameof(Incident),
            incident.Id.ToString(),
            null,
            new { incident.AssignedTo, Status = incident.Status.ToString() });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapDto(incident);
    }

    public async Task<IncidentDto?> ResolveAsync(Guid id, ResolveIncidentRequest request, CancellationToken cancellationToken = default)
    {
        var incident = await _dbContext.Incidents
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (incident is null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        incident.ResolutionNotes = request.ResolutionNotes.Trim();
        incident.Status = IncidentStatus.Resolved;
        incident.ResolvedAt = now;
        incident.UpdatedAt = now;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "IncidentResolved",
            nameof(Incident),
            incident.Id.ToString(),
            null,
            new { Status = incident.Status.ToString(), incident.ResolutionNotes, incident.ResolvedAt });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapDto(incident);
    }

    private static IncidentDto MapDto(Incident i) => new()
    {
        Id = i.Id,
        ProductId = i.ProductId,
        ProductName = i.Product?.Name ?? string.Empty,
        PassportCode = i.Product?.PassportCode ?? string.Empty,
        Description = i.Description,
        Severity = i.Severity,
        ReportedBy = i.ReportedBy,
        AssignedTo = i.AssignedTo,
        Status = i.Status,
        ResolutionNotes = i.ResolutionNotes,
        ReportedAt = i.ReportedAt,
        ResolvedAt = i.ResolvedAt
    };
}
