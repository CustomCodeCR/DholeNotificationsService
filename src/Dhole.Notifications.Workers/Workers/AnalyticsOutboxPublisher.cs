using System.Text.Json;
using CustomCodeFramework.Messaging.Outbox;
using CustomCodeFramework.Redis.Streams.Abstractions;
using CustomCodeFramework.Redis.Streams.Messages;
using Dhole.Notifications.Persistence.DbContexts;
using Dhole.Notifications.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Dhole.Notifications.Workers.Workers;

/// <summary>Publishes only committed metadata hints. Duplicates are handled by the warehouse receipt.</summary>
public sealed class AnalyticsOutboxPublisher(IServiceScopeFactory scopeFactory,IConfiguration config,
    ILogger<AnalyticsOutboxPublisher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!AnalyticsChange.IsEnabled(config)) return;
        var stream=AnalyticsChange.ResolveStream(config);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope=scopeFactory.CreateAsyncScope();
                var db=scope.ServiceProvider.GetRequiredService<ServiceDbContext>();
                var publisher=scope.ServiceProvider.GetRequiredService<IRedisStreamPublisher>();
                var messages=await db.OutboxMessages
                    .Where(m=>m.EventName==AnalyticsChange.EventName &&
                        (m.Status==OutboxMessageStatus.Pending ||
                         (m.Status==OutboxMessageStatus.Failed && m.RetryCount<10)))
                    .OrderBy(m=>m.CreatedAtUtc).Take(25).ToListAsync(stoppingToken);
                foreach(var message in messages)
                {
                    try
                    {
                        stoppingToken.ThrowIfCancellationRequested();
                        await publisher.PublishAsync(new RedisStreamMessage
                        {
                            StreamName=stream,MessageType=message.EventName,
                            Payload=JsonSerializer.Deserialize<JsonElement>(message.PayloadJson),
                            Headers=new Dictionary<string,string>
                            {
                                ["event_id"]=message.EventId.ToString("D"),
                                ["source_service"]=message.SourceService,
                                ["correlation_id"]=message.CorrelationId ?? message.EventId.ToString("D")
                            }
                        },stoppingToken);
                        message.Status=OutboxMessageStatus.Processed;
                        message.ProcessedAtUtc=DateTime.UtcNow;
                        message.ErrorMessage=null;
                    }
                    catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){throw;}
                    catch(Exception ex)
                    {
                        message.RetryCount++;
                        message.Status=OutboxMessageStatus.Failed;
                        message.ErrorMessage=ex.GetType().Name;
                        logger.LogWarning("Notifications analytics publish failed for {EventId}, attempt {Count}",message.EventId,message.RetryCount);
                    }
                }
                await db.SaveChangesAsync(stoppingToken);
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){break;}
            catch(Exception ex){logger.LogWarning("Notifications analytics retry after {FailureType}",ex.GetType().Name);}
            await Task.Delay(TimeSpan.FromSeconds(5),stoppingToken);
        }
    }
}
