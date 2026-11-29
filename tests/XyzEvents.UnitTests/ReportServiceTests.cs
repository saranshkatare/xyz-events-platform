using System.Text;
using FluentAssertions;
using Moq;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Repositories;
using XUnit = Xunit;

namespace XyzEvents.UnitTests;

public class ReportServiceTests
{
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<IEventRepository> _mockEventRepo;
    private readonly Mock<IBookingRepository> _mockBookingRepo;
    private readonly ReportService _reportService;

    public ReportServiceTests()
    {
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockEventRepo = new Mock<IEventRepository>();
        _mockBookingRepo = new Mock<IBookingRepository>();

        _mockUnitOfWork.Setup(u => u.Events).Returns(_mockEventRepo.Object);
        _mockUnitOfWork.Setup(u => u.Bookings).Returns(_mockBookingRepo.Object);

        _reportService = new ReportService(_mockUnitOfWork.Object);
    }

    [XUnit.Fact]
    public async Task GetDashboardStats_ForSuperAdmin_ShouldAggregateAcrossAllEvents()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var org1 = Guid.NewGuid();
        var org2 = Guid.NewGuid();

        var ev1 = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Event 1",
            OrganiserId = org1,
            Capacity = 100,
            Status = EventStatus.Published,
            Category = EventCategory.TechnicalConference,
            CreatedAtUtc = now
        };

        var ev2 = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Event 2",
            OrganiserId = org2,
            Capacity = 50,
            Status = EventStatus.Published,
            Category = EventCategory.Workshop,
            CreatedAtUtc = now
        };

        var allEvents = new List<Event> { ev1, ev2 };
        _mockEventRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(allEvents);

        var ev1Bookings = new List<Booking>
        {
            new() { Id = Guid.NewGuid(), EventId = ev1.Id, Status = BookingStatus.Confirmed, BookedAtUtc = now },
            new() { Id = Guid.NewGuid(), EventId = ev1.Id, Status = BookingStatus.Confirmed, BookedAtUtc = now },
            new() { Id = Guid.NewGuid(), EventId = ev1.Id, Status = BookingStatus.Attended, BookedAtUtc = now },
            new() { Id = Guid.NewGuid(), EventId = ev1.Id, Status = BookingStatus.Waitlisted, WaitlistPosition = 1, BookedAtUtc = now }
        };

        var ev2Bookings = new List<Booking>
        {
            new() { Id = Guid.NewGuid(), EventId = ev2.Id, Status = BookingStatus.Confirmed, BookedAtUtc = now },
            new() { Id = Guid.NewGuid(), EventId = ev2.Id, Status = BookingStatus.Cancelled, BookedAtUtc = now }
        };

        _mockBookingRepo.Setup(r => r.GetEventBookingsAsync(ev1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev1Bookings);
        _mockBookingRepo.Setup(r => r.GetEventBookingsAsync(ev2.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev2Bookings);

        // Act
        var stats = await _reportService.GetDashboardStatsAsync(Guid.NewGuid(), isSuperAdmin: true);

        // Assert
        stats.TotalEvents.Should().Be(2);
        stats.TotalConfirmedBookings.Should().Be(3); // 2 in ev1 + 1 in ev2
        stats.TotalAttendedBookings.Should().Be(1);
        stats.TotalWaitlistedBookings.Should().Be(1);
        stats.TotalCancelledBookings.Should().Be(1);

        // Fill rate: (3 confirmed + 1 attended) / 150 total capacity = 4 / 150 = 2.67%
        stats.OverallFillRatePercentage.Should().Be(2.67);

        // Attendance rate: 1 attended / (3 confirmed + 1 attended) = 1/4 = 25%
        stats.OverallAttendanceRatePercentage.Should().Be(25.0);
    }

    [XUnit.Fact]
    public async Task ExportEventAttendanceCsv_ShouldGenerateValidCsvHeaderAndRows()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var organiserId = Guid.NewGuid();

        var ev = new Event
        {
            Id = eventId,
            Title = "DevOps, Cloud & Infrastructure Summit",
            OrganiserId = organiserId,
            Capacity = 100,
            CreatedAtUtc = now
        };

        var booking1 = new Booking
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = Guid.NewGuid(),
            Status = BookingStatus.Confirmed,
            BookedAtUtc = now,
            User = new ApplicationUser { FullName = "Alice Doe", Email = "alice@example.com" }
        };

        var booking2 = new Booking
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = Guid.NewGuid(),
            Status = BookingStatus.Waitlisted,
            WaitlistPosition = 1,
            BookedAtUtc = now,
            User = new ApplicationUser { FullName = "Bob, Jr.", Email = "bob@example.com" }
        };

        _mockEventRepo.Setup(r => r.GetByIdAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ev);
        _mockBookingRepo.Setup(r => r.GetEventBookingsAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Booking> { booking1, booking2 });

        // Act
        var csvBytes = await _reportService.ExportEventAttendanceCsvAsync(eventId, organiserId, isSuperAdmin: false);
        var csvString = Encoding.UTF8.GetString(csvBytes);

        // Assert
        csvString.Should().NotBeNullOrEmpty();
        var lines = csvString.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        lines.Length.Should().Be(3); // 1 header + 2 participant rows
        lines[0].Should().Be("BookingId,UserId,ParticipantName,ParticipantEmail,Status,WaitlistPosition,BookedAtUtc,CancelledAtUtc");
        lines[1].Should().Contain("Alice Doe").And.Contain("alice@example.com").And.Contain("Confirmed");
        lines[2].Should().Contain("\"Bob, Jr.\"").And.Contain("bob@example.com").And.Contain("Waitlisted").And.Contain("1");
    }
}
