namespace XyzEvents.Application.DTOs.Auth;

public record RegisterRequestDto(
    string FullName,
    string Email,
    string Password,
    string? Role = "Participant"
);

public record LoginRequestDto(
    string Email,
    string Password
);

public record AuthResponseDto(
    string Token,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string Email,
    string FullName,
    string Role
);

public record RefreshTokenRequestDto(
    string Token,
    string RefreshToken
);

public record ForgotPasswordRequestDto(
    string Email
);

public record ResetPasswordRequestDto(
    string Email,
    string Token,
    string NewPassword
);
