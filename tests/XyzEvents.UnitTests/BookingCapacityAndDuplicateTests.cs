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

public class BookingCapacityAndDuplicateTests
{
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<IEventRepository> _mockEventRepo;
    private readonly Mock<IBookingRepository> _mockBookingRepo;
    private readonly Mock<INotificationService> _mockNotificationService;
    private readonly Mock<IEmailNotificationService> _mockEmailNotificationService;
    private readonly Mock<ILogger<BookingService>> _mockLogger;
    private readonly BookingService _bookingService;

    public BookingCapacityAndDuplicateTests()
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
    public async Task BookEvent_WhenCapacityAvailable_ShouldCreateConfirmedBooking()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Tech Talk",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(7),
            EndDateUtc = now.AddDays(8),
            Capacity = 10,
            CreatedAtUtc = now
        };

        _mockEventRepo.Setup(r => r.GetByIdWithDetailsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _mockBookingRepo.Setup(r => r.GetActiveBookingAsync(eventId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Booking?)null);
        _mockEventRepo.Setup(r => r.GetConfirmedCountAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5); // 5 < 10

        Booking? savedBooking = null;
        _mockBookingRepo.Setup(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .Callback<Booking, CancellationToken>((b, _) => savedBooking = b)
            .ReturnsAsync((Booking b, CancellationToken _) => b);

        // Act
        var result = await _bookingService.BookEventAsync(eventId, userId);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(BookingStatus.Confirmed);
        result.WaitlistPosition.Should().BeNull();

        savedBooking.Should().NotBeNull();
        savedBooking!.Status.Should().Be(BookingStatus.Confirmed);
        savedBooking.WaitlistPosition.Should().BeNull();

        _mockUnitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockNotificationService.Verify(n => n.SendNotificationAsync(
            userId,
            NotificationType.BookingConfirmation,
            It.Is<string>(m => m.Contains("confirmed")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [XUnit.Fact]
    public async Task BookEvent_WhenAtOrOverCapacity_ShouldCreateWaitlistedBookingWithNextPosition()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Full Conference",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(7),
            EndDateUtc = now.AddDays(8),
            Capacity = 10,
            CreatedAtUtc = now
        };

        _mockEventRepo.Setup(r => r.GetByIdWithDetailsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _mockBookingRepo.Setup(r => r.GetActiveBookingAsync(eventId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Booking?)null);
        _mockEventRepo.Setup(r => r.GetConfirmedCountAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(10); // 10 == 10
        _mockBookingRepo.Setup(r => r.GetNextWaitlistPositionAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(4); // 3 already on waitlist, next is 4

        Booking? savedBooking = null;
        _mockBookingRepo.Setup(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .Callback<Booking, CancellationToken>((b, _) => savedBooking = b)
            .ReturnsAsync((Booking b, CancellationToken _) => b);

        // Act
        var result = await _bookingService.BookEventAsync(eventId, userId);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(BookingStatus.Waitlisted);
        result.WaitlistPosition.Should().Be(4);

        savedBooking.Should().NotBeNull();
        savedBooking!.Status.Should().Be(BookingStatus.Waitlisted);
        savedBooking.WaitlistPosition.Should().Be(4);

        _mockNotificationService.Verify(n => n.SendNotificationAsync(
            userId,
            NotificationType.WaitlistPromotion,
            It.Is<string>(m => m.Contains("position 4")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [XUnit.Fact]
    public async Task BookEvent_WhenUserAlreadyHasConfirmedRegistration_ShouldThrowBookingDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Duplicate Test Event",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(5),
            EndDateUtc = now.AddDays(6),
            Capacity = 20,
            CreatedAtUtc = now
        };

        var existingBooking = Booking.CreateConfirmed(eventId, userId, now.AddHours(-1));

        _mockEventRepo.Setup(r => r.GetByIdWithDetailsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _mockBookingRepo.Setup(r => r.GetActiveBookingAsync(eventId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingBooking);

        // Act
        var act = () => _bookingService.BookEventAsync(eventId, userId);

        // Assert
        await act.Should().ThrowAsync<BookingDomainException>()
            .WithMessage("*already has an active confirmed registration*");

        _mockUnitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockBookingRepo.Verify(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [XUnit.Fact]
    public async Task BookEvent_WhenUserAlreadyWaitlisted_ShouldThrowBookingDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Duplicate Waitlist Test",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(5),
            EndDateUtc = now.AddDays(6),
            Capacity = 10,
            CreatedAtUtc = now
        };

        var existingBooking = Booking.CreateWaitlisted(eventId, userId, 2, now.AddHours(-1));

        _mockEventRepo.Setup(r => r.GetByIdWithDetailsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _mockBookingRepo.Setup(r => r.GetActiveBookingAsync(eventId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingBooking);

        // Act
        var act = () => _bookingService.BookEventAsync(eventId, userId);

        // Assert
        await act.Should().ThrowAsync<BookingDomainException>()
            .WithMessage("*already has an active waitlisted registration*");

        _mockUnitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockBookingRepo.Verify(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [XUnit.Fact]
    public async Task BookEvent_WhenEventIsNotPublished_ShouldThrowBookingDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "Draft Event",
            Status = EventStatus.Draft, // not open
            StartDateUtc = now.AddDays(5),
            EndDateUtc = now.AddDays(6),
            Capacity = 20,
            CreatedAtUtc = now
        };

        _mockEventRepo.Setup(r => r.GetByIdWithDetailsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);

        // Act
        var act = () => _bookingService.BookEventAsync(eventId, userId);

        // Assert
        await act.Should().ThrowAsync<BookingDomainException>()
            .WithMessage("*not currently open for registration*");
    }
}
