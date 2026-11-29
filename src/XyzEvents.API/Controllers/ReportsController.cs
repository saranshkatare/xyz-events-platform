using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.DTOs.Reports;
using XyzEvents.Application.Services;

namespace XyzEvents.API.Controllers;

[Authorize(Roles = "SuperAdmin,EventOrganiser")]
public class ReportsController : BaseApiController
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats(CancellationToken cancellationToken)
    {
        var stats = await _reportService.GetDashboardStatsAsync(CurrentUserId, IsSuperAdmin, cancellationToken);
        return Ok(stats);
    }

    [HttpGet("events/{eventId:guid}/attendance")]
    public async Task<ActionResult<EventAttendanceReportDto>> GetEventAttendanceReport(Guid eventId, CancellationToken cancellationToken)
    {
        var report = await _reportService.GetEventAttendanceReportAsync(eventId, CurrentUserId, IsSuperAdmin, cancellationToken);
        return Ok(report);
    }

    [HttpGet("events/{eventId:guid}/attendance-csv")]
    public async Task<IActionResult> ExportEventAttendanceCsv(Guid eventId, CancellationToken cancellationToken)
    {
        var bytes = await _reportService.ExportEventAttendanceCsvAsync(eventId, CurrentUserId, IsSuperAdmin, cancellationToken);
        return File(bytes, "text/csv", $"attendance-event-{eventId:N}.csv");
    }
}
