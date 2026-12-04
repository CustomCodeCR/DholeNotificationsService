using Dhole.Notifications.Api.Hubs;
using System.Text.Json;
using Xunit;

namespace Dhole.Notifications.IntegrationTests;

public sealed class SignatureRealtimeAudienceTests
{
    [Fact]
    public void OnlyFixedAuthorizedSignatureListIsAccepted()
    {
        var id = ResourceRealtimePolicy.SignatureListId;
        Assert.True(ResourceRealtimePolicy.TryCreate("content.signature-list", id.ToString("D"), out var resource));
        Assert.Equal("/api/content/email-signatures/realtime-access", ResourceRealtimePolicy.PathFor(resource));
        Assert.False(ResourceRealtimePolicy.TryCreate("content.signature-list", Guid.NewGuid().ToString("D"), out _));
        var eventId = Guid.NewGuid();
        var json = JsonSerializer.Serialize(new { eventId, eventType = "content.signature-list.changed.v1", schemaVersion = 1,
            aggregateType = "signature-list", aggregateId = id, aggregateVersion = 1, occurredAtUtc = DateTimeOffset.UtcNow,
            audienceRef = $"content:signature-list:{id:D}", producer = "DholeContentService" });
        Assert.True(NotificationsResourceStreamConsumer.TryParseEvent("dhole.content.realtime.v1", eventId.ToString("D"), json, out _));
    }
}
