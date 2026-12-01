namespace CampusCue.Services;

public sealed record NotificationPayload(
    string Id,
    string Message,
    string? Url,
    DateTimeOffset CreatedAtUtc,
    bool IsRead = false);
