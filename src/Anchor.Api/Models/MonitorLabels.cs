namespace Anchor.Api.Models;

public class MonitorLabels
{
    public string Type { get; set; } = "http";
    public string Url { get; set; } = string.Empty;
    public int Interval { get; set; } = 60;
    public int Retries { get; set; } = 3;
    public List<int> NotificationIds { get; set; } = new();
    public List<string> RawNotificationRefs { get; set; } = new();

    public static MonitorLabels? TryParse(IDictionary<string, string> labels, string? resolvedDomain = null)
    {
        // Only activate if at least one anchor.monitor.* label exists
        if (!labels.Keys.Any(k => k.StartsWith("anchor.monitor.")))
            return null;

        var result = new MonitorLabels();

        if (labels.TryGetValue("anchor.monitor.type", out var type) && !string.IsNullOrWhiteSpace(type))
            result.Type = type.ToLowerInvariant();

        if (labels.TryGetValue("anchor.monitor.url", out var url) && !string.IsNullOrWhiteSpace(url))
            result.Url = url;
        else if (!string.IsNullOrEmpty(resolvedDomain))
            result.Url = $"https://{resolvedDomain}";
        else
            result.Url = string.Empty; // monitor-only, URL must be set explicitly

        if (labels.TryGetValue("anchor.monitor.interval", out var interval) && int.TryParse(interval, out var i))
            result.Interval = i;

        if (labels.TryGetValue("anchor.monitor.retries", out var retries) && int.TryParse(retries, out var r))
            result.Retries = r;

        if (labels.TryGetValue("anchor.monitor.notifications", out var notifications) && !string.IsNullOrWhiteSpace(notifications))
        {
            result.RawNotificationRefs = notifications
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }

        return result;
    }
}
