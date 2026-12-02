using System.Text.Json;
using Dhole.Notifications.Persistence.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Dhole.Notifications.UnitTests;

[TestClass]
public sealed class AnalyticsChangeTests
{
    [TestMethod]
    public void NotificationHintContainsNoRecipientOrMessageContent()
    {
        Assert.IsFalse(AnalyticsChange.IsEnabled(null));
        var id = Guid.NewGuid();
        var message = AnalyticsChange.Create(id,"updated",DateTimeOffset.UtcNow);
        using var doc = JsonDocument.Parse(message.PayloadJson);
        Assert.AreEqual(id,doc.RootElement.GetProperty("recordId").GetGuid());
        Assert.AreEqual("message",doc.RootElement.GetProperty("entityKind").GetString());
        Assert.IsTrue(doc.RootElement.EnumerateObject().Select(x=>x.Name).ToHashSet().SetEquals(
            new[]{"eventId","sourceService","eventName","schemaVersion","occurredAtUtc","entityKind","recordId","action"}));
        Assert.ThrowsExactly<ArgumentException>(()=>AnalyticsChange.Create(id,"sent",DateTimeOffset.UtcNow));
        var config = new ConfigurationBuilder().Build();
        Assert.AreEqual(AnalyticsChange.StreamName,AnalyticsChange.ResolveStream(config));
        config["Redis:AnalyticsIngestion:StreamName"]="dhole.notifications.events";
        Assert.ThrowsExactly<InvalidOperationException>(()=>AnalyticsChange.ResolveStream(config));
    }
}
