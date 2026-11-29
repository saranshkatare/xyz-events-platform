using XyzEvents.Domain.Enums;

namespace XyzEvents.Application.DTOs.Notifications;

public record NotificationDto(
    Guid Id,
    Guid UserId,
    NotificationType Type,
    string Message,
    bool IsRead,
    DateTime CreatedAtUtc
);
