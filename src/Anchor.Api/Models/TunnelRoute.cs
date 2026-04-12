using System.Text.Json.Serialization;

namespace Anchor.Api.Models;

public class TunnelRoute
{
    [JsonPropertyName("hostname")]
    public string? Hostname { get; set; }

    [JsonPropertyName("service")]
    public string Service { get; set; } = string.Empty;
}
