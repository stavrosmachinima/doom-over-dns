namespace DoomOverDns.Transport;

public sealed class StripePublisher
{
    private readonly CloudflareClient cloudflareClient;

    public StripePublisher(CloudflareClient cloudflareClient)
    {
        this.cloudflareClient = cloudflareClient;
    }

    public async Task<StripeManifest> PublishAsync(
        PublishStripeRequest request,
        CancellationToken cancellationToken = default)
    {
        var encoding = StripeChunking.Encode(request.FileBytes, request.Compress);
        var zoneInfos = await ResolveZoneInfosAsync(request.Zones, cancellationToken);
        var activeZones = SelectActiveZones(zoneInfos, encoding.Chunks.Count);

        if (request.Force)
        {
            foreach (var zone in zoneInfos)
            {
                var records = await cloudflareClient.ListTxtRecordsAsync(zone.ZoneId, cancellationToken);
                var toDelete = records.Where(record => record.Name.StartsWith($"{request.Prefix}-", StringComparison.OrdinalIgnoreCase)).ToArray();
                foreach (var record in toDelete)
                {
                    await cloudflareClient.DeleteRecordAsync(zone.ZoneId, record.Id, cancellationToken);
                }
            }
        }
        else
        {
            foreach (var zone in zoneInfos)
            {
                var records = await cloudflareClient.ListTxtRecordsAsync(zone.ZoneId, cancellationToken);
                if (records.Any(record => record.Name.StartsWith($"{request.Prefix}-", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException(
                        $"Existing TXT records with prefix '{request.Prefix}' were found in zone '{zone.Name}'. Re-run with --force.");
                }
            }
        }

        var zoneNames = activeZones.Select(zone => zone.Name).ToArray();
        var zoneCapacities = activeZones.Select(zone => zone.Capacity).ToArray();
        var manifest = new StripeManifest
        {
            Filename = request.LogicalFileName,
            Size = request.FileBytes.LongLength,
            Sha256 = encoding.OriginalSha256,
            Chunks = encoding.Chunks.Count,
            Zones = zoneNames,
            ZoneCapacities = zoneCapacities,
            ChunksPerZone = zoneCapacities[0],
            Compressed = request.Compress
        };

        var chunkIndex = 0;
        for (var zoneIndex = 0; zoneIndex < activeZones.Count; zoneIndex++)
        {
            var zone = activeZones[zoneIndex];
            var chunkCount = Math.Min(zone.Capacity, encoding.Chunks.Count - chunkIndex);
            for (var localIndex = 0; localIndex < chunkCount; localIndex++)
            {
                var recordName = $"{request.Prefix}-{chunkIndex}.{zone.Name}";
                await cloudflareClient.CreateTxtRecordAsync(zone.ZoneId, recordName, encoding.Chunks[chunkIndex], cancellationToken: cancellationToken);
                chunkIndex++;
            }
        }

        var metaZone = activeZones[0];
        await cloudflareClient.CreateTxtRecordAsync(
            metaZone.ZoneId,
            $"{request.Prefix}-stripe-meta.{metaZone.Name}",
            manifest.ToJson(),
            cancellationToken: cancellationToken);

        return manifest;
    }

    private async Task<IReadOnlyList<ZonePublishInfo>> ResolveZoneInfosAsync(
        IReadOnlyList<string> zones,
        CancellationToken cancellationToken)
    {
        if (zones.Count == 0)
        {
            throw new InvalidOperationException("At least one zone is required.");
        }

        var zoneInfos = new List<ZonePublishInfo>();
        foreach (var zone in zones)
        {
            var zoneId = await cloudflareClient.GetZoneIdAsync(zone, cancellationToken);
            var capacity = await cloudflareClient.GetSafeZoneCapacityAsync(zoneId, cancellationToken);
            zoneInfos.Add(new ZonePublishInfo(zone, zoneId, capacity));
        }

        return zoneInfos;
    }

    private static IReadOnlyList<ZonePublishInfo> SelectActiveZones(
        IReadOnlyList<ZonePublishInfo> zoneInfos,
        int totalChunks)
    {
        var selected = new List<ZonePublishInfo>();
        var capacity = 0;
        foreach (var zoneInfo in zoneInfos)
        {
            selected.Add(zoneInfo);
            capacity += zoneInfo.Capacity;
            if (capacity >= totalChunks)
            {
                return selected;
            }
        }

        throw new InvalidOperationException(
            $"The provided zones can store {capacity:N0} chunks, but the file requires {totalChunks:N0}.");
    }
}

public sealed record PublishStripeRequest(
    string Prefix,
    string LogicalFileName,
    byte[] FileBytes,
    IReadOnlyList<string> Zones,
    bool Compress = true,
    bool Force = false);

internal sealed record ZonePublishInfo(string Name, string ZoneId, int Capacity);
