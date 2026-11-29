namespace XyzEvents.Application.DTOs.Settings;

public record ApplicationSettingDto(
    Guid Id,
    string Key,
    string Value,
    string Description,
    DateTime UpdatedAtUtc
);

public record UpdateSettingRequestDto(
    string Value,
    string Description
);
