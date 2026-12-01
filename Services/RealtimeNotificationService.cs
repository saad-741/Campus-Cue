using CampusCue.Hubs;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.SignalR;

namespace CampusCue.Services;

public sealed class RealtimeNotificationService(
    IHubContext<NotificationHub> hubContext,
    IMemoryCache memoryCache)
    : IRealtimeNotificationService
{
    private const int MaxNotifications = 50;
    private static readonly TimeSpan InboxLifetime = TimeSpan.FromDays(30);
    private readonly object _cacheLock = new();

    public Task NotifyUserAsync(
        string userId,
        string message,
        string? url = null,
        CancellationToken cancellationToken = default)
    {
        var notification = new NotificationPayload(
            Guid.NewGuid().ToString("N"), message, url, DateTimeOffset.UtcNow);
        lock (_cacheLock)
        {
            var inbox = GetInbox(userId);
            inbox.Insert(0, notification);
            if (inbox.Count > MaxNotifications)
            {
                inbox.RemoveRange(MaxNotifications, inbox.Count - MaxNotifications);
            }
            memoryCache.Set(CacheKey(userId), inbox, InboxLifetime);
        }

        return hubContext.Clients.Group(NotificationHub.UserGroup(userId))
            .SendAsync("ReceiveNotification", notification, cancellationToken);
    }

    public IReadOnlyList<NotificationPayload> GetRecentNotifications(string userId)
    {
        lock (_cacheLock)
        {
            return GetInbox(userId).ToArray();
        }
    }

    public void MarkRead(string userId, string notificationId)
    {
        lock (_cacheLock)
        {
            var inbox = GetInbox(userId);
            var index = inbox.FindIndex(item => item.Id == notificationId);
            if (index >= 0 && !inbox[index].IsRead)
            {
                inbox[index] = inbox[index] with { IsRead = true };
                memoryCache.Set(CacheKey(userId), inbox, InboxLifetime);
            }
        }
    }

    public void MarkAllRead(string userId)
    {
        lock (_cacheLock)
        {
            var inbox = GetInbox(userId);
            for (var index = 0; index < inbox.Count; index++)
            {
                inbox[index] = inbox[index] with { IsRead = true };
            }
            memoryCache.Set(CacheKey(userId), inbox, InboxLifetime);
        }
    }

    private List<NotificationPayload> GetInbox(string userId)
    {
        if (memoryCache.TryGetValue(CacheKey(userId), out List<NotificationPayload>? inbox) && inbox is not null)
        {
            return inbox;
        }

        inbox = [];
        memoryCache.Set(CacheKey(userId), inbox, InboxLifetime);
        return inbox;
    }

    private static string CacheKey(string userId) => $"notifications:inbox:{userId}";
}
