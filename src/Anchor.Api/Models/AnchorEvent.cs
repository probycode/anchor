namespace Anchor.Api.Models;

public class AnchorEvent
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Type { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public string Service { get; set; } = string.Empty;
    public string? Domain { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool Success { get; set; } = true;
}
