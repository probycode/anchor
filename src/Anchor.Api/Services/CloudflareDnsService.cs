using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anchor.Api.Configuration;
using Anchor.Api.Models;
using Microsoft.Extensions.Options;

namespace Anchor.Api.Services;

public class CloudflareDnsService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AnchorOptions _options;
    private readonly ILogger<CloudflareDnsService> _logger;
    private readonly Dictionary<string, string> _zoneIdCache = new();

    public CloudflareDnsService(
        IHttpClientFactory httpClientFactory,
        IOptions<AnchorOptions> options,
        ILogger<CloudflareDnsService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    private HttpClient CreateClient() => _httpClientFactory.CreateClient("cloudflare");

    public async Task<string?> GetZoneId(string domain)
    {
        var baseDomain = ExtractBaseDomain(domain);

        if (_zoneIdCache.TryGetValue(baseDomain, out var cached))
            return cached;

        var client = CreateClient();
        var response = await client.GetAsync($"zones?name={baseDomain}");
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CloudflareListResponse<ZoneResult>>();
        var zoneId = result?.Result?.FirstOrDefault()?.Id;

        if (zoneId != null)
            _zoneIdCache[baseDomain] = zoneId;

        return zoneId;
    }

    public async Task<DnsRecord?> GetRecord(string zoneId, string name, string type)
    {
        var client = CreateClient();
        var response = await client.GetAsync($"zones/{zoneId}/dns_records?name={name}&type={type}");
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CloudflareListResponse<DnsRecord>>();
        return result?.Result?.FirstOrDefault();
    }

    public async Task<DnsRecord> CreateOrUpdateCname(string domain, string target)
    {
        var zoneId = await GetZoneId(domain)
            ?? throw new InvalidOperationException($"Zone not found for domain: {domain}");

        var existing = await GetRecord(zoneId, domain, "CNAME");

        var record = new DnsRecord
        {
            Type = "CNAME",
            Name = domain,
            Content = target,
            Proxied = true,
            Ttl = 1
        };

        var client = CreateClient();

        if (existing != null)
        {
            var response = await client.PutAsJsonAsync($"zones/{zoneId}/dns_records/{existing.Id}", record);
            response.EnsureSuccessStatusCode();
            _logger.LogInformation("Updated CNAME record for {Domain} → {Target}", domain, target);
            record.Id = existing.Id;
        }
        else
        {
            var response = await client.PostAsJsonAsync($"zones/{zoneId}/dns_records", record);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<CloudflareResponse<DnsRecord>>();
            record.Id = result?.Result?.Id ?? string.Empty;
            _logger.LogInformation("Created CNAME record for {Domain} → {Target}", domain, target);
        }

        return record;
    }

    public async Task<DnsRecord> CreateOrUpdateA(string domain, string ip)
    {
        var zoneId = await GetZoneId(domain)
            ?? throw new InvalidOperationException($"Zone not found for domain: {domain}");

        var existing = await GetRecord(zoneId, domain, "A");

        var record = new DnsRecord
        {
            Type = "A",
            Name = domain,
            Content = ip,
            Proxied = false,
            Ttl = 1
        };

        var client = CreateClient();

        if (existing != null)
        {
            var response = await client.PutAsJsonAsync($"zones/{zoneId}/dns_records/{existing.Id}", record);
            response.EnsureSuccessStatusCode();
            _logger.LogInformation("Updated A record for {Domain} → {Ip}", domain, ip);
            record.Id = existing.Id;
        }
        else
        {
            var response = await client.PostAsJsonAsync($"zones/{zoneId}/dns_records", record);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<CloudflareResponse<DnsRecord>>();
            record.Id = result?.Result?.Id ?? string.Empty;
            _logger.LogInformation("Created A record for {Domain} → {Ip}", domain, ip);
        }

        return record;
    }

    public async Task DeleteRecord(string domain)
    {
        var zoneId = await GetZoneId(domain);
        if (zoneId == null) return;

        var client = CreateClient();

        // Try deleting both CNAME and A records
        foreach (var type in new[] { "CNAME", "A" })
        {
            var existing = await GetRecord(zoneId, domain, type);
            if (existing != null)
            {
                var response = await client.DeleteAsync($"zones/{zoneId}/dns_records/{existing.Id}");
                response.EnsureSuccessStatusCode();
                _logger.LogInformation("Deleted {Type} record for {Domain}", type, domain);
            }
        }
    }

    public async Task<List<DnsRecord>> ListManagedRecords(string zoneId)
    {
        var client = CreateClient();
        var allRecords = new List<DnsRecord>();
        var page = 1;

        while (true)
        {
            var response = await client.GetAsync($"zones/{zoneId}/dns_records?page={page}&per_page=100");
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<CloudflareListResponse<DnsRecord>>();
            if (result?.Result == null || result.Result.Count == 0)
                break;

            allRecords.AddRange(result.Result);

            if (result.Result.Count < 100)
                break;

            page++;
        }

        return allRecords;
    }

    private static string ExtractBaseDomain(string domain)
    {
        var parts = domain.Split('.');
        return parts.Length >= 2
            ? string.Join('.', parts[^2..])
            : domain;
    }

    // Cloudflare API response wrappers
    private class CloudflareResponse<T>
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("result")]
        public T? Result { get; set; }
    }

    private class CloudflareListResponse<T>
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("result")]
        public List<T>? Result { get; set; }
    }

    private class ZoneResult
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
