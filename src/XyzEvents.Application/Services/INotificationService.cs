using XyzEvents.Application.DTOs.Notifications;
using XyzEvents.Domain.Enums;

namespace XyzEvents.Application.Services;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default);
    Task SendNotificationAsync(Guid userId, NotificationType type, string message, CancellationToken cancellationToken = default);
}

public interface IEmailNotificationService
{
    Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
}
