using System.Text.Json;
using System.Text.Json.Serialization;
using Anchor.Api.Configuration;
using Anchor.Api.Endpoints;
using Anchor.Api.Handlers;
using Anchor.Api.Services;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.Grafana.Loki;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, _, config) =>
{
    var level = (Environment.GetEnvironmentVariable("ANCHOR_LOG_LEVEL") ?? "info").ToLowerInvariant() switch
    {
        "debug"         => LogEventLevel.Debug,
        "warn" or "warning" => LogEventLevel.Warning,
        "error"         => LogEventLevel.Error,
        _               => LogEventLevel.Information
    };

    config
        .MinimumLevel.Is(level)
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("System", LogEventLevel.Warning)
        .WriteTo.Console();

    var lokiUrl = Environment.GetEnvironmentVariable("LOKI_URL");
    if (!string.IsNullOrEmpty(lokiUrl))
        config.WriteTo.GrafanaLoki(lokiUrl, labels: [new LokiLabel { Key = "app", Value = "anchor" }]);
});

// JSON serialization defaults
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

// Configuration from environment variables
builder.Services.Configure<AnchorOptions>(opts =>
{
    opts.BaseDomain = Environment.GetEnvironmentVariable("ANCHOR_BASE_DOMAIN")
        ?? throw new InvalidOperationException("ANCHOR_BASE_DOMAIN is required");
    opts.LocalIp = Environment.GetEnvironmentVariable("ANCHOR_LOCAL_IP")
        ?? throw new InvalidOperationException("ANCHOR_LOCAL_IP is required");
    opts.CfApiToken = Environment.GetEnvironmentVariable("CF_API_TOKEN")
        ?? throw new InvalidOperationException("CF_API_TOKEN is required");
    opts.CfAccountId = Environment.GetEnvironmentVariable("CF_ACCOUNT_ID")
        ?? throw new InvalidOperationException("CF_ACCOUNT_ID is required");
    opts.CfTunnelId = Environment.GetEnvironmentVariable("CF_TUNNEL_ID")
        ?? throw new InvalidOperationException("CF_TUNNEL_ID is required");
    opts.CfTunnelName = Environment.GetEnvironmentVariable("CF_TUNNEL_NAME") ?? string.Empty;
    opts.LogLevel = Environment.GetEnvironmentVariable("ANCHOR_LOG_LEVEL") ?? "info";
    opts.SyncIntervalSeconds = int.TryParse(
        Environment.GetEnvironmentVariable("ANCHOR_SYNC_INTERVAL"), out var s) ? s : 60;
    opts.UiPort = int.TryParse(
        Environment.GetEnvironmentVariable("ANCHOR_UI_PORT"), out var p) ? p : 3000;
    opts.TunnelService = Environment.GetEnvironmentVariable("ANCHOR_TUNNEL_SERVICE") ?? "http://traefik:80";
    opts.OrphanGracePeriodSeconds = int.TryParse(
        Environment.GetEnvironmentVariable("ANCHOR_ORPHAN_GRACE_PERIOD"), out var g) ? g : 300;

    // Uptime Kuma (optional)
    opts.UptimeKumaUrl = Environment.GetEnvironmentVariable("ANCHOR_UPTIME_KUMA_URL");
    opts.UptimeKumaUsername = Environment.GetEnvironmentVariable("ANCHOR_UPTIME_KUMA_USERNAME");
    opts.UptimeKumaPassword = Environment.GetEnvironmentVariable("ANCHOR_UPTIME_KUMA_PASSWORD");

    var staticJson = Environment.GetEnvironmentVariable("ANCHOR_STATIC_SERVICES");
    if (!string.IsNullOrEmpty(staticJson))
    {
        opts.StaticServices = JsonSerializer.Deserialize<List<StaticServiceConfig>>(staticJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? new List<StaticServiceConfig>();
    }

    var hostsJson = Environment.GetEnvironmentVariable("ANCHOR_HOSTS");
    if (!string.IsNullOrEmpty(hostsJson))
    {
        opts.Hosts = JsonSerializer.Deserialize<List<DockerHostConfig>>(hostsJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Failed to parse ANCHOR_HOSTS JSON");
    }
    else
    {
        opts.Hosts = [new DockerHostConfig { Name = "default", Socket = "unix:///var/run/docker.sock" }];
    }
});

// Core services
builder.Services.AddSingleton<StateManager>();
builder.Services.AddSingleton<CloudflareDnsService>();
builder.Services.AddSingleton<CloudflareTunnelService>();
builder.Services.AddSingleton<ILabelHandler, DnsLabelHandler>();

// Uptime Kuma integration (optional)
var uptimeKumaUrl = Environment.GetEnvironmentVariable("ANCHOR_UPTIME_KUMA_URL");
if (!string.IsNullOrEmpty(uptimeKumaUrl))
{
    builder.Services.AddSingleton<UptimeKumaService>();
    builder.Services.AddSingleton<ILabelHandler, MonitorLabelHandler>();
}

// DockerWatcherService needs to be resolvable as both BackgroundService and concrete type
builder.Services.AddSingleton<DockerWatcherService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DockerWatcherService>());
builder.Services.AddSingleton<ReconciliationService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ReconciliationService>());
builder.Services.AddHostedService<StaticServiceManager>();

// Cloudflare HTTP client
builder.Services.AddHttpClient("cloudflare", (sp, client) =>
{
    client.BaseAddress = new Uri("https://api.cloudflare.com/client/v4/");
    var token = Environment.GetEnvironmentVariable("CF_API_TOKEN");
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");
});

var app = builder.Build();

// Serve React SPA from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// API endpoints
app.MapStatusEndpoints();
app.MapServicesEndpoints();
app.MapEventsEndpoints();
app.MapMonitoringEndpoints();

app.MapPost("/api/reconcile", async (ReconciliationService reconciler, CancellationToken ct) =>
{
    await reconciler.ReconcileAll(ct);
    return Results.Ok(new { message = "Reconciliation completed" });
});

// SPA fallback — any non-API route serves index.html
app.MapFallbackToFile("index.html");

app.Run();

}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
