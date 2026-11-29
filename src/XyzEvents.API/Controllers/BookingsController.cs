using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.DTOs.Bookings;
using XyzEvents.Application.Services;

namespace XyzEvents.API.Controllers;

[Authorize]
public class BookingsController : BaseApiController
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> CancelBooking(Guid id, CancellationToken cancellationToken)
    {
        await _bookingService.CancelBookingAsync(id, CurrentUserId, IsSuperAdmin, cancellationToken);
        return NoContent();
    }

    [HttpGet("my-history")]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> GetMyBookingHistory(CancellationToken cancellationToken)
    {
        var result = await _bookingService.GetMyBookingHistoryAsync(CurrentUserId, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{id:guid}/attendance")]
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public async Task<ActionResult<BookingDto>> UpdateAttendance(Guid id, [FromBody] UpdateAttendanceRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _bookingService.UpdateAttendanceAsync(id, request, CurrentUserId, IsSuperAdmin, cancellationToken);
        return Ok(result);
    }
}
