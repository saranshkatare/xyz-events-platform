using Microsoft.Extensions.Logging;
using XyzEvents.Application.DTOs.Bookings;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;
using XyzEvents.Domain.Repositories;

namespace XyzEvents.Application.Services;

public class BookingService : IBookingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly IEmailNotificationService _emailNotificationService;
    private readonly ILogger<BookingService> _logger;

    public BookingService(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        IEmailNotificationService emailNotificationService,
        ILogger<BookingService> logger)
    {
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _emailNotificationService = emailNotificationService;
        _logger = logger;
    }

    public async Task<BookingDto> BookEventAsync(Guid eventId, Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var @event = await _unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken);
            if (@event == null)
            {
                throw new NotFoundException(nameof(Event), eventId);
            }

            if (!@event.IsOpenForBooking(now))
            {
                throw new BookingDomainException("Event is not currently open for registration.");
            }

            // Check for existing active booking
            var existingActive = await _unitOfWork.Bookings.GetActiveBookingAsync(eventId, userId, cancellationToken);
            if (existingActive != null)
            {
                throw new BookingDomainException($"User already has an active {existingActive.Status.ToString().ToLowerInvariant()} registration for this event.");
            }

            // Current confirmed count
            var confirmedCount = await _unitOfWork.Events.GetConfirmedCountAsync(eventId, cancellationToken);
            Booking booking;

            if (confirmedCount < @event.Capacity)
            {
                booking = Booking.CreateConfirmed(eventId, userId, now);
            }
            else
            {
                var nextPosition = await _unitOfWork.Bookings.GetNextWaitlistPositionAsync(eventId, cancellationToken);
                booking = Booking.CreateWaitlisted(eventId, userId, nextPosition, now);
            }

            await _unitOfWork.Bookings.AddAsync(booking, cancellationToken);
            
            // Concurrency touch on Event to detect concurrent bookings
            @event.UpdatedAtUtc = now;
            await _unitOfWork.Events.UpdateAsync(@event, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            // Notifications
            var notifType = booking.Status == BookingStatus.Confirmed 
                ? NotificationType.BookingConfirmation 
                : NotificationType.WaitlistPromotion;

            var notifMessage = booking.Status == BookingStatus.Confirmed
                ? $"Your registration for '{@event.Title}' has been confirmed."
                : $"You have been added to the waitlist for '{@event.Title}' at position {booking.WaitlistPosition}.";

            await _notificationService.SendNotificationAsync(userId, notifType, notifMessage, cancellationToken);

            return MapToDto(booking, @event.Title, @event.StartDateUtc, @event.EndDateUtc, @event.LocationOrMeetingLink, "", "");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to book event {EventId} for user {UserId}", eventId, userId);
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task CancelBookingAsync(Guid bookingId, Guid userId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId, cancellationToken);
            if (booking == null)
            {
                throw new NotFoundException(nameof(Booking), bookingId);
            }

            if (!isSuperAdmin && booking.UserId != userId)
            {
                throw new BookingDomainException("You do not have permission to cancel this booking.");
            }

            var previousStatus = booking.Status;
            booking.Cancel(now);
            await _unitOfWork.Bookings.UpdateAsync(booking, cancellationToken);

            Booking? promotedBooking = null;
            if (previousStatus == BookingStatus.Confirmed)
            {
                promotedBooking = await _unitOfWork.Bookings.GetEarliestWaitlistedBookingAsync(booking.EventId, cancellationToken);
                if (promotedBooking != null)
                {
                    promotedBooking.PromoteToConfirmed(now);
                    await _unitOfWork.Bookings.UpdateAsync(promotedBooking, cancellationToken);
                }
            }

            var @event = await _unitOfWork.Events.GetByIdAsync(booking.EventId, cancellationToken);
            if (@event != null)
            {
                @event.UpdatedAtUtc = now;
                await _unitOfWork.Events.UpdateAsync(@event, cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var eventTitle = @event?.Title ?? "the event";
            await _notificationService.SendNotificationAsync(
                booking.UserId,
                NotificationType.CancellationAlert,
                $"Your registration for '{eventTitle}' has been cancelled.",
                cancellationToken);

            if (promotedBooking != null)
            {
                await _notificationService.SendNotificationAsync(
                    promotedBooking.UserId,
                    NotificationType.WaitlistPromotion,
                    $"Great news! A seat opened up and your registration for '{eventTitle}' is now confirmed.",
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel booking {BookingId}", bookingId);
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<BookingDto>> GetMyBookingHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var bookings = await _unitOfWork.Bookings.GetUserBookingHistoryAsync(userId, cancellationToken);
        return bookings.Select(b => MapToDto(
            b,
            b.Event?.Title ?? string.Empty,
            b.Event?.StartDateUtc ?? DateTime.MinValue,
            b.Event?.EndDateUtc ?? DateTime.MinValue,
            b.Event?.LocationOrMeetingLink ?? string.Empty,
            b.User?.FullName ?? string.Empty,
            b.User?.Email ?? string.Empty
        )).ToList();
    }

    public async Task<IReadOnlyList<BookingDto>> GetEventBookingsAsync(Guid eventId, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var @event = await _unitOfWork.Events.GetByIdAsync(eventId, cancellationToken);
        if (@event == null)
        {
            throw new NotFoundException(nameof(Event), eventId);
        }

        if (!isSuperAdmin && @event.OrganiserId != currentUserId)
        {
            throw new EventDomainException("You do not have permission to view bookings for this event.");
        }

        var bookings = await _unitOfWork.Bookings.GetEventBookingsAsync(eventId, cancellationToken);
        return bookings.Select(b => MapToDto(
            b,
            @event.Title,
            @event.StartDateUtc,
            @event.EndDateUtc,
            @event.LocationOrMeetingLink,
            b.User?.FullName ?? string.Empty,
            b.User?.Email ?? string.Empty
        )).ToList();
    }

    public async Task<BookingDto> UpdateAttendanceAsync(Guid bookingId, UpdateAttendanceRequestDto request, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId, cancellationToken);
        if (booking == null)
        {
            throw new NotFoundException(nameof(Booking), bookingId);
        }

        var @event = await _unitOfWork.Events.GetByIdAsync(booking.EventId, cancellationToken);
        if (@event == null)
        {
            throw new NotFoundException(nameof(Event), booking.EventId);
        }

        if (!isSuperAdmin && @event.OrganiserId != currentUserId)
        {
            throw new EventDomainException("You do not have permission to update attendance for this event.");
        }

        var now = DateTime.UtcNow;
        if (request.Status == BookingStatus.Attended)
        {
            booking.MarkAttended(now);
        }
        else
        {
            booking.Status = request.Status;
            booking.UpdatedAtUtc = now;
        }

        await _unitOfWork.Bookings.UpdateAsync(booking, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(
            booking,
            @event.Title,
            @event.StartDateUtc,
            @event.EndDateUtc,
            @event.LocationOrMeetingLink,
            booking.User?.FullName ?? string.Empty,
            booking.User?.Email ?? string.Empty
        );
    }

    private static BookingDto MapToDto(
        Booking booking,
        string eventTitle,
        DateTime startUtc,
        DateTime endUtc,
        string location,
        string participantName,
        string participantEmail)
    {
        return new BookingDto(
            booking.Id,
            booking.EventId,
            eventTitle,
            startUtc,
            endUtc,
            location,
            booking.UserId,
            participantName,
            participantEmail,
            booking.Status,
            booking.WaitlistPosition,
            booking.BookedAtUtc,
            booking.CancelledAtUtc
        );
    }
}
