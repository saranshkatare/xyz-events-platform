using XyzEvents.Domain.Common;
using XyzEvents.Domain.Enums;

namespace XyzEvents.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;

    public ApplicationUser? User { get; set; }

    public static Notification Create(Guid userId, NotificationType type, string message, DateTime utcNow)
    {
        return new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Message = message,
            IsRead = false,
            CreatedAtUtc = utcNow
        };
    }

    public void MarkAsRead(DateTime utcNow)
    {
        IsRead = true;
        UpdatedAtUtc = utcNow;
    }
}
