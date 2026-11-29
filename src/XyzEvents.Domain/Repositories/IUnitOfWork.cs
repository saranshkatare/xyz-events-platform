namespace XyzEvents.Domain.Repositories;

public interface IUnitOfWork : IDisposable
{
    IEventRepository Events { get; }
    IBookingRepository Bookings { get; }
    INotificationRepository Notifications { get; }
    IApplicationSettingRepository Settings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
