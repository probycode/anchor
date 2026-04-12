using Anchor.Api.Configuration;
using Anchor.Api.Models;
using Anchor.Api.Services;
using Microsoft.Extensions.Options;

namespace Anchor.Api.Handlers;

public class DnsLabelHandler : ILabelHandler
{
    private readonly StateManager _state;
    private readonly CloudflareDnsService _dns;
    private readonly CloudflareTunnelService _tunnel;
    private readonly AnchorOptions _options;
    private readonly ILogger<DnsLabelHandler> _logger;

    public string Prefix => "anchor";

    public DnsLabelHandler(
        StateManager state,
        CloudflareDnsService dns,
        CloudflareTunnelService tunnel,
        IOptions<AnchorOptions> options,
        ILogger<DnsLabelHandler> logger)
    {
        _state = state;
        _dns = dns;
        _tunnel = tunnel;
        _options = options.Value;
        _logger = logger;
    }

    public async Task OnContainerStarted(string hostName, string containerId, IDictionary<string, string> labels)
    {
        var anchorLabels = AnchorLabels.TryParse(labels, _options.BaseDomain);
        if (anchorLabels == null) return;

        var service = new ManagedService
        {
            ContainerId = containerId,
            Host = hostName,
            AnchorName = anchorLabels.Name,
            Domain = anchorLabels.ResolvedDomain,
            Access = anchorLabels.Access,
            State = ServiceState.Pending,
            Labels = new Dictionary<string, string>(labels)
        };

        _state.AddOrUpdate(hostName, containerId, service);
        _state.AddEvent(new AnchorEvent
        {
            Type = "container_detected",
            Host = hostName,
            Service = anchorLabels.Name,
            Domain = anchorLabels.ResolvedDomain,
            Message = "Container started with anchor labels"
        });

        try
        {
            if (anchorLabels.Access == "none")
            {
                // Monitor-only: no DNS or tunnel, just track the service
                service.State = ServiceState.Synced;
            }
            else if (anchorLabels.Access == "external")
            {
                var tunnelTarget = $"{_options.CfTunnelId}.cfargotunnel.com";
                var dnsRecord = await _dns.CreateOrUpdateCname(anchorLabels.ResolvedDomain, tunnelTarget);
                service.DnsRecord = dnsRecord;

                // Per-service override via label, or fall back to global default
                var tunnelService = labels.TryGetValue("anchor.tunnel.service", out var svc)
                    ? svc
                    : _options.TunnelService;
                await _tunnel.AddIngressRule(anchorLabels.ResolvedDomain, tunnelService);
                service.TunnelRouted = true;

                _state.AddEvent(new AnchorEvent
                {
                    Type = "dns_created",
                    Host = hostName,
                    Service = anchorLabels.Name,
                    Domain = anchorLabels.ResolvedDomain,
                    Message = $"Created CNAME record → tunnel"
                });

                _state.AddEvent(new AnchorEvent
                {
                    Type = "tunnel_route_added",
                    Host = hostName,
                    Service = anchorLabels.Name,
                    Domain = anchorLabels.ResolvedDomain,
                    Message = "Added tunnel ingress rule"
                });
            }
            else // internal
            {
                var dnsRecord = await _dns.CreateOrUpdateA(anchorLabels.ResolvedDomain, _options.LocalIp);
                service.DnsRecord = dnsRecord;

                _state.AddEvent(new AnchorEvent
                {
                    Type = "dns_created",
                    Host = hostName,
                    Service = anchorLabels.Name,
                    Domain = anchorLabels.ResolvedDomain,
                    Message = $"Created A record → {_options.LocalIp}"
                });
            }

            service.State = ServiceState.Synced;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sync DNS for {Service} on {Host}", anchorLabels.Name, hostName);
            service.State = ServiceState.Error;

            _state.AddEvent(new AnchorEvent
            {
                Type = "dns_error",
                Host = hostName,
                Service = anchorLabels.Name,
                Domain = anchorLabels.ResolvedDomain,
                Message = $"DNS sync failed: {ex.Message}",
                Success = false
            });
        }

        _state.AddOrUpdate(hostName, containerId, service);
    }

    public async Task OnContainerStopped(string hostName, string containerId)
    {
        var service = _state.Get(hostName, containerId);
        if (service == null) return;

        service.State = ServiceState.Removing;
        _state.AddOrUpdate(hostName, containerId, service);

        try
        {
            if (service.Access != "none")
            {
                await _dns.DeleteRecord(service.Domain);

                _state.AddEvent(new AnchorEvent
                {
                    Type = "dns_deleted",
                    Host = hostName,
                    Service = service.AnchorName,
                    Domain = service.Domain,
                    Message = "DNS record removed"
                });

                if (service.Access == "external")
                {
                    await _tunnel.RemoveIngressRule(service.Domain);

                    _state.AddEvent(new AnchorEvent
                    {
                        Type = "tunnel_route_removed",
                        Host = hostName,
                        Service = service.AnchorName,
                        Domain = service.Domain,
                        Message = "Tunnel ingress rule removed"
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clean up DNS for {Service} on {Host}", service.AnchorName, hostName);

            _state.AddEvent(new AnchorEvent
            {
                Type = "dns_error",
                Host = hostName,
                Service = service.AnchorName,
                Domain = service.Domain,
                Message = $"DNS cleanup failed: {ex.Message}",
                Success = false
            });
        }

        _state.Remove(hostName, containerId);

        _state.AddEvent(new AnchorEvent
        {
            Type = "container_removed",
            Host = hostName,
            Service = service.AnchorName,
            Message = "Container stopped, service removed"
        });
    }

    public Task Reconcile(string hostName, IEnumerable<ManagedService> currentState)
    {
        // Reconciliation is handled by ReconciliationService
        return Task.CompletedTask;
    }
}
