using Microsoft.EntityFrameworkCore;
using TracePass.Application.AuditLogs;
using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;
using TracePass.Infrastructure.Data;

namespace TracePass.Infrastructure.Services;

public class AuditLogQueryService : IAuditLogQueryService
{
    private readonly ApplicationDbContext _dbContext;

    public AuditLogQueryService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<AuditLogDto>> GetPagedAsync(
        PagedRequest request,
        AuditSource? source = null,
        string? entityType = null,
        string? userId = null,
        DateTimeOffset? fromDate = null,
        DateTimeOffset? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AuditLogs.AsNoTracking().AsQueryable();

        if (source.HasValue)
        {
            query = query.Where(a => a.Source == source.Value);
        }

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            var et = entityType.Trim().ToLower();
            query = query.Where(a => a.EntityType.ToLower() == et);
        }

        if (!string.IsNullOrWhiteSpace(userId))
        {
            query = query.Where(a => a.UserId == userId);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.CreatedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.CreatedAt <= toDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(a =>
                a.Action.ToLower().Contains(search) ||
                a.EntityType.ToLower().Contains(search) ||
                a.EntityId.ToLower().Contains(search));
        }

        query = query.OrderByDescending(a => a.CreatedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var logs = await query.ToListAsync(cancellationToken);
        var userIds = logs.Where(l => !string.IsNullOrWhiteSpace(l.UserId)).Select(l => l.UserId!).Distinct().ToList();
        var userNames = await _dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim(), cancellationToken);

        var items = logs.Select(l => new AuditLogDto
        {
            Id = l.Id,
            UserId = l.UserId,
            ActorName = l.UserId is not null && userNames.TryGetValue(l.UserId, out var name) ? name : l.Source.ToString(),
            Source = l.Source,
            Action = l.Action,
            EntityType = l.EntityType,
            EntityId = l.EntityId,
            OldValue = l.OldValue,
            NewValue = l.NewValue,
            CreatedAt = l.CreatedAt
        }).ToList();

        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<AuditLogDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }
}
