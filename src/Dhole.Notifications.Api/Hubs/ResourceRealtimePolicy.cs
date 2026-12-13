using System.Text.Json;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Dhole.Notifications.Api.Hubs;

public readonly record struct RealtimeResource(string Kind, Guid Id)
{
    public string Key => $"{Kind}:{Id:N}";
    public string Group => $"dhole:rt:{Key}";
}

public static class ResourceRealtimePolicy
{
    // A catalog-list signal is a fixed metadata-free resource, never a caller-picked group.
    public static readonly Guid MonitoringStatusId = Guid.Parse("00000000-0000-4000-8000-000000000067");
    public static readonly Guid CatalogListId = Guid.Parse("00000000-0000-4000-8000-000000000042");
    public static readonly Guid PricingCostListId = Guid.Parse("00000000-0000-4000-8000-000000000043");
    public static readonly Guid PricingRateListId = Guid.Parse("00000000-0000-4000-8000-000000000044");
    public static readonly Guid CrmAccountListId = Guid.Parse("00000000-0000-4000-8000-000000000045");
    public static readonly Guid CrmLeadListId = Guid.Parse("00000000-0000-4000-8000-000000000046");
    public static readonly Guid SignatureListId = Guid.Parse("00000000-0000-4000-8000-000000000066");
    public static readonly Guid CourierSequenceId = Guid.Parse("00000000-0000-4000-8000-000000000065");
    private static readonly IReadOnlyDictionary<string, Guid> ModuleIds =
        new Dictionary<string, Guid>(StringComparer.Ordinal)
        {
            ["crm"] = Guid.Parse("00000000-0000-4000-8000-000000000051"),
            ["pricing"] = Guid.Parse("00000000-0000-4000-8000-000000000052"),
            ["auth"] = Guid.Parse("00000000-0000-4000-8000-000000000053"),
            ["config"] = Guid.Parse("00000000-0000-4000-8000-000000000054"),
            ["srm"] = Guid.Parse("00000000-0000-4000-8000-000000000055"),
            ["audit"] = Guid.Parse("00000000-0000-4000-8000-000000000056"),
            ["storage"] = Guid.Parse("00000000-0000-4000-8000-000000000057"),
            ["extraction"] = Guid.Parse("00000000-0000-4000-8000-000000000058"),
            ["reports"] = Guid.Parse("00000000-0000-4000-8000-000000000059"),
            ["dynamics"] = Guid.Parse("00000000-0000-4000-8000-000000000060"),
            ["ai"] = Guid.Parse("00000000-0000-4000-8000-000000000061"),
            ["agent"] = Guid.Parse("00000000-0000-4000-8000-000000000062"),
            ["content"] = Guid.Parse("00000000-0000-4000-8000-000000000063"),
            ["courier"] = Guid.Parse("00000000-0000-4000-8000-000000000064")
        };

    // Safe module-level notifications have fixed IDs; delivery is still
    // reauthorized against the original owner resource, not this topic.
    public static bool IsModuleResource(RealtimeResource resource) =>
        resource.Kind.StartsWith("module.", StringComparison.Ordinal) &&
        ModuleIds.TryGetValue(resource.Kind["module.".Length..], out var expected) &&
        resource.Id == expected;

