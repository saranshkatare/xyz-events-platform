using Microsoft.EntityFrameworkCore;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Repositories;
using XyzEvents.Infrastructure.Data;

namespace XyzEvents.Infrastructure.Repositories;

public class NotificationRepository : Repository<Notification>, INotificationRepository
{
    public NotificationRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Notification>> GetUserNotificationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
    }
}

public class ApplicationSettingRepository : Repository<ApplicationSetting>, IApplicationSettingRepository
{
    public ApplicationSettingRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ApplicationSetting?> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _context.ApplicationSettings
            .FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
    }
}
