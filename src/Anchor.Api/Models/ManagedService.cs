namespace Anchor.Api.Models;

public class ManagedService
{
    public string ContainerId { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public string AnchorName { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public string Access { get; set; } = string.Empty; // "external" | "internal"
    public ServiceState State { get; set; } = ServiceState.Pending;
    public DnsRecord? DnsRecord { get; set; }
    public bool TunnelRouted { get; set; }
    public string ContainerImage { get; set; } = string.Empty;
    public string ContainerStatus { get; set; } = string.Empty;
    public DateTime? ContainerStartedAt { get; set; }
    public Dictionary<string, string> Labels { get; set; } = new();
    public DateTime? LastSeenRunning { get; set; }
}
