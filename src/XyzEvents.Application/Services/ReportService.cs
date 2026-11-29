using System.Text;
using XyzEvents.Application.DTOs.Reports;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;
using XyzEvents.Domain.Repositories;

namespace XyzEvents.Application.Services;

public class ReportService : IReportService
{
    private readonly IUnitOfWork _unitOfWork;

    public ReportService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var allEvents = await _unitOfWork.Events.GetAllAsync(cancellationToken);
        var scopedEvents = isSuperAdmin ? allEvents : allEvents.Where(e => e.OrganiserId == currentUserId).ToList();

        var scopedEventIds = scopedEvents.Select(e => e.Id).ToHashSet();

        var totalEvents = scopedEvents.Count;

        var categoryBreakdown = Enum.GetValues<EventCategory>()
            .Select(c => new CategoryBreakdownDto(c.ToString(), scopedEvents.Count(e => e.Category == c)))
            .ToList();

        var statusBreakdown = Enum.GetValues<EventStatus>()
            .Select(s => new StatusBreakdownDto(s.ToString(), scopedEvents.Count(e => e.Status == s)))
            .ToList();

        int totalConfirmed = 0;
        int totalWaitlisted = 0;
        int totalCancelled = 0;
        int totalAttended = 0;
        int totalCapacity = scopedEvents.Sum(e => e.Capacity);

        foreach (var ev in scopedEvents)
        {
            var bookings = await _unitOfWork.Bookings.GetEventBookingsAsync(ev.Id, cancellationToken);
            totalConfirmed += bookings.Count(b => b.Status == BookingStatus.Confirmed);
            totalWaitlisted += bookings.Count(b => b.Status == BookingStatus.Waitlisted);
            totalCancelled += bookings.Count(b => b.Status == BookingStatus.Cancelled);
            totalAttended += bookings.Count(b => b.Status == BookingStatus.Attended);
        }

        var overallFillRate = totalCapacity > 0 
            ? Math.Round(((double)(totalConfirmed + totalAttended) / totalCapacity) * 100, 2) 
            : 0;

        var overallAttendanceRate = (totalConfirmed + totalAttended) > 0 
            ? Math.Round(((double)totalAttended / (totalConfirmed + totalAttended)) * 100, 2) 
            : 0;

        return new DashboardStatsDto(
            totalEvents,
            totalConfirmed,
            totalWaitlisted,
            totalCancelled,
            totalAttended,
            overallFillRate,
            overallAttendanceRate,
            categoryBreakdown,
            statusBreakdown
        );
    }

    public async Task<EventAttendanceReportDto> GetEventAttendanceReportAsync(Guid eventId, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(eventId, cancellationToken);
        if (ev == null)
        {
            throw new NotFoundException(nameof(Event), eventId);
        }

        if (!isSuperAdmin && ev.OrganiserId != currentUserId)
        {
            throw new EventDomainException("You do not have permission to view reports for this event.");
        }

        var bookings = await _unitOfWork.Bookings.GetEventBookingsAsync(eventId, cancellationToken);

        var confirmedCount = bookings.Count(b => b.Status == BookingStatus.Confirmed);
        var waitlistedCount = bookings.Count(b => b.Status == BookingStatus.Waitlisted);
        var cancelledCount = bookings.Count(b => b.Status == BookingStatus.Cancelled);
        var attendedCount = bookings.Count(b => b.Status == BookingStatus.Attended);

        var fillRate = ev.Capacity > 0
            ? Math.Round(((double)(confirmedCount + attendedCount) / ev.Capacity) * 100, 2)
            : 0;

        var attendanceRate = (confirmedCount + attendedCount) > 0
            ? Math.Round(((double)attendedCount / (confirmedCount + attendedCount)) * 100, 2)
            : 0;

        var participantItems = bookings.Select(b => new ParticipantAttendanceItemDto(
            b.Id,
            b.UserId,
            b.User?.FullName ?? "Unknown",
            b.User?.Email ?? "Unknown",
            b.Status.ToString(),
            b.WaitlistPosition,
            b.BookedAtUtc,
            b.CancelledAtUtc
        )).ToList();

        return new EventAttendanceReportDto(
            ev.Id,
            ev.Title,
            ev.Capacity,
            confirmedCount,
            waitlistedCount,
            cancelledCount,
            attendedCount,
            fillRate,
            attendanceRate,
            participantItems
        );
    }

    public async Task<byte[]> ExportEventAttendanceCsvAsync(Guid eventId, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        var report = await GetEventAttendanceReportAsync(eventId, currentUserId, isSuperAdmin, cancellationToken);
        var sb = new StringBuilder();

        // CSV Header
        sb.AppendLine("BookingId,UserId,ParticipantName,ParticipantEmail,Status,WaitlistPosition,BookedAtUtc,CancelledAtUtc");

        foreach (var p in report.Participants)
        {
            var line = $"{EscapeCsv(p.BookingId.ToString())},{EscapeCsv(p.UserId.ToString())},{EscapeCsv(p.ParticipantName)},{EscapeCsv(p.ParticipantEmail)},{EscapeCsv(p.BookingStatus)},{p.WaitlistPosition?.ToString() ?? string.Empty},{p.BookedAtUtc:u},{p.CancelledAtUtc?.ToString("u") ?? string.Empty}";
            sb.AppendLine(line);
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string EscapeCsv(string field)
    {
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
        {
            return $"\"{field.Replace("\"", "\"\"")}\"";
        }
        return field;
    }
}