    // Other existing module contracts are unchanged in this candidate. Courier now
    // requires its independent subscription grant as well as permission to read its list.
    // Per-record owner REST authorization is still required before event delivery.
    public static bool CanJoinModule(RealtimeResource resource, ClaimsPrincipal? user)
    {
        if (!IsModuleResource(resource) || user?.Identity?.IsAuthenticated != true)
            return false;
        if (resource.Kind is not ("module.courier" or "module.content"))
            return true;
        var scopes = user.Claims.Where(c => c.Type is "scope" or "scp" or "scopes")
            .SelectMany(c => c.Value.Split(new[] { ' ', ',', ';' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.Ordinal);
        return resource.Kind == "module.content"
            ? scopes.Contains("dhole.content.signatures.view") && scopes.Contains("dhole.content.signatures.subscribe")
            : scopes.Contains("galago.courier.lockers.view") && scopes.Contains("galago.courier.lockers.subscribe");
    }

    public static bool TryModuleFor(RealtimeResource original, out RealtimeResource module)
    {
        module = default;
        if (IsModuleResource(original)) return false;
        var prefix = original.Kind.Split('.')[0];
        if (!ModuleIds.TryGetValue(prefix, out var moduleId)) return false;
        module = new RealtimeResource("module." + prefix, moduleId);
        return true;
    }

    // Only an owner-controlled REST endpoint can authorize a subscription.
    // Never allow arbitrary caller-supplied groups or paths.
    private static readonly IReadOnlyDictionary<string, string> Paths =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["monitoring.status"] = "/api/monitoring/realtime-access",
            ["crm.account"] = "/api/crm/accounts/{id}",
            ["pricing.rate"] = "/api/pricing/rates/{id}",
            ["pricing.cost-list"] = "/api/pricing/costs/realtime-access",
            ["pricing.rate-list"] = "/api/pricing/rates/realtime-access",
            ["crm.accountlist"] = "/api/crm/accounts/realtime-access",
            ["crm.leadlist"] = "/api/crm/leads/realtime-access",
            ["crm.lead"] = "/api/crm/leads/{id}",
            ["auth.user"] = "/api/auth/users/{id}/realtime-access",
            ["config.catalog-group"] = "/api/config/catalog-groups/{id}",
            ["config.catalog-item"] = "/api/config/catalog-items/{id}",
            ["config.catalog-list"] = "/api/config/catalog-items/realtime-access",
            ["srm.supplier"] = "/api/config/srm/suppliers/{id}/realtime-access",
            ["audit.event"] = "/api/auditlogs/events/{id}",
            ["storage.file"] = "/api/v1/storage/files/{id}",
            ["extraction.execution"] = "/api/data-extraction/realtime-access/execution/{id}",
            ["extraction.emailjob"] = "/api/data-extraction/realtime-access/emailjob/{id}",
            ["extraction.airequest"] = "/api/data-extraction/realtime-access/airequest/{id}",
            ["reports.template"] = "/api/reports/templates/{id}",
            ["dynamics.job"] = "/api/admin/v1/operations/realtime/jobs/{id}",
            ["ai.execution"] = "/api/ai/executions/{id}",
            ["ai.emailjob"] = "/api/ai/realtime-access/emailjob/{id}",
            ["agent.execution"] = "/api/agents/executions/{id}",
            ["agent.definition"] = "/api/agents/definitions/{id}",
            ["agent.schedule"] = "/api/agents/schedules/{id}",
            ["content.item"] = "/api/content/items/{id}",
            ["content.menu"] = "/api/content/realtime-access/menu/{id}",
            ["content.setting"] = "/api/content/realtime-access/setting/{id}",
            ["content.signature-list"] = "/api/content/email-signatures/realtime-access",
            ["courier.miami-locker"] = "/api/courier/miami-lockers/{id}/realtime-access",
            ["courier.sequence"] = "/api/courier/miami-lockers/sequence"
        };

    public static bool TryCreate(string? kind, string? id, out RealtimeResource resource)
    {
        resource = default;
        if (kind is null || !Guid.TryParse(id, out var guid) || guid == Guid.Empty)
            return false;
        if (kind.StartsWith("module.", StringComparison.Ordinal))
        {
            resource = new RealtimeResource(kind, guid);
            return IsModuleResource(resource);
        }
        if (!Paths.ContainsKey(kind) ||
            (kind == "monitoring.status" && guid != MonitoringStatusId) ||
            (kind == "config.catalog-list" && guid != CatalogListId) ||
            (kind == "pricing.cost-list" && guid != PricingCostListId) ||
            (kind == "pricing.rate-list" && guid != PricingRateListId) ||
            (kind == "crm.accountlist" && guid != CrmAccountListId) ||
            (kind == "crm.leadlist" && guid != CrmLeadListId) ||
            (kind == "content.signature-list" && guid != SignatureListId) ||
            (kind == "courier.sequence" && guid != CourierSequenceId))
            return false;
        resource = new RealtimeResource(kind, guid);
        return true;
    }

    public static bool TryFromAudience(string? audience, out RealtimeResource resource)
    {
        resource = default;
        if (string.IsNullOrWhiteSpace(audience) || audience.Length > 160) return false;
        var parts = audience.Split(':');
        return parts.Length == 3 &&
            TryCreate(parts[0] + "." + parts[1], parts[2], out resource);
    }

    public static string? PathFor(RealtimeResource resource) =>
        Paths.TryGetValue(resource.Kind, out var path)
            ? path.Replace("{id}", resource.Id.ToString("D"), StringComparison.Ordinal)
            : null;
}

public sealed class NotificationsRealtimeRuntime(IConfiguration configuration)
{
    public bool Enabled =>
        configuration.GetValue<bool>("Features:UniversalRealtimeEnabled") &&
        configuration.GetValue<bool>("Realtime:NotificationsHostEnabled") &&
        string.Equals(configuration["Realtime:ReleaseId"], "rt-20261107-01", StringComparison.Ordinal) &&
        (string.Equals(configuration["Realtime:DeploymentTarget"], "staging", StringComparison.OrdinalIgnoreCase) ||
         (string.Equals(configuration["Realtime:DeploymentTarget"], "production", StringComparison.OrdinalIgnoreCase) &&
          configuration.GetValue<bool>("Realtime:ProductionApproved")));

