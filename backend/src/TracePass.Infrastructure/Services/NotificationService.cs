using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Common.Paging;
using TracePass.Application.Operations;
using TracePass.Domain.Entities;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationService(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _userManager = userManager;
    }

    public async Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(
        PagedRequest request,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? string.Empty;
        var query = _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly == true)
        {
            query = query.Where(n => !n.IsRead);
        }

        query = query.OrderByDescending(n => n.CreatedAt);
        var totalCount = await query.CountAsync(cancellationToken);

        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var items = await query.Select(n => new NotificationDto
        {
            Id = n.Id,
            Type = n.Type,
            Message = n.Message,
            LinkEntityType = n.LinkEntityType,
            LinkEntityId = n.LinkEntityId,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        }).ToListAsync(cancellationToken);

        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<NotificationDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? string.Empty;
        return _dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
    }

    public async Task<bool> MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? string.Empty;
        var entity = await _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        entity.IsRead = true;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? string.Empty;
        var unread = await _dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var item in unread)
        {
            item.IsRead = true;
        }

        if (unread.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task CreateForOrganizationAsync(
        Guid organizationId,
        NotificationType type,
        string message,
        string? linkEntityType = null,
        string? linkEntityId = null,
        CancellationToken cancellationToken = default)
    {
        var userIds = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.OrganizationId == organizationId && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        await InsertNotificationsAsync(userIds, type, message, linkEntityType, linkEntityId, cancellationToken);
    }

    public async Task CreateForRolesAsync(
        IEnumerable<string> roles,
        NotificationType type,
        string message,
        string? linkEntityType = null,
        string? linkEntityId = null,
        CancellationToken cancellationToken = default)
    {
        var userIds = new HashSet<string>();
        foreach (var role in roles)
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(role);
            foreach (var u in usersInRole.Where(x => x.IsActive))
            {
                userIds.Add(u.Id);
            }
        }

        await InsertNotificationsAsync(userIds, type, message, linkEntityType, linkEntityId, cancellationToken);
    }

    private async Task InsertNotificationsAsync(
        IEnumerable<string> userIds,
        NotificationType type,
        string message,
        string? linkEntityType,
        string? linkEntityId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var rows = userIds.Distinct().Select(uid => new Notification
        {
            UserId = uid,
            Type = type,
            Message = message,
            LinkEntityType = linkEntityType,
            LinkEntityId = linkEntityId,
            IsRead = false,
            CreatedAt = now
        }).ToList();

        if (rows.Count > 0)
        {
            _dbContext.Notifications.AddRange(rows);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
