using Anchor.Api.Configuration;
using Anchor.Api.Handlers;
using Anchor.Api.Models;
using Docker.DotNet;
using Docker.DotNet.Models;
using Microsoft.Extensions.Options;

namespace Anchor.Api.Services;

public class DockerWatcherService : BackgroundService
{
    private readonly AnchorOptions _options;
    private readonly IEnumerable<ILabelHandler> _handlers;
    private readonly StateManager _state;
    private readonly ILogger<DockerWatcherService> _logger;
    private readonly Dictionary<string, DockerClient> _clients = new();

    public DockerWatcherService(
        IOptions<AnchorOptions> options,
        IEnumerable<ILabelHandler> handlers,
        StateManager state,
        ILogger<DockerWatcherService> logger)
    {
        _options = options.Value;
        _handlers = handlers;
        _state = state;
        _logger = logger;
    }

    public IReadOnlyDictionary<string, DockerClient> Clients => _clients;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initial scan of all hosts
        foreach (var host in _options.Hosts)
        {
            await ConnectAndScan(host, stoppingToken);
        }

        // Watch events on all hosts in parallel
        var watchTasks = _options.Hosts.Select(host =>
            WatchHost(host, stoppingToken));

        await Task.WhenAll(watchTasks);
    }

    private async Task ConnectAndScan(DockerHostConfig host, CancellationToken ct)
    {
        try
        {
            var client = CreateClient(host);
            _clients[host.Name] = client;

            var containers = await client.Containers.ListContainersAsync(
                new ContainersListParameters { All = false }, ct);

            var anchorCount = 0;
            foreach (var container in containers)
            {
                if (container.Labels.ContainsKey("anchor.name"))
                {
                    var inspected = await client.Containers.InspectContainerAsync(container.ID, ct);
                    await HandleContainerStart(host.Name, inspected);
                    anchorCount++;
                }
            }

            _state.UpdateHostStatus(host.Name, true, containers.Count);
            _state.AddEvent(new AnchorEvent
            {
                Type = "host_connected",
                Host = host.Name,
                Message = $"Connected. Found {containers.Count} containers ({anchorCount} with anchor labels)"
            });

            _logger.LogInformation(
                "Connected to {Host}: {Total} containers, {Anchor} with anchor labels",
                host.Name, containers.Count, anchorCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to Docker host {Host} at {Socket}", host.Name, host.Socket);
            _state.UpdateHostStatus(host.Name, false);
            _state.AddEvent(new AnchorEvent
            {
                Type = "host_disconnected",
                Host = host.Name,
                Message = $"Connection failed: {ex.Message}",
                Success = false
            });
        }
    }

    private async Task WatchHost(DockerHostConfig host, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (!_clients.ContainsKey(host.Name))
                    await ConnectAndScan(host, ct);

                var client = _clients[host.Name];

                var progress = new Progress<Message>(async msg =>
                {
                    if (msg.Type != "container") return;

                    try
                    {
                        switch (msg.Action)
                        {
                            case "start":
                                var inspected = await client.Containers.InspectContainerAsync(msg.ID, ct);
                                await HandleContainerStart(host.Name, inspected);
                                break;

                            case "stop":
                            case "die":
                            case "destroy":
                                await HandleContainerStop(host.Name, msg.ID);
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error handling Docker event {Action} for {Id} on {Host}",
                            msg.Action, msg.ID, host.Name);
                    }
                });

                await client.System.MonitorEventsAsync(
                    new ContainerEventsParameters
                    {
                        Filters = new Dictionary<string, IDictionary<string, bool>>
                        {
                            ["type"] = new Dictionary<string, bool> { ["container"] = true },
                            ["event"] = new Dictionary<string, bool>
                            {
                                ["start"] = true,
                                ["stop"] = true,
                                ["die"] = true,
                                ["destroy"] = true
                            }
                        }
                    },
                    progress,
                    ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Event stream disconnected for {Host}, reconnecting in 10s", host.Name);
                _state.UpdateHostStatus(host.Name, false);
                _state.AddEvent(new AnchorEvent
                {
                    Type = "host_disconnected",
                    Host = host.Name,
                    Message = $"Event stream lost: {ex.Message}",
                    Success = false
                });

                _clients.Remove(host.Name);

                try { await Task.Delay(10_000, ct); }
                catch (OperationCanceledException) { break; }
            }
        }
    }

    private async Task HandleContainerStart(string hostName, ContainerInspectResponse container)
    {
        var labels = container.Config.Labels;
        if (labels == null || !labels.ContainsKey("anchor.name")) return;

        var service = _state.Get(hostName, container.ID);
        if (service != null && service.State == ServiceState.Synced) return; // Already tracked

        foreach (var handler in _handlers)
        {
            if (labels.Keys.Any(k => k.StartsWith($"{handler.Prefix}.")))
            {
                await handler.OnContainerStarted(hostName, container.ID, labels);

                // Enrich the managed service with container details
                var managed = _state.Get(hostName, container.ID);
                if (managed != null)
                {
                    managed.ContainerName = container.Name.TrimStart('/');
                    managed.ContainerImage = container.Config.Image;
                    managed.ContainerStatus = container.State.Status;
                    managed.ContainerStartedAt = container.State.StartedAt != null
                        ? DateTime.Parse(container.State.StartedAt)
                        : null;
                    managed.LastSeenRunning = DateTime.UtcNow;
                    _state.AddOrUpdate(hostName, container.ID, managed);
                }
            }
        }
    }

    private async Task HandleContainerStop(string hostName, string containerId)
    {
        var service = _state.Get(hostName, containerId);
        if (service == null) return;

        foreach (var handler in _handlers)
        {
            await handler.OnContainerStopped(hostName, containerId);
        }
    }

    private static DockerClient CreateClient(DockerHostConfig host)
    {
        var uri = new Uri(host.Socket);
        var config = new DockerClientConfiguration(uri);
        return config.CreateClient();
    }

    public override void Dispose()
    {
        foreach (var client in _clients.Values)
            client.Dispose();
        base.Dispose();
    }
}
