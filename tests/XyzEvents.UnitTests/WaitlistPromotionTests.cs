using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;
using XyzEvents.Domain.Repositories;
using XUnit = Xunit;

namespace XyzEvents.UnitTests;

public class WaitlistPromotionTests
{
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<IEventRepository> _mockEventRepo;
    private readonly Mock<IBookingRepository> _mockBookingRepo;
    private readonly Mock<INotificationService> _mockNotificationService;
    private readonly Mock<IEmailNotificationService> _mockEmailNotificationService;
    private readonly Mock<ILogger<BookingService>> _mockLogger;
    private readonly BookingService _bookingService;

    public WaitlistPromotionTests()
    {
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockEventRepo = new Mock<IEventRepository>();
        _mockBookingRepo = new Mock<IBookingRepository>();
        _mockNotificationService = new Mock<INotificationService>();
        _mockEmailNotificationService = new Mock<IEmailNotificationService>();
        _mockLogger = new Mock<ILogger<BookingService>>();

        _mockUnitOfWork.Setup(u => u.Events).Returns(_mockEventRepo.Object);
        _mockUnitOfWork.Setup(u => u.Bookings).Returns(_mockBookingRepo.Object);

        _bookingService = new BookingService(
            _mockUnitOfWork.Object,
            _mockNotificationService.Object,
            _mockEmailNotificationService.Object,
            _mockLogger.Object);
    }

    [XUnit.Fact]
    public async Task CancelBooking_WhenConfirmed_ShouldPromoteEarliestWaitlistedBookingToConfirmed()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var cancellingUserId = Guid.NewGuid();
        var waitlistedUserId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Keynote Address",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(10),
            EndDateUtc = now.AddDays(11),
            Capacity = 1,
            CreatedAtUtc = now
        };

        var confirmedBooking = new Booking
        {
            Id = bookingId,
            EventId = eventId,
            UserId = cancellingUserId,
            Status = BookingStatus.Confirmed,
            BookedAtUtc = now.AddDays(-2),
            CreatedAtUtc = now.AddDays(-2)
        };

        var earliestWaitlistBooking = new Booking
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = waitlistedUserId,
            Status = BookingStatus.Waitlisted,
            WaitlistPosition = 1,
            BookedAtUtc = now.AddDays(-1),
            CreatedAtUtc = now.AddDays(-1)
        };

        _mockBookingRepo.Setup(r => r.GetByIdWithDetailsAsync(bookingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(confirmedBooking);
        _mockBookingRepo.Setup(r => r.GetEarliestWaitlistedBookingAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(earliestWaitlistBooking);
        _mockEventRepo.Setup(r => r.GetByIdAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);

        // Act
        await _bookingService.CancelBookingAsync(bookingId, cancellingUserId, isSuperAdmin: false);

        // Assert
        confirmedBooking.Status.Should().Be(BookingStatus.Cancelled);
        confirmedBooking.CancelledAtUtc.Should().NotBeNull();

        earliestWaitlistBooking.Status.Should().Be(BookingStatus.Confirmed);
        earliestWaitlistBooking.WaitlistPosition.Should().BeNull();

        _mockBookingRepo.Verify(r => r.UpdateAsync(confirmedBooking, It.IsAny<CancellationToken>()), Times.Once);
        _mockBookingRepo.Verify(r => r.UpdateAsync(earliestWaitlistBooking, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);

        // Verify notifications sent
        _mockNotificationService.Verify(n => n.SendNotificationAsync(
            cancellingUserId,
            NotificationType.CancellationAlert,
            It.Is<string>(m => m.Contains("cancelled")),
            It.IsAny<CancellationToken>()), Times.Once);

        _mockNotificationService.Verify(n => n.SendNotificationAsync(
            waitlistedUserId,
            NotificationType.WaitlistPromotion,
            It.Is<string>(m => m.Contains("now confirmed")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [XUnit.Fact]
    public async Task CancelBooking_WhenNoWaitlistExists_ShouldCancelWithoutPromoting()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Open Webinar",
            Capacity = 50,
            CreatedAtUtc = now
        };

        var booking = new Booking
        {
            Id = bookingId,
            EventId = eventId,
            UserId = userId,
            Status = BookingStatus.Confirmed,
            BookedAtUtc = now.AddDays(-1),
            CreatedAtUtc = now.AddDays(-1)
        };

        _mockBookingRepo.Setup(r => r.GetByIdWithDetailsAsync(bookingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);
        _mockBookingRepo.Setup(r => r.GetEarliestWaitlistedBookingAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Booking?)null); // No one on waitlist
        _mockEventRepo.Setup(r => r.GetByIdAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);

        // Act
        await _bookingService.CancelBookingAsync(bookingId, userId, isSuperAdmin: false);

        // Assert
        booking.Status.Should().Be(BookingStatus.Cancelled);
        _mockBookingRepo.Verify(r => r.UpdateAsync(booking, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [XUnit.Fact]
    public async Task CancelBooking_WhenAttended_ShouldThrowBookingDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var bookingId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var booking = new Booking
        {
            Id = bookingId,
            EventId = Guid.NewGuid(),
            UserId = userId,
            Status = BookingStatus.Attended, // already attended
            BookedAtUtc = now.AddDays(-1)
        };

        _mockBookingRepo.Setup(r => r.GetByIdWithDetailsAsync(bookingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);

        // Act
        var act = () => _bookingService.CancelBookingAsync(bookingId, userId, isSuperAdmin: false);

        // Assert
        await act.Should().ThrowAsync<BookingDomainException>()
            .WithMessage("*already been marked as attended*");
    }
}
