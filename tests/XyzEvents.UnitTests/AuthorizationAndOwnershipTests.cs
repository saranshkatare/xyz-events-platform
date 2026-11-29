using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using XyzEvents.Application.DTOs.Events;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;
using XyzEvents.Domain.Repositories;
using XUnit = Xunit;

namespace XyzEvents.UnitTests;

public class AuthorizationAndOwnershipTests
{
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<IEventRepository> _mockEventRepo;
    private readonly Mock<IBookingRepository> _mockBookingRepo;
    private readonly Mock<INotificationService> _mockNotificationService;
    private readonly Mock<ILogger<EventService>> _mockEventLogger;
    private readonly Mock<ILogger<BookingService>> _mockBookingLogger;
    private readonly EventService _eventService;
    private readonly BookingService _bookingService;

    public AuthorizationAndOwnershipTests()
    {
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockEventRepo = new Mock<IEventRepository>();
        _mockBookingRepo = new Mock<IBookingRepository>();
        _mockNotificationService = new Mock<INotificationService>();
        var mockEmail = new Mock<IEmailNotificationService>();
        _mockEventLogger = new Mock<ILogger<EventService>>();
        _mockBookingLogger = new Mock<ILogger<BookingService>>();

        _mockUnitOfWork.Setup(u => u.Events).Returns(_mockEventRepo.Object);
        _mockUnitOfWork.Setup(u => u.Bookings).Returns(_mockBookingRepo.Object);

        _eventService = new EventService(_mockUnitOfWork.Object, _mockNotificationService.Object, _mockEventLogger.Object);
        _bookingService = new BookingService(_mockUnitOfWork.Object, _mockNotificationService.Object, mockEmail.Object, _mockBookingLogger.Object);
    }

    [XUnit.Fact]
    public async Task UpdateEvent_WhenNonOwnerAndNotSuperAdmin_ShouldThrowEventDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var trueOwnerId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Original Event",
            OrganiserId = trueOwnerId,
            Capacity = 50,
            Status = EventStatus.Draft,
            CreatedAtUtc = now
        };

        _mockEventRepo.Setup(r => r.GetByIdWithDetailsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);

        var updateDto = new UpdateEventRequestDto(
            "Hacked Event",
            "Modified Desc",
            EventCategory.Workshop,
            "Room 2",
            now.AddDays(5),
            now.AddDays(6),
            50
        );

        // Act
        var act = () => _eventService.UpdateEventAsync(eventId, updateDto, differentUserId, isSuperAdmin: false);

        // Assert
        await act.Should().ThrowAsync<EventDomainException>()
            .WithMessage("*do not have permission to modify this event*");

        _mockEventRepo.Verify(r => r.UpdateAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [XUnit.Fact]
    public async Task UpdateEvent_WhenSuperAdmin_ShouldAllowModificationEvenIfNotOwner()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var trueOwnerId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Original Event",
            OrganiserId = trueOwnerId,
            Capacity = 50,
            Status = EventStatus.Draft,
            CreatedAtUtc = now
        };

        _mockEventRepo.Setup(r => r.GetByIdWithDetailsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _mockEventRepo.Setup(r => r.GetConfirmedCountAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);

        var updateDto = new UpdateEventRequestDto(
            "Admin Overridden Title",
            "Admin Desc",
            EventCategory.TechnicalConference,
            "Auditorium 1",
            now.AddDays(5),
            now.AddDays(6),
            75
        );

        // Act
        var result = await _eventService.UpdateEventAsync(eventId, updateDto, adminUserId, isSuperAdmin: true);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Admin Overridden Title");
        result.Capacity.Should().Be(75);
        _mockEventRepo.Verify(r => r.UpdateAsync(ev, It.IsAny<CancellationToken>()), Times.Once);
    }

    [XUnit.Fact]
    public async Task CancelBooking_WhenUserAttemptsToCancelOtherUserBooking_ShouldThrowBookingDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var bookingId = Guid.NewGuid();
        var bookingOwnerId = Guid.NewGuid();
        var unauthorizedUserId = Guid.NewGuid();

        var booking = new Booking
        {
            Id = bookingId,
            EventId = Guid.NewGuid(),
            UserId = bookingOwnerId,
            Status = BookingStatus.Confirmed,
            BookedAtUtc = now
        };

        _mockBookingRepo.Setup(r => r.GetByIdWithDetailsAsync(bookingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);

        // Act
        var act = () => _bookingService.CancelBookingAsync(bookingId, unauthorizedUserId, isSuperAdmin: false);

        // Assert
        await act.Should().ThrowAsync<BookingDomainException>()
            .WithMessage("*do not have permission to cancel this booking*");
    }

    [XUnit.Fact]
    public async Task CancelBooking_WhenSuperAdmin_ShouldAllowCancellationOfAnyUserBooking()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var bookingId = Guid.NewGuid();
        var bookingOwnerId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var booking = new Booking
        {
            Id = bookingId,
            EventId = eventId,
            UserId = bookingOwnerId,
            Status = BookingStatus.Confirmed,
            BookedAtUtc = now
        };

        var ev = new Event
        {
            Id = eventId,
            Title = "Managed Event",
            Capacity = 20,
            CreatedAtUtc = now
        };

        _mockBookingRepo.Setup(r => r.GetByIdWithDetailsAsync(bookingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);
        _mockBookingRepo.Setup(r => r.GetEarliestWaitlistedBookingAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Booking?)null);
        _mockEventRepo.Setup(r => r.GetByIdAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);

        // Act
        await _bookingService.CancelBookingAsync(bookingId, adminUserId, isSuperAdmin: true);

        // Assert
        booking.Status.Should().Be(BookingStatus.Cancelled);
        _mockBookingRepo.Verify(r => r.UpdateAsync(booking, It.IsAny<CancellationToken>()), Times.Once);
    }
}
