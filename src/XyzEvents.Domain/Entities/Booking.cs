using XyzEvents.Domain.Common;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;

namespace XyzEvents.Domain.Entities;

public class Booking : BaseEntity
{
    public Guid EventId { get; set; }
    public Guid UserId { get; set; }
    public BookingStatus Status { get; set; }
    public int? WaitlistPosition { get; set; }
    public DateTime BookedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAtUtc { get; set; }

    public Event? Event { get; set; }
    public ApplicationUser? User { get; set; }

    public static Booking CreateConfirmed(Guid eventId, Guid userId, DateTime utcNow)
    {
        return new Booking
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = userId,
            Status = BookingStatus.Confirmed,
            WaitlistPosition = null,
            BookedAtUtc = utcNow,
            CreatedAtUtc = utcNow
        };
    }

    public static Booking CreateWaitlisted(Guid eventId, Guid userId, int waitlistPosition, DateTime utcNow)
    {
        if (waitlistPosition <= 0)
        {
            throw new BookingDomainException("Waitlist position must be greater than zero.");
        }

        return new Booking
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = userId,
            Status = BookingStatus.Waitlisted,
            WaitlistPosition = waitlistPosition,
            BookedAtUtc = utcNow,
            CreatedAtUtc = utcNow
        };
    }

    public void Cancel(DateTime utcNow)
    {
        if (Status == BookingStatus.Cancelled)
        {
            return;
        }

        if (Status == BookingStatus.Attended)
        {
            throw new BookingDomainException("Cannot cancel a booking that has already been marked as attended.");
        }

        Status = BookingStatus.Cancelled;
        CancelledAtUtc = utcNow;
        WaitlistPosition = null;
        UpdatedAtUtc = utcNow;
    }

    public void PromoteToConfirmed(DateTime utcNow)
    {
        if (Status != BookingStatus.Waitlisted)
        {
            throw new BookingDomainException($"Cannot promote booking from status '{Status}'. Only waitlisted bookings can be promoted.");
        }

        Status = BookingStatus.Confirmed;
        WaitlistPosition = null;
        UpdatedAtUtc = utcNow;
    }

    public void MarkAttended(DateTime utcNow)
    {
        if (Status != BookingStatus.Confirmed)
        {
            throw new BookingDomainException($"Cannot mark attendance for booking in '{Status}' status. Only Confirmed bookings can attend.");
        }

        Status = BookingStatus.Attended;
        UpdatedAtUtc = utcNow;
    }
}
