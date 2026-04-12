using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anchor.Api.Configuration;
using Anchor.Api.Models;
using Microsoft.Extensions.Options;

namespace Anchor.Api.Services;

public class CloudflareTunnelService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AnchorOptions _options;
    private readonly ILogger<CloudflareTunnelService> _logger;

    public CloudflareTunnelService(
        IHttpClientFactory httpClientFactory,
        IOptions<AnchorOptions> options,
        ILogger<CloudflareTunnelService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    private HttpClient CreateClient() => _httpClientFactory.CreateClient("cloudflare");

    private string ConfigUrl =>
        $"accounts/{_options.CfAccountId}/cfd_tunnel/{_options.CfTunnelId}/configurations";

    public async Task<TunnelConfig> GetConfig()
    {
        var client = CreateClient();
        var response = await client.GetAsync(ConfigUrl);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CloudflareResponse<TunnelConfigWrapper>>();
        return result?.Result?.Config ?? new TunnelConfig();
    }

    public async Task AddIngressRule(string hostname, string service)
    {
        var config = await GetConfig();
        var ingress = config.Ingress;

        // Check if rule already exists
        var existing = ingress.FindIndex(r => r.Hostname == hostname);
        if (existing >= 0)
        {
            ingress[existing].Service = service;
            _logger.LogInformation("Updated tunnel route for {Hostname} → {Service}", hostname, service);
        }
        else
        {
            // Insert before the catch-all (last entry)
            var catchAllIndex = ingress.FindIndex(r => r.Hostname == null);
            if (catchAllIndex >= 0)
                ingress.Insert(catchAllIndex, new TunnelRoute { Hostname = hostname, Service = service });
            else
                ingress.Add(new TunnelRoute { Hostname = hostname, Service = service });

            _logger.LogInformation("Added tunnel route for {Hostname} → {Service}", hostname, service);
        }

        // Ensure catch-all exists at the end
        EnsureCatchAll(ingress);

        await PutConfig(config);
    }

    public async Task RemoveIngressRule(string hostname)
    {
        var config = await GetConfig();
        var removed = config.Ingress.RemoveAll(r => r.Hostname == hostname);

        if (removed > 0)
        {
            EnsureCatchAll(config.Ingress);
            await PutConfig(config);
            _logger.LogInformation("Removed tunnel route for {Hostname}", hostname);
        }
    }

    public async Task<List<TunnelRoute>> ListRoutes()
    {
        var config = await GetConfig();
        return config.Ingress.Where(r => r.Hostname != null).ToList();
    }

    private async Task PutConfig(TunnelConfig config)
    {
        var client = CreateClient();
        var wrapper = new TunnelConfigWrapper { Config = config };
        var response = await client.PutAsJsonAsync(ConfigUrl, wrapper);
        response.EnsureSuccessStatusCode();
    }

    private static void EnsureCatchAll(List<TunnelRoute> ingress)
    {
        // Remove any existing catch-all entries
        ingress.RemoveAll(r => r.Hostname == null);

        // Add catch-all at the end
        ingress.Add(new TunnelRoute { Hostname = null, Service = "http_status:404" });
    }

    // Internal models for tunnel config API
    public class TunnelConfig
    {
        [JsonPropertyName("ingress")]
        public List<TunnelRoute> Ingress { get; set; } = new();
    }

    private class TunnelConfigWrapper
    {
        [JsonPropertyName("config")]
        public TunnelConfig Config { get; set; } = new();
    }

    private class CloudflareResponse<T>
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("result")]
        public T? Result { get; set; }
    }
}