    public int MaxSubscriptions =>
        Math.Clamp(configuration.GetValue<int?>("Realtime:MaxSubscriptionsPerConnection") ?? 25, 1, 100);
}

public sealed class RealtimeConnectionRegistry
{
    private sealed class Connection(ClaimsPrincipal user, string bearer)
    {
        public ClaimsPrincipal User { get; } = user;
        public string Bearer { get; } = bearer;
        public HashSet<RealtimeResource> Resources { get; } = [];
    }
    private readonly ConcurrentDictionary<string, Connection> _connections = new();

    public void Connect(string id, ClaimsPrincipal user, string bearer) =>
        _connections[id] = new Connection(user, bearer);

    public bool TryGet(string id, out ClaimsPrincipal? user, out string? bearer)
    {
        user = null; bearer = null;
        if (!_connections.TryGetValue(id, out var state)) return false;
        user = state.User; bearer = state.Bearer;
        return true;
    }

    public bool Subscribe(string id, RealtimeResource resource, int limit)
    {
        if (!_connections.TryGetValue(id, out var state)) return false;
        lock (state.Resources)
        {
            if (state.Resources.Contains(resource)) return true;
            if (state.Resources.Count >= limit) return false;
            return state.Resources.Add(resource);
        }
    }

    public void Unsubscribe(string id, RealtimeResource resource)
    {
        if (!_connections.TryGetValue(id, out var state)) return;
        lock (state.Resources) state.Resources.Remove(resource);
    }

    public void Disconnect(string id) => _connections.TryRemove(id, out _);

    public IReadOnlyList<(string ConnectionId, ClaimsPrincipal User, string Bearer)> Subscribers(RealtimeResource resource)
    {
        var result = new List<(string, ClaimsPrincipal, string)>();
        foreach (var (id, state) in _connections)
        {
            lock (state.Resources)
            {
                if (state.Resources.Contains(resource))
                    result.Add((id, state.User, state.Bearer));
            }
        }
        return result;
    }
}

public sealed class OwnerRestRealtimeAuthorizer(
    IHttpClientFactory clients, IConfiguration configuration)
{
    // A monitor event carries only an invalidation. Fetch the sanitized, bounded
    // snapshot from its owner using this connection's bearer and send it via WSS.
    // An unavailable observer is different from a revoked permission.
    public async Task<(bool Authorized, JsonElement? Snapshot)> ReadMonitoringSnapshotAsync(
        RealtimeResource resource, ClaimsPrincipal? user, string? bearer, CancellationToken ct)
    {
        if (resource.Kind != "monitoring.status" || resource.Id != ResourceRealtimePolicy.MonitoringStatusId ||
            user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(bearer) ||
            Target("/api/monitoring/status") is not { } target)
            return (false, null);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            using var request = new HttpRequestMessage(HttpMethod.Get, target);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
            request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
            using var response = await clients.CreateClient("resource-realtime-acl")
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                return (await CanReadAsync(resource, user, bearer, ct), null);
            if (response.StatusCode != HttpStatusCode.OK) return (false, null);
            const int maxBytes = 256 * 1024;
            if (response.Content.Headers.ContentLength > maxBytes) return (true, null);
            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var buffer = new MemoryStream();
            var bytes = new byte[8192];
            int count;
            while ((count = await stream.ReadAsync(bytes.AsMemory(), timeout.Token)) != 0)
            {
                if (buffer.Length + count > maxBytes) return (true, null);
                buffer.Write(bytes, 0, count);
            }
            using var document = JsonDocument.Parse(buffer.ToArray());
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("schemaVersion", out var schema) || !schema.TryGetInt32(out var version) || version != 1 ||
                !root.TryGetProperty("checks", out var checks) || checks.ValueKind != JsonValueKind.Object)
                return (true, null);
            return (true, root.Clone());
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or JsonException or InvalidOperationException)
        {
            return (false, null);
        }
    }

    private Uri? Target(string? path)
    {
        var host = configuration["Realtime:GatewayBaseUrl"];
        if (path is null || !Uri.TryCreate(host, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment))
            return null;
        return new Uri(baseUri.GetLeftPart(UriPartial.Authority) + path);
    }

    public async Task<bool> CanReadAsync(RealtimeResource resource,
        ClaimsPrincipal? user, string? bearer, CancellationToken cancellationToken)
    {
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(bearer))
            return false;
        // Base URL is operator configuration; the only interpolated value is a GUID.
        if (Target(ResourceRealtimePolicy.PathFor(resource)) is not { } target) return false;
        using var request = new HttpRequestMessage(HttpMethod.Get, target);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            using var response = await clients.CreateClient("resource-realtime-acl")
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            return response.StatusCode == HttpStatusCode.OK;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return false; // 401/403/404, timeouts and unavailable owner all fail closed.
        }
    }
}
