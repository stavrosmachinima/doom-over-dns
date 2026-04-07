using System.Text.Json;
using System.Text.Json.Serialization;

namespace DoomOverDns.Transport;

public sealed record StripeManifest
{
    [JsonPropertyName("filename")]
    public string Filename { get; init; } = string.Empty;

    [JsonPropertyName("size")]
    public long Size { get; init; }

    [JsonPropertyName("sha256")]
    public string Sha256 { get; init; } = string.Empty;

    [JsonPropertyName("chunks")]
    public int Chunks { get; init; }

    [JsonPropertyName("zones")]
    public IReadOnlyList<string> Zones { get; init; } = Array.Empty<string>();

    [JsonPropertyName("zone_capacities")]
    public IReadOnlyList<int>? ZoneCapacities { get; init; }

    [JsonPropertyName("chunks_per_zone")]
    public int ChunksPerZone { get; init; }

    [JsonPropertyName("compressed")]
    public bool Compressed { get; init; }

    public static StripeManifest Parse(string json)
    {
        var manifest = JsonSerializer.Deserialize<StripeManifest>(json, JsonOptions.Default);
        if (manifest is null)
        {
            throw new InvalidOperationException("The stripe manifest could not be deserialized.");
        }

        if (manifest.Zones.Count == 0)
        {
            throw new InvalidOperationException("The stripe manifest does not contain any zones.");
        }

        if (manifest.Chunks < 0)
        {
            throw new InvalidOperationException("The stripe manifest contains an invalid chunk count.");
        }

        return manifest with
        {
            ZoneCapacities = manifest.GetNormalizedZoneCapacities().ToArray()
        };
    }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this with
        {
            ZoneCapacities = GetNormalizedZoneCapacities().ToArray()
        }, JsonOptions.Default);
    }

    public IReadOnlyList<int> GetNormalizedZoneCapacities()
    {
        if (ZoneCapacities is { Count: > 0 })
        {
            if (ZoneCapacities.Count != Zones.Count)
            {
                throw new InvalidOperationException("The stripe manifest has mismatched zone and capacity counts.");
            }

            return ZoneCapacities;
        }

        return Zones.Select(_ => ChunksPerZone).ToArray();
    }

    public string GetZoneForChunk(int chunkIndex)
    {
        if (chunkIndex < 0 || chunkIndex >= Chunks)
        {
            throw new ArgumentOutOfRangeException(nameof(chunkIndex));
        }

        var capacities = GetNormalizedZoneCapacities();
        var running = 0;
        for (var i = 0; i < capacities.Count; i++)
        {
            running += capacities[i];
            if (chunkIndex < running)
            {
                return Zones[i];
            }
        }

        throw new InvalidOperationException("The stripe manifest cannot map the requested chunk to a zone.");
    }

    public StripeManifest WithZones(IReadOnlyList<string> zones, IReadOnlyList<int> capacities)
    {
        return this with
        {
            Zones = zones,
            ZoneCapacities = capacities,
            ChunksPerZone = capacities.Count > 0 ? capacities[0] : 0
        };
    }
}
