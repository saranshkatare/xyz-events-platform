using XyzEvents.Application.DTOs.Reports;
using XyzEvents.Application.DTOs.Settings;

namespace XyzEvents.Application.Services;

public interface IReportService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task<EventAttendanceReportDto> GetEventAttendanceReportAsync(Guid eventId, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task<byte[]> ExportEventAttendanceCsvAsync(Guid eventId, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
}

public interface ISettingService
{
    Task<IReadOnlyList<ApplicationSettingDto>> GetAllSettingsAsync(CancellationToken cancellationToken = default);
    Task<ApplicationSettingDto> UpdateSettingAsync(string key, UpdateSettingRequestDto request, CancellationToken cancellationToken = default);
}
