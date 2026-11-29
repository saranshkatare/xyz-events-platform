using XyzEvents.Domain.Common;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;

namespace XyzEvents.Domain.Entities;

public class Event : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public EventCategory Category { get; set; }
    public string LocationOrMeetingLink { get; set; } = string.Empty;
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
    public int Capacity { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;
    public Guid OrganiserId { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ApplicationUser? Organiser { get; set; }
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public bool IsOpenForBooking(DateTime utcNow)
    {
        return Status == EventStatus.Published && StartDateUtc > utcNow;
    }

    public void Publish(DateTime utcNow)
    {
        if (Status != EventStatus.Draft)
        {
            throw new EventDomainException($"Event cannot be published from status '{Status}'. Only Draft events can be published.");
        }

        if (StartDateUtc <= utcNow)
        {
            throw new EventDomainException("Event cannot be published because the start date is in the past or immediately starting.");
        }

        Status = EventStatus.Published;
        UpdatedAtUtc = utcNow;
    }

    public void Cancel(DateTime utcNow)
    {
        if (Status == EventStatus.Cancelled)
        {
            return;
        }

        if (Status == EventStatus.Completed)
        {
            throw new EventDomainException("Completed events cannot be cancelled.");
        }

        Status = EventStatus.Cancelled;
        UpdatedAtUtc = utcNow;
    }

    public void Complete(DateTime utcNow)
    {
        if (Status != EventStatus.Published)
        {
            throw new EventDomainException("Only Published events can be marked as Completed.");
        }

        Status = EventStatus.Completed;
        UpdatedAtUtc = utcNow;
    }

    public void UpdateDetails(
        string title,
        string description,
        EventCategory category,
        string locationOrMeetingLink,
        DateTime startDateUtc,
        DateTime endDateUtc,
        DateTime utcNow)
    {
        if (Status == EventStatus.Cancelled || Status == EventStatus.Completed)
        {
            throw new EventDomainException($"Cannot modify event with status '{Status}'.");
        }

        if (endDateUtc <= startDateUtc)
        {
            throw new EventDomainException("End date must be strictly after the start date.");
        }

        Title = title;
        Description = description;
        Category = category;
        LocationOrMeetingLink = locationOrMeetingLink;
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        UpdatedAtUtc = utcNow;
    }

    public void SetCapacity(int newCapacity, int currentConfirmedBookings, DateTime utcNow)
    {
        if (newCapacity <= 0)
        {
            throw new EventDomainException("Event capacity must be strictly greater than zero.");
        }

        if (newCapacity < currentConfirmedBookings)
        {
            throw new EventDomainException($"Cannot reduce capacity to {newCapacity} because there are already {currentConfirmedBookings} confirmed bookings.");
        }

        Capacity = newCapacity;
        UpdatedAtUtc = utcNow;
    }
}
