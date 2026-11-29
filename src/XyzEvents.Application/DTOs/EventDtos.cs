using XyzEvents.Domain.Enums;

namespace XyzEvents.Application.DTOs.Events;

public record EventDto(
    Guid Id,
    string Title,
    string Description,
    EventCategory Category,
    string LocationOrMeetingLink,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    int Capacity,
    int ConfirmedBookingsCount,
    int WaitlistedBookingsCount,
    int AvailableSeats,
    EventStatus Status,
    Guid OrganiserId,
    string? OrganiserName,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc
);

public record CreateEventRequestDto(
    string Title,
    string Description,
    EventCategory Category,
    string LocationOrMeetingLink,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    int Capacity
);

public record UpdateEventRequestDto(
    string Title,
    string Description,
    EventCategory Category,
    string LocationOrMeetingLink,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    int Capacity
);

public record SetCapacityRequestDto(
    int Capacity
);
