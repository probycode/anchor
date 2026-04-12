namespace Anchor.Api.Models;

public class AnchorLabels
{
    public string Name { get; set; } = string.Empty;
    public string Access { get; set; } = string.Empty; // "external" | "internal" | "none"
    public string? Domain { get; set; }
    public string ResolvedDomain { get; set; } = string.Empty;

    public static AnchorLabels? TryParse(IDictionary<string, string> labels, string baseDomain)
    {
        if (!labels.TryGetValue("anchor.name", out var name) || string.IsNullOrWhiteSpace(name))
            return null;

        if (!labels.TryGetValue("anchor.access", out var access) || string.IsNullOrWhiteSpace(access))
            return null;

        access = access.ToLowerInvariant();
        if (access is not ("external" or "internal" or "none"))
            return null;

        labels.TryGetValue("anchor.domain", out var domain);

        var resolvedDomain = !string.IsNullOrWhiteSpace(domain)
            ? domain
            : $"{name}.{baseDomain}";

        return new AnchorLabels
        {
            Name = name,
            Access = access,
            Domain = domain,
            ResolvedDomain = resolvedDomain
        };
    }
}
