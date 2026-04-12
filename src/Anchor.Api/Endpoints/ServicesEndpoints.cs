using Anchor.Api.Services;

namespace Anchor.Api.Endpoints;

public static class ServicesEndpoints
{
    public static void MapServicesEndpoints(this WebApplication app)
    {
        app.MapGet("/api/services", (StateManager state, string? host) =>
        {
            var services = string.IsNullOrEmpty(host)
                ? state.GetAll()
                : state.GetByHost(host);

            return Results.Ok(services);
        });

        app.MapGet("/api/services/{id}", (string id, StateManager state) =>
        {
            // id could be "host:containerId" or just containerId
            var service = state.GetAll().FirstOrDefault(s =>
                s.ContainerId == id ||
                StateManager.MakeKey(s.Host, s.ContainerId) == id);

            return service != null ? Results.Ok(service) : Results.NotFound();
        });
    }
}
