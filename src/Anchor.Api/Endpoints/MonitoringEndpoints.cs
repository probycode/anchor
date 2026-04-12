using Anchor.Api.Services;

namespace Anchor.Api.Endpoints;

public static class MonitoringEndpoints
{
    public static void MapMonitoringEndpoints(this WebApplication app)
    {
        app.MapGet("/api/monitoring/notifications", async (IServiceProvider sp) =>
        {
            var kuma = sp.GetService<UptimeKumaService>();
            if (kuma == null)
                return Results.Ok(new { enabled = false, notifications = Array.Empty<object>() });

            try
            {
                var notifications = await kuma.GetNotificationsAsync();
                return Results.Ok(new
                {
                    enabled = true,
                    notifications = notifications.Select(n => new
                    {
                        n.Id,
                        n.Name,
                        n.Type
                    })
                });
            }
            catch (Exception ex)
            {
                return Results.Ok(new { enabled = true, error = ex.Message, notifications = Array.Empty<object>() });
            }
        });
    }
}
