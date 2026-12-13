using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Dhole.Notifications.IntegrationTests;

[TestClass]
public sealed class MessageEndpointScopeTests
{
    [TestMethod]
    public async Task AdministrativeMessageRoutesHaveDistinctPolicies()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization();
        // Register service types so minimal API infers them as DI rather than request bodies.
        builder.Services.AddScoped<Dhole.Notifications.Application.Abstractions.INotificationApplicationService>(_ => null!);
        builder.Services.AddScoped<Dhole.Notifications.Application.Abstractions.IAccessCredentialsEmailSender>(_ => null!);
        await using var app = builder.Build();
        var api = Assembly.Load("Dhole.Notifications.Api");
        var type = api.GetType("Dhole.Notifications.Api.Endpoints.NotificationMessageEndpoints", true)!;
        type.GetMethod("MapNotificationMessageEndpoints", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [app]);
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>().ToArray();
        var expected = new (string Method, string Path, string Scope)[] {
            ("POST", "/api/notifications/messages/", "dhole.notifications.messages.create"),
            ("GET", "/api/notifications/messages/", "dhole.notifications.messages.view"),
            ("GET", "/api/notifications/messages/{id:guid}", "dhole.notifications.messages.view-detail"),
            ("POST", "/api/notifications/messages/{id:guid}/cancel", "dhole.notifications.messages.cancel"),
            ("GET", "/api/notifications/messages/history/entity", "dhole.notifications.history.entity.view"),
            ("GET", "/api/notifications/messages/history/recipient", "dhole.notifications.history.recipient.view"),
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
