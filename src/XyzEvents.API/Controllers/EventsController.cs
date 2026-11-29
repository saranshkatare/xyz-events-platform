using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.DTOs.Bookings;
using XyzEvents.Application.DTOs.Events;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Repositories;

namespace XyzEvents.API.Controllers;

public class EventsController : BaseApiController
{
    private readonly IEventService _eventService;
    private readonly IBookingService _bookingService;

    public EventsController(IEventService eventService, IBookingService bookingService)
    {
        _eventService = eventService;
        _bookingService = bookingService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<EventDto>>> GetEvents(
        [FromQuery] EventCategory? category,
        [FromQuery] EventStatus? status,
        [FromQuery] string? search,
        [FromQuery] DateTime? startDateFrom,
        [FromQuery] DateTime? startDateTo,
        [FromQuery] Guid? organiserId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var filter = new EventFilter(category, status, search, startDateFrom, startDateTo, organiserId, pageNumber, pageSize);
        var result = await _eventService.GetEventsAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<EventDto>> GetEventById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetEventByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<ActionResult<EventDto>> CreateEvent([FromBody] CreateEventRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _eventService.CreateEventAsync(request, CurrentUserId, cancellationToken);
        return CreatedAtAction(nameof(GetEventById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<ActionResult<EventDto>> UpdateEvent(Guid id, [FromBody] UpdateEventRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _eventService.UpdateEventAsync(id, request, CurrentUserId, IsSuperAdmin, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<IActionResult> DeleteEvent(Guid id, CancellationToken cancellationToken)
    {
        await _eventService.DeleteEventAsync(id, CurrentUserId, IsSuperAdmin, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<ActionResult<EventDto>> PublishEvent(Guid id, CancellationToken cancellationToken)
    {
        var result = await _eventService.PublishEventAsync(id, CurrentUserId, IsSuperAdmin, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<ActionResult<EventDto>> CancelEvent(Guid id, CancellationToken cancellationToken)
    {
        var result = await _eventService.CancelEventAsync(id, CurrentUserId, IsSuperAdmin, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/bookings")]
    [Authorize]
    public async Task<ActionResult<BookingDto>> BookEvent(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookingService.BookEventAsync(id, CurrentUserId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}/bookings")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> GetEventBookings(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookingService.GetEventBookingsAsync(id, CurrentUserId, IsSuperAdmin, cancellationToken);
        return Ok(result);
    }
}
