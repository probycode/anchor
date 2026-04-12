using System.Text.Json;
using System.Text.Json.Nodes;
using Anchor.Api.Configuration;
using Anchor.Api.Models;
using Microsoft.Extensions.Options;
using SocketIOClient;

namespace Anchor.Api.Services;

public class UptimeKumaService : IAsyncDisposable
{
    private readonly AnchorOptions _options;
    private readonly ILogger<UptimeKumaService> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private SocketIOClient.SocketIO? _socket;
    private bool _authenticated;
    private int? _anchorTagId;
    private List<KumaNotification> _cachedNotifications = new();

    public UptimeKumaService(IOptions<AnchorOptions> options, ILogger<UptimeKumaService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task ConnectAsync(CancellationToken ct = default)
    {
        if (_socket?.Connected == true && _authenticated) return;

        await _lock.WaitAsync(ct);
        try
        {
            if (_socket?.Connected == true && _authenticated) return;

            _socket?.Dispose();
            _socket = new SocketIOClient.SocketIO(new Uri(_options.UptimeKumaUrl!), new SocketIOOptions
            {
                Reconnection = true,
                ReconnectionAttempts = 100,
                ConnectionTimeout = TimeSpan.FromSeconds(10)
            });

            _socket.OnDisconnected += (_, _) =>
            {
                _authenticated = false;
                _logger.LogWarning("Disconnected from Uptime Kuma");
            };

            _socket.On("notificationList", response =>
            {
                try
                {
                    var raw = response.GetValue<JsonNode>(0);

                    JsonArray? data = raw switch
                    {
                        JsonArray arr => arr,
                        _ => null
                    };

                    var notifications = new List<KumaNotification>();
                    if (data != null)
                    {
                        foreach (var item in data)
                        {
                            if (item is not JsonObject obj) continue;

                            // type is nested inside the config JSON string
                            var type = "";
                            var configStr = obj["config"]?.GetValue<string>();
                            if (configStr != null)
                            {
                                try
                                {
                                    var config = JsonNode.Parse(configStr);
                                    type = config?["type"]?.GetValue<string>() ?? "";
                                }
                                catch { }
                            }

                            notifications.Add(new KumaNotification
                            {
                                Id = obj["id"]?.GetValue<int>() ?? 0,
                                Name = obj["name"]?.GetValue<string>() ?? "",
                                Type = type
                            });
                        }
                    }
                    _cachedNotifications = notifications;
                    _logger.LogInformation("Received {Count} notification channels from Uptime Kuma", notifications.Count);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse notificationList event");
                }
                return Task.CompletedTask;
            });

            await _socket.ConnectAsync(ct);
            await LoginAsync();
            await EnsureAnchorTagAsync();
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task LoginAsync()
    {
        var loginData = new
        {
            username = _options.UptimeKumaUsername,
            password = _options.UptimeKumaPassword,
            token = ""
        };

        var response = await EmitWithAckAsync("login", loginData);
        var ok = response?["ok"]?.GetValue<bool>() ?? false;

        if (!ok)
        {
            var msg = response?["msg"]?.GetValue<string>() ?? "Unknown error";
            throw new InvalidOperationException($"Uptime Kuma login failed: {msg}");
        }

        _authenticated = true;
        _logger.LogInformation("Authenticated with Uptime Kuma");
    }

    private async Task EnsureAnchorTagAsync()
    {
        try
        {
            var response = await EmitWithAckAsync("getTags");
            var tags = response?["tags"]?.AsArray();

            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    if (tag?["name"]?.GetValue<string>() == "anchor-managed")
                    {
                        _anchorTagId = tag["id"]?.GetValue<int>();
                        return;
                    }
                }
            }

            var createResponse = await EmitWithAckAsync("addTag", new
            {
                tag = new { name = "anchor-managed", color = "#2563eb" }
            });

            _anchorTagId = createResponse?["tag"]?["id"]?.GetValue<int>();
            if (_anchorTagId.HasValue)
                _logger.LogInformation("Created anchor-managed tag (ID: {Id})", _anchorTagId);
            else
                _logger.LogWarning("Could not create anchor-managed tag — tagging disabled");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set up anchor-managed tag — tagging disabled");
        }
    }

    public async Task<int> AddMonitorAsync(string name, MonitorLabels config, CancellationToken ct = default)
    {
        await ConnectAsync(ct);
        await _lock.WaitAsync(ct);
        try
        {
            var monitor = BuildMonitorPayload(name, config);
            var response = await EmitWithAckAsync("add", monitor);
            var ok = response?["ok"]?.GetValue<bool>() ?? false;
            var monitorId = response?["monitorID"]?.GetValue<int>() ?? 0;

            if (!ok || monitorId == 0)
            {
                var msg = response?["msg"]?.GetValue<string>() ?? "Unknown error";
                throw new InvalidOperationException($"Failed to create monitor '{name}': {msg}");
            }

            if (_anchorTagId.HasValue)
            {
                await EmitWithAckAsync("addMonitorTag", new
                {
                    tag_id = _anchorTagId.Value,
                    name = "anchor-managed",
                    value = "",
                    monitor_id = monitorId
                });
            }

            _logger.LogInformation("Created Uptime Kuma monitor '{Name}' (ID: {Id})", name, monitorId);
            return monitorId;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task EditMonitorAsync(int monitorId, string name, MonitorLabels config, CancellationToken ct = default)
    {
        await ConnectAsync(ct);
        await _lock.WaitAsync(ct);
        try
        {
            var monitor = BuildMonitorPayload(name, config);
            monitor["id"] = monitorId;
            var response = await EmitWithAckAsync("editMonitor", monitor);
            var ok = response?["ok"]?.GetValue<bool>() ?? false;

            if (!ok)
            {
                var msg = response?["msg"]?.GetValue<string>() ?? "Unknown error";
                throw new InvalidOperationException($"Failed to edit monitor '{name}': {msg}");
            }

            _logger.LogInformation("Updated Uptime Kuma monitor '{Name}' (ID: {Id})", name, monitorId);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task DeleteMonitorAsync(int monitorId, CancellationToken ct = default)
    {
        await ConnectAsync(ct);
        await _lock.WaitAsync(ct);
        try
        {
            var response = await EmitWithAckAsync("deleteMonitor", monitorId);
            var ok = response?["ok"]?.GetValue<bool>() ?? false;

            if (ok)
                _logger.LogInformation("Deleted Uptime Kuma monitor ID: {Id}", monitorId);
            else
                _logger.LogWarning("Failed to delete Uptime Kuma monitor ID: {Id}", monitorId);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Dictionary<int, JsonObject>> GetMonitorsAsync(CancellationToken ct = default)
    {
        await ConnectAsync(ct);
        await _lock.WaitAsync(ct);
        try
        {
            var tcs = new TaskCompletionSource<JsonNode?>();

            _socket!.On("monitorList", ctx =>
            {
                var data = ctx.GetValue<JsonNode>(0);
                tcs.TrySetResult(data);
                return Task.CompletedTask;
            });

            await _socket.EmitAsync("getMonitorList");

            var completed = await Task.WhenAny(tcs.Task, Task.Delay(10000, ct));

            // Replace the handler with a no-op to "unsubscribe"
            _socket.On("monitorList", _ => Task.CompletedTask);

            if (completed != tcs.Task)
                throw new TimeoutException("Timed out waiting for monitor list from Uptime Kuma");

            var monitors = new Dictionary<int, JsonObject>();
            var result = await tcs.Task;

            if (result is JsonObject obj)
            {
                foreach (var (key, value) in obj)
                {
                    if (int.TryParse(key, out var id) && value is JsonObject monitor)
                        monitors[id] = monitor;
                }
            }

            return monitors;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<List<KumaNotification>> GetNotificationsAsync(CancellationToken ct = default)
    {
        await ConnectAsync(ct);
        return _cachedNotifications;
    }

    public async Task<(int id, JsonObject monitor)?> FindMonitorByNameAsync(string name, CancellationToken ct = default)
    {
        var monitors = await GetMonitorsAsync(ct);
        foreach (var (id, monitor) in monitors)
        {
            var monitorName = monitor["name"]?.GetValue<string>();
            if (monitorName == name)
                return (id, monitor);
        }
        return null;
    }

    private async Task<JsonObject?> EmitWithAckAsync(string eventName, object? data = null)
    {
        var tcs = new TaskCompletionSource<JsonObject?>();

        Task AckHandler(SocketIOClient.Common.Messages.IDataMessage response)
        {
            try
            {
                var json = response.GetValue<JsonNode>(0);
                tcs.TrySetResult(json as JsonObject);
            }
            catch
            {
                tcs.TrySetResult(null);
            }
            return Task.CompletedTask;
        }

        if (data != null)
            await _socket!.EmitAsync(eventName, new object[] { data }, AckHandler);
        else
            await _socket!.EmitAsync(eventName, AckHandler);

        var completed = await Task.WhenAny(tcs.Task, Task.Delay(10000));
        if (completed != tcs.Task)
            throw new TimeoutException($"Timed out waiting for Uptime Kuma response to '{eventName}'");

        return await tcs.Task;
    }

    private static JsonNode BuildMonitorPayload(string name, MonitorLabels config)
    {
        var payload = new
        {
            type = config.Type,
            name,
            url = config.Url,
            interval = config.Interval,
            maxretries = config.Retries,
            notificationIDList = config.NotificationIds.ToDictionary(id => id.ToString(), _ => true),
            accepted_statuscodes = new[] { "200-299" }
        };

        // Serialize → parse to ensure SocketIOClient sends the exact JSON structure
        return JsonNode.Parse(JsonSerializer.Serialize(payload))!;
    }

    public async ValueTask DisposeAsync()
    {
        if (_socket != null)
        {
            await _socket.DisconnectAsync();
            _socket.Dispose();
        }
        _lock.Dispose();
    }
}

public class KumaNotification
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
}
