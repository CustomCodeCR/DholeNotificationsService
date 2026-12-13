using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Dhole.Notifications.Persistence.DbContexts;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class InboxEndpointScopeTests
{
    [TestMethod]
    public async Task InboxRoutesHaveIndependentPolicies()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization();
        builder.Services.AddScoped<ServiceDbContext>(_ => null!);
        await using var app = builder.Build();
        var type = Assembly.Load("Dhole.Notifications.Api").GetType("Dhole.Notifications.Api.Endpoints.NotificationInboxEndpoints", true)!;
        type.GetMethod("MapNotificationInboxEndpoints", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [app]);
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>().ToArray();
        var expected = new (string Method, string Path, string Scope)[] {
            ("GET", "/api/notifications/inbox/", "dhole.notifications.inbox.view"),
            ("GET", "/api/notifications/inbox/unread-count", "dhole.notifications.inbox.unread-count.view"),
            ("POST", "/api/notifications/inbox/{recipientId:guid}/read", "dhole.notifications.inbox.mark-read"),
            ("POST", "/api/notifications/inbox/read-all", "dhole.notifications.inbox.mark-all-read"),
        };
        foreach (var row in expected)
        {
            var endpoint = routes.Single(e => e.RoutePattern.RawText?.TrimEnd('/') == row.Path.TrimEnd('/') &&
                e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(row.Method));
            var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(x => x.Policy).Where(x => x is not null).ToArray();
            CollectionAssert.AreEqual(new[] { "Scope:" + row.Scope }, policies);
        }
    }
}
