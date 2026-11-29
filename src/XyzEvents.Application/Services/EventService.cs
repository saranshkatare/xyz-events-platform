using Microsoft.Extensions.Logging;
using XyzEvents.Application.DTOs.Events;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;
using XyzEvents.Domain.Repositories;

namespace XyzEvents.Application.Services;

public class EventService : IEventService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly ILogger<EventService> _logger;

    public EventService(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        ILogger<EventService> logger)
    {
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<PagedResult<EventDto>> GetEventsAsync(EventFilter filter, CancellationToken cancellationToken = default)
    {
        var pagedEvents = await _unitOfWork.Events.GetPagedAsync(filter, cancellationToken);
        var dtos = new List<EventDto>();

        foreach (var ev in pagedEvents.Items)
        {
            var confirmedCount = await _unitOfWork.Events.GetConfirmedCountAsync(ev.Id, cancellationToken);
            var waitlistedCount = await _unitOfWork.Events.GetWaitlistedCountAsync(ev.Id, cancellationToken);
            var availableSeats = Math.Max(0, ev.Capacity - confirmedCount);

            dtos.Add(MapToDto(ev, confirmedCount, waitlistedCount, availableSeats));
        }

        return new PagedResult<EventDto>(dtos, pagedEvents.TotalCount, pagedEvents.PageNumber, pagedEvents.PageSize);
    }

    public async Task<EventDto> GetEventByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
        if (ev == null)
        {
            throw new NotFoundException(nameof(Event), id);
        }

        var confirmedCount = await _unitOfWork.Events.GetConfirmedCountAsync(ev.Id, cancellationToken);
        var waitlistedCount = await _unitOfWork.Events.GetWaitlistedCountAsync(ev.Id, cancellationToken);
        var availableSeats = Math.Max(0, ev.Capacity - confirmedCount);

        return MapToDto(ev, confirmedCount, waitlistedCount, availableSeats);
    }

    public async Task<EventDto> CreateEventAsync(CreateEventRequestDto request, Guid organiserId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        if (request.Capacity <= 0)
        {
            throw new EventDomainException("Event capacity must be greater than zero.");
        }

        if (request.EndDateUtc <= request.StartDateUtc)
        {
            throw new EventDomainException("Event end date must be strictly after the start date.");
        }

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            LocationOrMeetingLink = request.LocationOrMeetingLink,
            StartDateUtc = request.StartDateUtc,
            EndDateUtc = request.EndDateUtc,
            Capacity = request.Capacity,
            Status = EventStatus.Draft,
            OrganiserId = organiserId,
            CreatedAtUtc = now
        };

        await _unitOfWork.Events.AddAsync(ev, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(ev, 0, 0, ev.Capacity);
    }

    public async Task<EventDto> UpdateEventAsync(Guid id, UpdateEventRequestDto request, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
        if (ev == null)
        {
            throw new NotFoundException(nameof(Event), id);
        }

        ValidateOwnership(ev, currentUserId, isSuperAdmin);

        var now = DateTime.UtcNow;
        var confirmedCount = await _unitOfWork.Events.GetConfirmedCountAsync(ev.Id, cancellationToken);

        if (request.Capacity < confirmedCount)
        {
            throw new EventDomainException($"Cannot reduce capacity to {request.Capacity} because there are already {confirmedCount} confirmed bookings.");
        }

        ev.UpdateDetails(
            request.Title,
            request.Description,
            request.Category,
            request.LocationOrMeetingLink,
            request.StartDateUtc,
            request.EndDateUtc,
            now);

        ev.SetCapacity(request.Capacity, confirmedCount, now);

        await _unitOfWork.Events.UpdateAsync(ev, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var waitlistedCount = await _unitOfWork.Events.GetWaitlistedCountAsync(ev.Id, cancellationToken);
        var availableSeats = Math.Max(0, ev.Capacity - confirmedCount);

        return MapToDto(ev, confirmedCount, waitlistedCount, availableSeats);
    }

    public async Task DeleteEventAsync(Guid id, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
        if (ev == null)
        {
            throw new NotFoundException(nameof(Event), id);
        }

        ValidateOwnership(ev, currentUserId, isSuperAdmin);

        var confirmedCount = await _unitOfWork.Events.GetConfirmedCountAsync(ev.Id, cancellationToken);
        if (confirmedCount > 0 && ev.Status != EventStatus.Cancelled)
        {
            throw new EventDomainException("Cannot delete an event with active bookings. Please cancel the event first.");
        }

        await _unitOfWork.Events.DeleteAsync(ev, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<EventDto> PublishEventAsync(Guid id, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
        if (ev == null)
        {
            throw new NotFoundException(nameof(Event), id);
        }

        ValidateOwnership(ev, currentUserId, isSuperAdmin);

        var now = DateTime.UtcNow;
        ev.Publish(now);

        await _unitOfWork.Events.UpdateAsync(ev, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var confirmedCount = await _unitOfWork.Events.GetConfirmedCountAsync(ev.Id, cancellationToken);
        var waitlistedCount = await _unitOfWork.Events.GetWaitlistedCountAsync(ev.Id, cancellationToken);
        var availableSeats = Math.Max(0, ev.Capacity - confirmedCount);

        return MapToDto(ev, confirmedCount, waitlistedCount, availableSeats);
    }

    public async Task<EventDto> CancelEventAsync(Guid id, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
        if (ev == null)
        {
            throw new NotFoundException(nameof(Event), id);
        }

        ValidateOwnership(ev, currentUserId, isSuperAdmin);

        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            ev.Cancel(now);
            await _unitOfWork.Events.UpdateAsync(ev, cancellationToken);

            var activeBookings = await _unitOfWork.Bookings.GetEventBookingsAsync(id, cancellationToken);
            var participantsToNotify = new List<Guid>();

            foreach (var b in activeBookings.Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Waitlisted))
            {
                b.Cancel(now);
                await _unitOfWork.Bookings.UpdateAsync(b, cancellationToken);
                participantsToNotify.Add(b.UserId);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            foreach (var userId in participantsToNotify)
            {
                await _notificationService.SendNotificationAsync(
                    userId,
                    NotificationType.CancellationAlert,
                    $"The event '{ev.Title}' scheduled for {ev.StartDateUtc:u} has been cancelled by the organiser.",
                    cancellationToken);
            }

            return MapToDto(ev, 0, 0, ev.Capacity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel event {EventId}", id);
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task<EventDto> SetCapacityAsync(Guid id, int capacity, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdWithDetailsAsync(id, cancellationToken);
        if (ev == null)
        {
            throw new NotFoundException(nameof(Event), id);
        }

        ValidateOwnership(ev, currentUserId, isSuperAdmin);

        var now = DateTime.UtcNow;
        var confirmedCount = await _unitOfWork.Events.GetConfirmedCountAsync(ev.Id, cancellationToken);

        ev.SetCapacity(capacity, confirmedCount, now);

        await _unitOfWork.Events.UpdateAsync(ev, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var waitlistedCount = await _unitOfWork.Events.GetWaitlistedCountAsync(ev.Id, cancellationToken);
        var availableSeats = Math.Max(0, ev.Capacity - confirmedCount);

        return MapToDto(ev, confirmedCount, waitlistedCount, availableSeats);
    }

    private static void ValidateOwnership(Event ev, Guid currentUserId, bool isSuperAdmin)
    {
        if (!isSuperAdmin && ev.OrganiserId != currentUserId)
        {
            throw new EventDomainException("You do not have permission to modify this event.");
        }
    }

    private static EventDto MapToDto(Event ev, int confirmedCount, int waitlistedCount, int availableSeats)
    {
        return new EventDto(
            ev.Id,
            ev.Title,
            ev.Description,
            ev.Category,
            ev.LocationOrMeetingLink,
            ev.StartDateUtc,
            ev.EndDateUtc,
            ev.Capacity,
            confirmedCount,
            waitlistedCount,
            availableSeats,
            ev.Status,
            ev.OrganiserId,
            ev.Organiser?.FullName,
            ev.CreatedAtUtc,
            ev.UpdatedAtUtc
        );
    }
}
