using Dhole.Notifications.Api.Hubs;
using System.Text.Json;
using System.Security.Claims;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class SignatureRealtimeAudienceTests
{
    [TestMethod]
    public void ContentModuleRequiresBothListAndSubscriptionScopes()
    {
        var resource = new RealtimeResource("content.signature-list", ResourceRealtimePolicy.SignatureListId);
        Assert.IsTrue(ResourceRealtimePolicy.TryModuleFor(resource, out var module));
        ClaimsPrincipal With(params string[] scopes) => new(new ClaimsIdentity(
            scopes.Select(scope => new Claim("scope", scope)), "jwt"));
        Assert.IsFalse(ResourceRealtimePolicy.CanJoinModule(module, null));
        Assert.IsFalse(ResourceRealtimePolicy.CanJoinModule(module, With("content.signatures.view")));
        Assert.IsFalse(ResourceRealtimePolicy.CanJoinModule(module, With("dhole.content.signatures.view")));
        Assert.IsFalse(ResourceRealtimePolicy.CanJoinModule(module, With("dhole.content.signatures.subscribe")));
        Assert.IsTrue(ResourceRealtimePolicy.CanJoinModule(module, With("dhole.content.signatures.view", "dhole.content.signatures.subscribe")));
        Assert.IsFalse(ResourceRealtimePolicy.CanJoinModule(new RealtimeResource("module.content", Guid.NewGuid()),
            With("dhole.content.signatures.view", "dhole.content.signatures.subscribe")));
    }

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
