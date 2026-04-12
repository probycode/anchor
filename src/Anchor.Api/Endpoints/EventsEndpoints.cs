using Anchor.Api.Services;

namespace Anchor.Api.Endpoints;

public static class EventsEndpoints
{
    public static void MapEventsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/events", (StateManager state, string? host, string? type, string? service, int? limit) =>
        {
            var events = state.GetEvents(host, type, service, limit);
            return Results.Ok(events);
        });
    }
}
