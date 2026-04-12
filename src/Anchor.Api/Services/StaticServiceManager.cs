using Anchor.Api.Configuration;
using Anchor.Api.Models;
using Microsoft.Extensions.Options;

namespace Anchor.Api.Services;

public class StaticServiceManager : BackgroundService
{
    private readonly AnchorOptions _options;
    private readonly StateManager _state;
    private readonly CloudflareDnsService _dns;
    private readonly CloudflareTunnelService _tunnel;
    private readonly ILogger<StaticServiceManager> _logger;

    public StaticServiceManager(
        IOptions<AnchorOptions> options,
        StateManager state,
        CloudflareDnsService dns,
        CloudflareTunnelService tunnel,
        ILogger<StaticServiceManager> logger)
    {
        _options = options.Value;
        _state = state;
        _dns = dns;
        _tunnel = tunnel;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.StaticServices.Count == 0) return;

        _logger.LogInformation("Syncing {Count} static services", _options.StaticServices.Count);

        foreach (var svc in _options.StaticServices)
        {
            if (stoppingToken.IsCancellationRequested) break;
            await SyncStaticService(svc);
        }
    }

    private async Task SyncStaticService(StaticServiceConfig svc)
    {
        var domain = !string.IsNullOrWhiteSpace(svc.Domain)
            ? svc.Domain
            : $"{svc.Name}.{_options.BaseDomain}";

        var managedService = new ManagedService
        {
            ContainerId = $"static:{svc.Name}",
            ContainerName = svc.Name,
            Host = "static",
            AnchorName = svc.Name,
            Domain = domain,
            Access = svc.Access,
            State = ServiceState.Pending,
            ContainerImage = "static",
            ContainerStatus = "static",
            Labels = new Dictionary<string, string>
            {
                ["anchor.name"] = svc.Name,
                ["anchor.access"] = svc.Access,
            }
        };

        _state.AddOrUpdate("static", $"static:{svc.Name}", managedService);

        try
        {
            if (svc.Access == "external")
            {
                var tunnelTarget = $"{_options.CfTunnelId}.cfargotunnel.com";
                var dnsRecord = await _dns.CreateOrUpdateCname(domain, tunnelTarget);
                managedService.DnsRecord = dnsRecord;

                var tunnelService = svc.TunnelService ?? _options.TunnelService;
                await _tunnel.AddIngressRule(domain, tunnelService);
                managedService.TunnelRouted = true;

                _state.AddEvent(new AnchorEvent
                {
                    Type = "dns_created",
                    Host = "static",
                    Service = svc.Name,
                    Domain = domain,
                    Message = $"Created CNAME record for static service → tunnel"
                });
            }
            else
            {
                var ip = svc.Ip ?? _options.LocalIp;
                var dnsRecord = await _dns.CreateOrUpdateA(domain, ip);
                managedService.DnsRecord = dnsRecord;

                _state.AddEvent(new AnchorEvent
                {
                    Type = "dns_created",
                    Host = "static",
                    Service = svc.Name,
                    Domain = domain,
                    Message = $"Created A record for static service → {ip}"
                });
            }

            managedService.State = ServiceState.Synced;
            _logger.LogInformation("Synced static service {Name} → {Domain}", svc.Name, domain);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sync static service {Name}", svc.Name);
            managedService.State = ServiceState.Error;

            _state.AddEvent(new AnchorEvent
            {
                Type = "dns_error",
                Host = "static",
                Service = svc.Name,
                Domain = domain,
                Message = $"Static service sync failed: {ex.Message}",
                Success = false
            });
        }

        _state.AddOrUpdate("static", $"static:{svc.Name}", managedService);
    }
}
