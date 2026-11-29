using Microsoft.Extensions.Logging;
using XyzEvents.Application.DTOs.Notifications;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;
using XyzEvents.Domain.Repositories;

namespace XyzEvents.Application.Services;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IUnitOfWork unitOfWork, ILogger<NotificationService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var notifications = await _unitOfWork.Notifications.GetUserNotificationsAsync(userId, cancellationToken);
        return notifications.Select(n => new NotificationDto(
            n.Id,
            n.UserId,
            n.Type,
            n.Message,
            n.IsRead,
            n.CreatedAtUtc
        )).ToList();
    }

    public async Task MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(notificationId, cancellationToken);
        if (notification == null)
        {
            throw new NotFoundException(nameof(Notification), notificationId);
        }

        if (notification.UserId != userId)
        {
            throw new DomainException("You cannot mark notifications belonging to other users as read.");
        }

        notification.MarkAsRead(DateTime.UtcNow);
        await _unitOfWork.Notifications.UpdateAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SendNotificationAsync(Guid userId, NotificationType type, string message, CancellationToken cancellationToken = default)
    {
        var notif = Notification.Create(userId, type, message, DateTime.UtcNow);
        await _unitOfWork.Notifications.AddAsync(notif, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Sent notification {Type} to User {UserId}: {Message}", type, userId, message);
    }
}

public class EmailNotificationService : IEmailNotificationService
{
    private readonly ILogger<EmailNotificationService> _logger;

    public EmailNotificationService(ILogger<EmailNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        // Email abstraction that cleanly logs or dispatches without breaking local development
        _logger.LogInformation("[DISPATCH EMAIL] To: {ToEmail} | Subject: {Subject} | Body: {Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}
