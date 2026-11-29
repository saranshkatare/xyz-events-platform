using XyzEvents.Domain.Enums;

namespace XyzEvents.Application.DTOs.Bookings;

public record BookingDto(
    Guid Id,
    Guid EventId,
    string EventTitle,
    DateTime EventStartDateUtc,
    DateTime EventEndDateUtc,
    string EventLocation,
    Guid UserId,
    string ParticipantName,
    string ParticipantEmail,
    BookingStatus Status,
    int? WaitlistPosition,
    DateTime BookedAtUtc,
    DateTime? CancelledAtUtc
);

public record UpdateAttendanceRequestDto(
    BookingStatus Status
);
