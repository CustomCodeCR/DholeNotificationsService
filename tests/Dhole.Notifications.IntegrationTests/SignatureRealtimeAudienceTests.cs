using Dhole.Notifications.Api.Hubs;
using System.Text.Json;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class SignatureRealtimeAudienceTests
{
    [TestMethod]
    public void OnlyFixedAuthorizedSignatureListIsAccepted()
    {
        var id = ResourceRealtimePolicy.SignatureListId;
        Assert.IsTrue(ResourceRealtimePolicy.TryCreate("content.signature-list", id.ToString("D"), out var resource));
        Assert.AreEqual("/api/content/email-signatures/realtime-access", ResourceRealtimePolicy.PathFor(resource));
        Assert.IsFalse(ResourceRealtimePolicy.TryCreate("content.signature-list", Guid.NewGuid().ToString("D"), out _));
        var eventId = Guid.NewGuid();
        var json = JsonSerializer.Serialize(new { eventId, eventType = "content.signature-list.changed.v1", schemaVersion = 1,
            aggregateType = "signature-list", aggregateId = id, aggregateVersion = 1, occurredAtUtc = DateTimeOffset.UtcNow,
            audienceRef = $"content:signature-list:{id:D}", producer = "DholeContentService" });
        Assert.IsTrue(NotificationsResourceStreamConsumer.TryParseEvent("dhole.content.realtime.v1", eventId.ToString("D"), json, out _));
    }
}
