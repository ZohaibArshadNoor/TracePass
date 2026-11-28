using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;

namespace TracePass.Application.AuditLogs;

public class AuditLogDto
{
    public Guid Id { get; set; }
    public string? UserId { get; set; }
    public string? ActorName { get; set; }
    public AuditSource Source { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public interface IAuditLogQueryService
{
    Task<PagedResult<AuditLogDto>> GetPagedAsync(
        PagedRequest request,
        AuditSource? source = null,
        string? entityType = null,
        string? userId = null,
        DateTimeOffset? fromDate = null,
        DateTimeOffset? toDate = null,
        CancellationToken cancellationToken = default);
}
