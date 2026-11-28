using System.Text.Json;
using TracePass.Application.AuditLogs;
using TracePass.Domain.Entities;
using TracePass.Infrastructure.Data;

namespace TracePass.Infrastructure.Services;

public class AuditLogService : IAuditLogService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = false
    };

    private readonly ApplicationDbContext _dbContext;

    public AuditLogService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void StageEntry(
        string? userId,
        AuditSource source,
        string action,
        string entityType,
        string entityId,
        object? oldValue = null,
        object? newValue = null)
    {
        var entry = new AuditLog
        {
            UserId = userId,
            Source = source,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValue = oldValue is null ? null : Serialize(oldValue),
            NewValue = newValue is null ? null : Serialize(newValue),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.AuditLogs.Add(entry);
    }

    private static string Serialize(object value) =>
        value is string text ? text : JsonSerializer.Serialize(value, SerializerOptions);
}
