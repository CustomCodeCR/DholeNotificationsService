using Dhole.Notifications.Api.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;

namespace Dhole.Notifications.Api.Authorization;

public static class NotificationsHubEndpoints
{
    public static void MapScopedNotificationsHub(this IEndpointRouteBuilder app)
    {
        // SignalR generates two endpoints. Apply a different policy to each;
        // do not attach the connect policy to negotiation or vice versa.
        app.MapHub<NotificationsHub>("/api/notifications/hub", options =>
            options.CloseOnAuthenticationExpiration = true)
            .Add(endpoint =>
            {
                if (endpoint is not RouteEndpointBuilder route)
                    throw new InvalidOperationException("Unexpected SignalR endpoint.");
                var path = route.RoutePattern.RawText?.TrimEnd('/');
                var scope = path switch
                {
                    "/api/notifications/hub/negotiate" => NotificationsScopeNames.HubNegotiate,
                    "/api/notifications/hub" => NotificationsScopeNames.HubConnect,
                    _ => throw new InvalidOperationException("Unexpected Notifications Hub route.")
                };
                endpoint.Metadata.Add(new AuthorizeAttribute("Scope:" + scope));
            });
    }
}
