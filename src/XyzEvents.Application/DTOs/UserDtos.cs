using XyzEvents.Domain.Enums;

namespace XyzEvents.Application.DTOs.Users;

public record UserProfileDto(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    bool IsActive,
    DateTime CreatedAtUtc
);

public record UpdateProfileRequestDto(
    string FullName
);

public record UpdateUserRoleRequestDto(
    UserRole Role
);

public record UpdateUserStatusRequestDto(
    bool IsActive
);
