using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace DoomOverDns.Transport;

public sealed class CloudflareClient : IDisposable
{
    private readonly HttpClient httpClient;
    private readonly bool disposeHttpClient;

    public CloudflareClient(string apiToken, HttpClient? httpClient = null)
    {
        this.httpClient = httpClient ?? new HttpClient
        {
            BaseAddress = new Uri("https://api.cloudflare.com/client/v4/")
        };
        disposeHttpClient = httpClient is null;
        this.httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiToken);
    }

    public async Task<string> GetZoneIdAsync(string zoneName, CancellationToken cancellationToken = default)
    {
        var response = await GetAsync<CloudflareResponse<List<ZoneResponse>>>(
            $"zones?name={Uri.EscapeDataString(zoneName)}",
            cancellationToken);

        return response.Result.FirstOrDefault()?.Id
            ?? throw new InvalidOperationException($"Zone '{zoneName}' was not found in the Cloudflare account.");
    }

    public async Task<int> GetSafeZoneCapacityAsync(string zoneId, CancellationToken cancellationToken = default)
    {
        var response = await GetAsync<CloudflareResponse<ZoneDetailsResponse>>($"zones/{zoneId}", cancellationToken);
        var legacyPlanId = response.Result.Plan.LegacyId?.ToLowerInvariant();
        return legacyPlanId switch
        {
            "free" => 185,
            "pro" => 3400,
            "business" => 3400,
            "enterprise" => 3400,
            _ => 185
        };
    }

    public async Task<IReadOnlyList<DnsRecordResponse>> ListTxtRecordsAsync(
        string zoneId,
        CancellationToken cancellationToken = default)
    {
        var records = new List<DnsRecordResponse>();
        var page = 1;

        while (true)
        {
            var response = await GetAsync<CloudflareResponse<List<DnsRecordResponse>>>(
                $"zones/{zoneId}/dns_records?type=TXT&per_page=100&page={page}",
                cancellationToken);

            records.AddRange(response.Result);

            if (response.ResultInfo is null || response.ResultInfo.Page >= response.ResultInfo.TotalPages)
            {
                break;
            }

            page++;
        }

        return records;
    }

    public async Task CreateTxtRecordAsync(
        string zoneId,
        string name,
        string content,
        int ttl = 1,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            type = "TXT",
            name,
            content,
            ttl
        };

        var response = await httpClient.PostAsJsonAsync($"zones/{zoneId}/dns_records", payload, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeleteRecordAsync(string zoneId, string recordId, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.DeleteAsync($"zones/{zoneId}/dns_records/{recordId}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public void Dispose()
    {
        if (disposeHttpClient)
        {
            httpClient.Dispose();
        }
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync(path, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, payload);

        return System.Text.Json.JsonSerializer.Deserialize<T>(payload, JsonOptions.Default)
            ?? throw new InvalidOperationException("Cloudflare returned an empty response payload.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, payload);
    }

    private static void EnsureSuccess(HttpResponseMessage response, string payload)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Cloudflare request failed with {(int)response.StatusCode}: {payload}");
        }

        if (payload.Length == 0)
        {
            return;
        }

        var envelope = System.Text.Json.JsonSerializer.Deserialize<CloudflareResponseMarker>(payload, JsonOptions.Default);
        if (envelope is { Success: false })
        {
            throw new InvalidOperationException($"Cloudflare request failed: {payload}");
        }
    }

    private sealed class CloudflareResponseMarker
    {
        [JsonPropertyName("success")]
        public bool Success { get; init; }
    }

    private sealed class CloudflareResponse<T>
    {
        [JsonPropertyName("result")]
        public T Result { get; init; } = default!;

        [JsonPropertyName("result_info")]
        public CloudflareResultInfo? ResultInfo { get; init; }
    }

    private sealed class CloudflareResultInfo
    {
        [JsonPropertyName("page")]
        public int Page { get; init; }

        [JsonPropertyName("total_pages")]
        public int TotalPages { get; init; }
    }

    private sealed class ZoneResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;
    }

    private sealed class ZoneDetailsResponse
    {
        [JsonPropertyName("plan")]
        public ZonePlanResponse Plan { get; init; } = new();
    }

    private sealed class ZonePlanResponse
    {
        [JsonPropertyName("legacy_id")]
        public string? LegacyId { get; init; }
    }
}

public sealed class DnsRecordResponse
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
}
