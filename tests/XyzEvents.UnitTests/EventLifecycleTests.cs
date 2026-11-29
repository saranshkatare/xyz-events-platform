using FluentAssertions;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;
using XUnit = Xunit;

namespace XyzEvents.UnitTests;

public class EventLifecycleTests
{
    [XUnit.Fact]
    public void NewEvent_ShouldDefaultToDraftStatus_AndHaveProvidedProperties()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var start = now.AddDays(7);
        var end = now.AddDays(8);
        var organiserId = Guid.NewGuid();

        // Act
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Cloud Summit 2026",
            Description = "Tech conference",
            Category = EventCategory.TechnicalConference,
            LocationOrMeetingLink = "Main Hall",
            StartDateUtc = start,
            EndDateUtc = end,
            Capacity = 100,
            OrganiserId = organiserId,
            CreatedAtUtc = now
        };

        // Assert
        ev.Status.Should().Be(EventStatus.Draft);
        ev.Capacity.Should().Be(100);
        ev.IsOpenForBooking(now).Should().BeFalse("Draft events must not be open for booking");
    }

    [XUnit.Fact]
    public void Publish_WhenInDraftAndFutureStartDate_ShouldTransitionToPublished()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "AI Workshop",
            Category = EventCategory.Workshop,
            Status = EventStatus.Draft,
            StartDateUtc = now.AddDays(5),
            EndDateUtc = now.AddDays(6),
            Capacity = 50,
            CreatedAtUtc = now
        };

        // Act
        ev.Publish(now);

        // Assert
        ev.Status.Should().Be(EventStatus.Published);
        ev.IsOpenForBooking(now).Should().BeTrue();
    }

    [XUnit.Fact]
    public void Publish_WhenStartDateIsInThePast_ShouldThrowEventDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Past Event",
            Status = EventStatus.Draft,
            StartDateUtc = now.AddDays(-1),
            EndDateUtc = now.AddHours(2),
            Capacity = 50,
            CreatedAtUtc = now
        };

        // Act
        var act = () => ev.Publish(now);

        // Assert
        act.Should().Throw<EventDomainException>()
            .WithMessage("*past*");
    }

    [XUnit.Fact]
    public void Publish_WhenNotInDraftStatus_ShouldThrowEventDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Already Published Event",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(5),
            EndDateUtc = now.AddDays(6),
            Capacity = 50,
            CreatedAtUtc = now
        };

        // Act
        var act = () => ev.Publish(now);

        // Assert
        act.Should().Throw<EventDomainException>()
            .WithMessage("*Only Draft events can be published*");
    }

    [XUnit.Fact]
    public void Cancel_WhenPublished_ShouldTransitionToCancelled()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Webinar Event",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(3),
            EndDateUtc = now.AddDays(4),
            Capacity = 30,
            CreatedAtUtc = now
        };

        // Act
        ev.Cancel(now);

        // Assert
        ev.Status.Should().Be(EventStatus.Cancelled);
        ev.IsOpenForBooking(now).Should().BeFalse();
    }

    [XUnit.Fact]
    public void Cancel_WhenCompleted_ShouldThrowEventDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Completed Event",
            Status = EventStatus.Completed,
            StartDateUtc = now.AddDays(-2),
            EndDateUtc = now.AddDays(-1),
            Capacity = 30,
            CreatedAtUtc = now
        };

        // Act
        var act = () => ev.Cancel(now);

        // Assert
        act.Should().Throw<EventDomainException>()
            .WithMessage("*Completed events cannot be cancelled*");
    }

    [XUnit.Fact]
    public void SetCapacity_WhenBelowCurrentConfirmedBookings_ShouldThrowEventDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Popular Training",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(10),
            EndDateUtc = now.AddDays(11),
            Capacity = 50,
            CreatedAtUtc = now
        };

        const int currentConfirmedBookings = 40;

        // Act
        var act = () => ev.SetCapacity(35, currentConfirmedBookings, now);

        // Assert
        act.Should().Throw<EventDomainException>()
            .WithMessage("*Cannot reduce capacity to 35 because there are already 40 confirmed bookings*");
    }

    [XUnit.Fact]
    public void SetCapacity_WhenValidAndAboveConfirmedBookings_ShouldUpdateCapacity()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Internal Training",
            Status = EventStatus.Published,
            StartDateUtc = now.AddDays(10),
            EndDateUtc = now.AddDays(11),
            Capacity = 50,
            CreatedAtUtc = now
        };

        // Act
        ev.SetCapacity(60, 40, now);

        // Assert
        ev.Capacity.Should().Be(60);
    }

    [XUnit.Fact]
    public void SetCapacity_WhenZeroOrNegative_ShouldThrowEventDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Capacity = 50,
            CreatedAtUtc = now
        };

        // Act & Assert
        var actZero = () => ev.SetCapacity(0, 0, now);
        actZero.Should().Throw<EventDomainException>().WithMessage("*greater than zero*");

        var actNegative = () => ev.SetCapacity(-5, 0, now);
        actNegative.Should().Throw<EventDomainException>().WithMessage("*greater than zero*");
    }

    [XUnit.Fact]
    public void UpdateDetails_WhenEndDateBeforeStartDate_ShouldThrowEventDomainException()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Workshop",
            Status = EventStatus.Draft,
            StartDateUtc = now.AddDays(5),
            EndDateUtc = now.AddDays(6),
            Capacity = 20,
            CreatedAtUtc = now
        };

        // Act
        var act = () => ev.UpdateDetails(
            "Updated",
            "Desc",
            EventCategory.Workshop,
            "Room 1",
            now.AddDays(10),
            now.AddDays(9), // invalid: before start date
            now);

        // Assert
        act.Should().Throw<EventDomainException>()
            .WithMessage("*strictly after*");
    }
}
