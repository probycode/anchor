using Anchor.Api.Configuration;
using Anchor.Api.Handlers;
using Anchor.Api.Models;
using Docker.DotNet;
using Docker.DotNet.Models;
using Microsoft.Extensions.Options;

namespace Anchor.Api.Services;

public class ReconciliationService : BackgroundService
{
    private readonly AnchorOptions _options;
    private readonly StateManager _state;
    private readonly DockerWatcherService _watcher;
    private readonly CloudflareDnsService _dns;
    private readonly CloudflareTunnelService _tunnel;
    private readonly IEnumerable<ILabelHandler> _handlers;
    private readonly ILogger<ReconciliationService> _logger;

    public ReconciliationService(
        IOptions<AnchorOptions> options,
        StateManager state,
        DockerWatcherService watcher,
        CloudflareDnsService dns,
        CloudflareTunnelService tunnel,
        IEnumerable<ILabelHandler> handlers,
        ILogger<ReconciliationService> logger)
    {
        _options = options.Value;
        _state = state;
        _watcher = watcher;
        _dns = dns;
        _tunnel = tunnel;
        _handlers = handlers;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for initial scan to complete
        await Task.Delay(5000, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ReconcileAll(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reconciliation loop failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.SyncIntervalSeconds), stoppingToken);
        }
    }

    public async Task ReconcileAll(CancellationToken ct)
    {
        _logger.LogDebug("Starting reconciliation cycle");
        var fixes = 0;

        foreach (var host in _options.Hosts)
        {
            try
            {
                fixes += await ReconcileHost(host, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reconciliation failed for host {Host}", host.Name);
            }
        }

        _state.AddEvent(new AnchorEvent
        {
            Type = "reconciliation_run",
            Message = $"Reconciliation completed. {fixes} fix(es) applied."
        });
    }

    private async Task<int> ReconcileHost(DockerHostConfig host, CancellationToken ct)
    {
        if (!_watcher.Clients.TryGetValue(host.Name, out var client))
        {
            _logger.LogWarning("No client for host {Host}, skipping reconciliation", host.Name);
            return 0;
        }

        int fixes = 0;

        try
        {
            var containers = await client.Containers.ListContainersAsync(
                new ContainersListParameters { All = false }, ct);

            _state.UpdateHostStatus(host.Name, true, containers.Count);

            // Find containers with anchor labels that are running but not tracked
            var runningAnchorContainerIds = new HashSet<string>();

            foreach (var container in containers)
            {
                if (!container.Labels.ContainsKey("anchor.name")) continue;

                runningAnchorContainerIds.Add(container.ID);

                var existing = _state.Get(host.Name, container.ID);

                // Mark as still running so the grace period timer stays fresh
                if (existing != null)
                {
                    existing.LastSeenRunning = DateTime.UtcNow;
                    _state.AddOrUpdate(host.Name, container.ID, existing);
                }

                if (existing == null || existing.State == ServiceState.Error)
                {
                    // Missing or errored — re-sync
                    var inspected = await client.Containers.InspectContainerAsync(container.ID, ct);
                    foreach (var handler in _handlers)
                    {
                        if (inspected.Config.Labels.Keys.Any(k => k.StartsWith($"{handler.Prefix}.")))
                        {
                            await handler.OnContainerStarted(host.Name, container.ID, inspected.Config.Labels);

                            var managed = _state.Get(host.Name, container.ID);
                            if (managed != null)
                            {
                                managed.ContainerName = inspected.Name.TrimStart('/');
                                managed.ContainerImage = inspected.Config.Image;
                                managed.ContainerStatus = inspected.State.Status;
                                managed.ContainerStartedAt = inspected.State.StartedAt != null
                                    ? DateTime.Parse(inspected.State.StartedAt)
                                    : null;
                                _state.AddOrUpdate(host.Name, container.ID, managed);
                            }
                        }
                    }

                    var svcName = container.Labels.TryGetValue("anchor.name", out var n) ? n : "unknown";
                    var access = container.Labels.TryGetValue("anchor.access", out var a) ? a : "unknown";
                    var hasMonitor = container.Labels.Keys.Any(k => k.StartsWith("anchor.monitor."));

                    var details = new List<string>();
                    if (access is "external" or "internal") details.Add($"synced DNS ({access})");
                    if (access == "external") details.Add("added tunnel route");
                    if (hasMonitor) details.Add("created monitor");
                    if (access == "none" && !hasMonitor) details.Add("tracked service");

                    fixes++;
                    _state.AddEvent(new AnchorEvent
                    {
                        Type = "reconciliation_fix",
                        Host = host.Name,
                        Service = svcName,
                        Message = existing == null
                            ? $"Untracked container found → {string.Join(", ", details)}"
                            : $"Re-synced errored container → {string.Join(", ", details)}"
                    });
                }
            }

            // Find tracked services whose containers are no longer running
            var gracePeriod = TimeSpan.FromSeconds(_options.OrphanGracePeriodSeconds);
            var orphaned = _state.GetByHost(host.Name)
                .Where(s => !runningAnchorContainerIds.Contains(s.ContainerId))
                .ToList();

            foreach (var orphan in orphaned)
            {
                var lastSeen = orphan.LastSeenRunning ?? orphan.ContainerStartedAt ?? DateTime.MinValue;
                var elapsed = DateTime.UtcNow - lastSeen;

                if (elapsed < gracePeriod)
                {
                    _logger.LogDebug(
                        "Orphaned service {Service} on {Host} still within grace period ({Remaining}s remaining), skipping cleanup",
                        orphan.AnchorName, host.Name, (int)(gracePeriod - elapsed).TotalSeconds);
                    continue;
                }

                _logger.LogInformation(
                    "Orphaned service {Service} on {Host} (container {Id} no longer running, grace period expired), cleaning up",
                    orphan.AnchorName, host.Name, orphan.ContainerId);

                foreach (var handler in _handlers)
                {
                    await handler.OnContainerStopped(host.Name, orphan.ContainerId);
                }

                fixes++;
                _state.AddEvent(new AnchorEvent
                {
                    Type = "reconciliation_fix",
                    Host = host.Name,
                    Service = orphan.AnchorName,
                    Message = "Removed orphaned service (container no longer running)"
                });
            }
        }
        catch
        {
            _state.UpdateHostStatus(host.Name, false);
            throw;
        }

        return fixes;
    }
}
