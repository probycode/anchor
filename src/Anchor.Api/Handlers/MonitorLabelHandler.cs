using System.Collections.Concurrent;
using Anchor.Api.Models;
using Anchor.Api.Services;

namespace Anchor.Api.Handlers;

public class MonitorLabelHandler : ILabelHandler
{
    private readonly UptimeKumaService _kuma;
    private readonly StateManager _state;
    private readonly ILogger<MonitorLabelHandler> _logger;
    private readonly ConcurrentDictionary<string, int> _monitorIds = new();

    public string Prefix => "anchor";

    public MonitorLabelHandler(
        UptimeKumaService kuma,
        StateManager state,
        ILogger<MonitorLabelHandler> logger)
    {
        _kuma = kuma;
        _state = state;
        _logger = logger;
    }

    public async Task OnContainerStarted(string hostName, string containerId, IDictionary<string, string> labels)
    {
        var monitorLabels = MonitorLabels.TryParse(labels);
        if (monitorLabels == null) return;

        // Resolve notification references (names or IDs) to Kuma notification IDs
        await ResolveNotificationIds(monitorLabels);

        // Use anchor.name if available, otherwise fall back to container ID
        labels.TryGetValue("anchor.name", out var anchorName);
        var serviceName = anchorName ?? containerId;
        var monitorName = $"anchor:{serviceName}";
        var key = StateManager.MakeKey(hostName, containerId);

        try
        {
            // Check if monitor already exists — update if config changed, skip if identical
            var existing = await _kuma.FindMonitorByNameAsync(monitorName);
            if (existing.HasValue)
            {
                _monitorIds[key] = existing.Value.id;
                var mon = existing.Value.monitor;

                // Compare current config against what's in Kuma
                var currentUrl = mon["url"]?.GetValue<string>() ?? "";
                var currentType = mon["type"]?.GetValue<string>() ?? "";
                var currentInterval = mon["interval"]?.GetValue<int>() ?? 0;
                var currentRetries = mon["maxretries"]?.GetValue<int>() ?? 0;

                var needsUpdate = currentUrl != monitorLabels.Url
                    || currentType != monitorLabels.Type
                    || currentInterval != monitorLabels.Interval
                    || currentRetries != monitorLabels.Retries;

                if (needsUpdate)
                {
                    await _kuma.EditMonitorAsync(existing.Value.id, monitorName, monitorLabels);
                    _state.AddEvent(new AnchorEvent
                    {
                        Type = "monitor_updated",
                        Host = hostName,
                        Service = serviceName,
                        Domain = monitorLabels.Url,
                        Message = $"Updated Uptime Kuma monitor → {monitorLabels.Url}"
                    });
                }
                else
                {
                    _state.AddEvent(new AnchorEvent
                    {
                        Type = "monitor_exists",
                        Host = hostName,
                        Service = serviceName,
                        Domain = monitorLabels.Url,
                        Message = $"Monitor up to date (ID: {existing.Value.id})"
                    });
                }
                return;
            }

            var monitorId = await _kuma.AddMonitorAsync(monitorName, monitorLabels);
            _monitorIds[key] = monitorId;

            _state.AddEvent(new AnchorEvent
            {
                Type = "monitor_created",
                Host = hostName,
                Service = serviceName,
                Domain = monitorLabels.Url,
                Message = $"Created Uptime Kuma monitor → {monitorLabels.Url}"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sync Uptime Kuma monitor for {Service} on {Host}",
                serviceName, hostName);

            _state.AddEvent(new AnchorEvent
            {
                Type = "monitor_error",
                Host = hostName,
                Service = serviceName,
                Domain = monitorLabels.Url,
                Message = $"Monitor sync failed: {ex.Message}",
                Success = false
            });
        }
    }

    public async Task OnContainerStopped(string hostName, string containerId)
    {
        var key = StateManager.MakeKey(hostName, containerId);

        if (!_monitorIds.TryRemove(key, out var monitorId))
            return;

        var service = _state.Get(hostName, containerId);
        var serviceName = service?.AnchorName ?? containerId;

        try
        {
            await _kuma.DeleteMonitorAsync(monitorId);

            _state.AddEvent(new AnchorEvent
            {
                Type = "monitor_deleted",
                Host = hostName,
                Service = serviceName,
                Message = $"Deleted Uptime Kuma monitor (ID: {monitorId})"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete Uptime Kuma monitor {Id} for {Service}",
                monitorId, serviceName);

            _state.AddEvent(new AnchorEvent
            {
                Type = "monitor_error",
                Host = hostName,
                Service = serviceName,
                Message = $"Monitor deletion failed: {ex.Message}",
                Success = false
            });
        }
    }

    private async Task ResolveNotificationIds(MonitorLabels labels)
    {
        if (labels.RawNotificationRefs.Count == 0) return;

        var kumaNotifications = await _kuma.GetNotificationsAsync();
        foreach (var reference in labels.RawNotificationRefs)
        {
            // Try numeric ID first
            if (int.TryParse(reference, out var id))
            {
                labels.NotificationIds.Add(id);
                continue;
            }

            // Otherwise resolve by name (case-insensitive)
            var match = kumaNotifications.FirstOrDefault(n =>
                string.Equals(n.Name, reference, StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                labels.NotificationIds.Add(match.Id);
                _logger.LogDebug("Resolved notification '{Name}' → ID {Id}", reference, match.Id);
            }
            else
            {
                _logger.LogWarning("Notification '{Name}' not found in Uptime Kuma, skipping", reference);
            }
        }
    }

    public async Task Reconcile(string hostName, IEnumerable<ManagedService> currentState)
    {
        try
        {
            var monitors = await _kuma.GetMonitorsAsync();
            var activeNames = currentState
                .Where(s => s.Labels.Keys.Any(k => k.StartsWith("anchor.monitor.")))
                .Select(s => $"anchor:{s.AnchorName}")
                .ToHashSet();

            // Find orphaned anchor monitors (name starts with "anchor:" but no running container)
            foreach (var (id, monitor) in monitors)
            {
                var name = monitor["name"]?.GetValue<string>();
                if (name == null || !name.StartsWith("anchor:")) continue;

                if (!activeNames.Contains(name))
                {
                    _logger.LogInformation("Removing orphaned monitor '{Name}' (ID: {Id})", name, id);
                    await _kuma.DeleteMonitorAsync(id);

                    _state.AddEvent(new AnchorEvent
                    {
                        Type = "monitor_deleted",
                        Host = hostName,
                        Service = name.Replace("anchor:", ""),
                        Message = "Removed orphaned Uptime Kuma monitor"
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Uptime Kuma reconciliation failed for host {Host}", hostName);
        }
    }
}
