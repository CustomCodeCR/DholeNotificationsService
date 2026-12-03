using System.Text.Json;
using CustomCodeFramework.Redis.Streams.Abstractions;
using CustomCodeFramework.Redis.Streams.Messages;
using Dhole.Notifications.Infrastructure.Realtime;

namespace Dhole.Notifications.Workers.Streams;

/// <summary>Private realtime invalidation only; never creates a visible inbox message.</summary>
internal sealed class UserProfileChangedHandler(SystemNotificationRealtimeBus bus) : IRedisStreamMessageHandler
{
    public string MessageType => "auth.user_profile.changed.v1";

    public async Task HandleAsync(RedisStreamEnvelope envelope, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(envelope.PayloadJson) || StreamNotificationSafety.IsStale(envelope))
            return;
        using var doc = JsonDocument.Parse(envelope.PayloadJson);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("userId", out var user) || user.ValueKind != JsonValueKind.String ||
            !Guid.TryParse(user.GetString(), out var userId) || userId == Guid.Empty ||
            !root.TryGetProperty("eventId", out var evt) || evt.ValueKind != JsonValueKind.String ||
            !Guid.TryParse(evt.GetString(), out var eventId) || eventId == Guid.Empty)
            return;
        cancellationToken.ThrowIfCancellationRequested();
        await bus.PublishAsync(new SystemNotificationPush(
            eventId, eventId, userId, "system.user-profile.changed", null, null,
            "{}", "UserProfile", null, DateTime.UtcNow));
    }
}
