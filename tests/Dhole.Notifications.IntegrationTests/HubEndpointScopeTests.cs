using System.Reflection;
using Dhole.Notifications.Api.Authorization;
using Dhole.Notifications.Api.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class HubEndpointScopeTests
{
    [TestMethod]
    public async Task NegotiationAndTransportHaveDifferentPolicies()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddSignalR();
        builder.Services.AddAuthorization();
        await using var app = builder.Build();
        app.MapScopedNotificationsHub();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>().ToArray();
        foreach (var (path, scope) in new[] {
            ("/api/notifications/hub/negotiate", "dhole.notifications.hub.negotiate"),
            ("/api/notifications/hub", "dhole.notifications.hub.connect")
        })
        {
            var endpoint = routes.Single(e => e.RoutePattern.RawText == path);
            CollectionAssert.AreEquivalent(new[] { "Scope:" + scope },
                endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(x => x.Policy).Where(x => x is not null).ToArray());
        }
    }

    [TestMethod]
    public void SubscriptionAndUnsubscriptionHaveDifferentPolicies()
    {
        foreach (var (method, scope) in new[] {
            ("SubscribeResource", "dhole.notifications.hub.subscribe-resource"),
            ("UnsubscribeResource", "dhole.notifications.hub.unsubscribe-resource")
        })
        {
            var info = typeof(NotificationsHub).GetMethod(method)!;
            CollectionAssert.AreEqual(new[] { "Scope:" + scope },
                info.GetCustomAttributes<AuthorizeAttribute>().Select(x => x.Policy).ToArray());
        }
    }
}
