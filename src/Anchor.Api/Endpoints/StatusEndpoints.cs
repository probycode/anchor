using Anchor.Api.Configuration;
using Anchor.Api.Services;
using Microsoft.Extensions.Options;

namespace Anchor.Api.Endpoints;

public static class StatusEndpoints
{
    public static void MapStatusEndpoints(this WebApplication app)
    {
        app.MapGet("/api/status", (StateManager state, IOptions<AnchorOptions> options) =>
        {
            var opts = options.Value;
            var services = state.GetAll().ToList();
            var hosts = state.GetHosts().ToList();

            return Results.Ok(new
            {
                baseDomain = opts.BaseDomain,
                hosts = hosts.Select(h => new
                {
                    name = h.Name,
                    connected = h.Connected,
                    containers = h.ContainerCount
                }),
                totalServices = services.Count,
                externalServices = services.Count(s => s.Access == "external"),
                internalServices = services.Count(s => s.Access == "internal"),
                dnsSynced = services.Count(s => s.State == Models.ServiceState.Synced),
                dnsErrors = services.Count(s => s.State == Models.ServiceState.Error),
                tunnelRoutes = services.Count(s => s.TunnelRouted),
                tunnelName = opts.CfTunnelName
            });
        });
    }
}
