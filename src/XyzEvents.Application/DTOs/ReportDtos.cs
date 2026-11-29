namespace XyzEvents.Application.DTOs.Reports;

public record CategoryBreakdownDto(
    string Category,
    int Count
);

public record StatusBreakdownDto(
    string Status,
    int Count
);

public record DashboardStatsDto(
    int TotalEvents,
    int TotalConfirmedBookings,
    int TotalWaitlistedBookings,
    int TotalCancelledBookings,
    int TotalAttendedBookings,
    double OverallFillRatePercentage,
    double OverallAttendanceRatePercentage,
    IReadOnlyList<CategoryBreakdownDto> EventsByCategory,
    IReadOnlyList<StatusBreakdownDto> EventsByStatus
);

public record ParticipantAttendanceItemDto(
    Guid BookingId,
    Guid UserId,
    string ParticipantName,
    string ParticipantEmail,
    string BookingStatus,
    int? WaitlistPosition,
    DateTime BookedAtUtc,
    DateTime? CancelledAtUtc
);

public record EventAttendanceReportDto(
    Guid EventId,
    string EventTitle,
    int Capacity,
    int ConfirmedCount,
    int WaitlistedCount,
    int CancelledCount,
    int AttendedCount,
    double FillRatePercentage,
    double AttendanceRatePercentage,
    IReadOnlyList<ParticipantAttendanceItemDto> Participants
);
