using XyzEvents.Application.DTOs.Bookings;

namespace XyzEvents.Application.Services;

public interface IBookingService
{
    Task<BookingDto> BookEventAsync(Guid eventId, Guid userId, CancellationToken cancellationToken = default);
    Task CancelBookingAsync(Guid bookingId, Guid userId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingDto>> GetMyBookingHistoryAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingDto>> GetEventBookingsAsync(Guid eventId, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task<BookingDto> UpdateAttendanceAsync(Guid bookingId, UpdateAttendanceRequestDto request, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
}
