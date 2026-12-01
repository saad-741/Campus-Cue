namespace CampusCue.Services;

public interface IRealtimeNotificationService
{
    Task NotifyUserAsync(
        string userId,
        string message,
        string? url = null,
        CancellationToken cancellationToken = default);

    IReadOnlyList<NotificationPayload> GetRecentNotifications(string userId);
    void MarkRead(string userId, string notificationId);
    void MarkAllRead(string userId);
}
