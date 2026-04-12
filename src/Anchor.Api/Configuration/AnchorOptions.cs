namespace Anchor.Api.Configuration;

public class AnchorOptions
{
    public string BaseDomain { get; set; } = string.Empty;
    public string LocalIp { get; set; } = string.Empty;
    public List<DockerHostConfig> Hosts { get; set; } = new();
    public string CfApiToken { get; set; } = string.Empty;
    public string CfAccountId { get; set; } = string.Empty;
    public string CfTunnelId { get; set; } = string.Empty;
    public string CfTunnelName { get; set; } = string.Empty;
    public string LogLevel { get; set; } = "info";
    public int SyncIntervalSeconds { get; set; } = 60;
    public int OrphanGracePeriodSeconds { get; set; } = 300; // Wait before cleaning up stopped containers
    public int UiPort { get; set; } = 3000;
    public string TunnelService { get; set; } = "http://traefik:80"; // Default tunnel ingress target
    public List<StaticServiceConfig> StaticServices { get; set; } = new();

    // Uptime Kuma integration (optional — disabled if URL not set)
    public string? UptimeKumaUrl { get; set; }
    public string? UptimeKumaUsername { get; set; }
    public string? UptimeKumaPassword { get; set; }
}

public class DockerHostConfig
{
    public string Name { get; set; } = string.Empty;
    public string Socket { get; set; } = "unix:///var/run/docker.sock";
}

public class StaticServiceConfig
{
    public string Name { get; set; } = string.Empty;         // e.g. "printer"
    public string Access { get; set; } = "internal";          // "internal" | "external"
    public string? Domain { get; set; }                       // optional full domain override
    public string? Ip { get; set; }                           // LAN IP override (defaults to ANCHOR_LOCAL_IP)
    public string? TunnelService { get; set; }                // tunnel target override for external
}
