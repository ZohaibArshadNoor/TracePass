using TracePass.Domain.Entities;

namespace TracePass.Application.AuditLogs;

public interface IAuditLogService
{
    void StageEntry(
        string? userId,
        AuditSource source,
        string action,
        string entityType,
        string entityId,
        object? oldValue = null,
        object? newValue = null);
}
