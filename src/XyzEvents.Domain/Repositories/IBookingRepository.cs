using XyzEvents.Domain.Entities;

namespace XyzEvents.Domain.Repositories;

public interface IBookingRepository : IRepository<Booking>
{
    Task<Booking?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Booking?> GetActiveBookingAsync(Guid eventId, Guid userId, CancellationToken cancellationToken = default);
    Task<Booking?> GetEarliestWaitlistedBookingAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task<int> GetNextWaitlistPositionAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetUserBookingHistoryAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetEventBookingsAsync(Guid eventId, CancellationToken cancellationToken = default);
}
