using Dhole.Notifications.Api.Hubs;
using System.Text.Json;
using Xunit;

public sealed class MonitoringRealtimeTests
{
    [Fact]
    public void FixedMonitorResourceAndProducerOnly()
    {
        var id = ResourceRealtimePolicy.MonitoringStatusId;
        Assert.True(ResourceRealtimePolicy.TryCreate("monitoring.status", id.ToString("D"), out var resource));
        Assert.Equal("/api/monitoring/realtime-access", ResourceRealtimePolicy.PathFor(resource));
        Assert.False(ResourceRealtimePolicy.TryCreate("monitoring.status", Guid.NewGuid().ToString(), out _));
        var eventId = Guid.NewGuid();
        string Envelope(string producer) => JsonSerializer.Serialize(new {
            eventId, producer, schemaVersion = 1, eventType = "monitoring.status.changed.v1",
            aggregateType = "status", aggregateId = id, aggregateVersion = 1,
            audienceRef = $"monitoring:status:{id:D}", occurredAtUtc = DateTimeOffset.UtcNow
        });
        Assert.True(NotificationsResourceStreamConsumer.TryParseEvent("dhole.monitoring.realtime.v1",
            eventId.ToString(), Envelope("DholeMonitoring"), out _));
        Assert.False(NotificationsResourceStreamConsumer.TryParseEvent("dhole.monitoring.realtime.v1",
            eventId.ToString(), Envelope("OtherProducer"), out _));
    }
}
