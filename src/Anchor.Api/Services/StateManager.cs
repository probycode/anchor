using System.Collections.Concurrent;
using Anchor.Api.Models;

namespace Anchor.Api.Services;

public class StateManager
{
    private readonly ConcurrentDictionary<string, ManagedService> _services = new();
    private readonly ConcurrentDictionary<string, DockerHostInfo> _hosts = new();
    private readonly ConcurrentQueue<AnchorEvent> _events = new();
    private const int MaxEvents = 200;

    public static string MakeKey(string hostName, string containerId) => $"{hostName}:{containerId}";

    public void AddOrUpdate(string hostName, string containerId, ManagedService service)
    {
        var key = MakeKey(hostName, containerId);
        _services.AddOrUpdate(key, service, (_, _) => service);
    }

    public void Remove(string hostName, string containerId)
    {
        var key = MakeKey(hostName, containerId);
        _services.TryRemove(key, out _);
    }

    public ManagedService? Get(string hostName, string containerId)
    {
        var key = MakeKey(hostName, containerId);
        _services.TryGetValue(key, out var service);
        return service;
    }

    public IEnumerable<ManagedService> GetAll() => _services.Values;

    public IEnumerable<ManagedService> GetByHost(string hostName) =>
        _services.Values.Where(s => s.Host == hostName);

    public void UpdateHostStatus(string hostName, bool connected, int containerCount = 0)
    {
        _hosts.AddOrUpdate(hostName,
            new DockerHostInfo
            {
                Name = hostName,
                Connected = connected,
                ContainerCount = containerCount,
                LastSeen = connected ? DateTime.UtcNow : null
            },
            (_, existing) =>
            {
                existing.Connected = connected;
                existing.ContainerCount = containerCount;
                if (connected) existing.LastSeen = DateTime.UtcNow;
                return existing;
            });
    }

    public IEnumerable<DockerHostInfo> GetHosts() => _hosts.Values;

    public DockerHostInfo? GetHost(string hostName)
    {
        _hosts.TryGetValue(hostName, out var host);
        return host;
    }

    public void AddEvent(AnchorEvent evt)
    {
        _events.Enqueue(evt);
        while (_events.Count > MaxEvents)
            _events.TryDequeue(out _);
    }

    public IEnumerable<AnchorEvent> GetEvents(string? host = null, string? type = null, string? service = null, int? limit = null)
    {
        IEnumerable<AnchorEvent> query = _events.Reverse();

        if (!string.IsNullOrEmpty(host))
            query = query.Where(e => e.Host == host);

        if (!string.IsNullOrEmpty(type))
        {
            var types = type.Split(',', StringSplitOptions.RemoveEmptyEntries);
            query = query.Where(e => types.Contains(e.Type));
        }

        if (!string.IsNullOrEmpty(service))
            query = query.Where(e => e.Service == service);

        if (limit.HasValue)
            query = query.Take(limit.Value);

        return query;
    }
}
