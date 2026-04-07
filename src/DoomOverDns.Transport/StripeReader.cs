using System.Net;

namespace DoomOverDns.Transport;

public sealed class StripeReader
{
    private readonly DnsTxtClient dnsTxtClient;

    public StripeReader(DnsTxtClient dnsTxtClient)
    {
        this.dnsTxtClient = dnsTxtClient;
    }

    public async Task<StripeManifest> GetManifestAsync(
        string prefix,
        string primaryZone,
        IPAddress? dnsServer = null,
        CancellationToken cancellationToken = default)
    {
        var rawJson = await dnsTxtClient.ResolveTxtAsync(
            $"{prefix}-stripe-meta.{primaryZone}",
            dnsServer,
            cancellationToken);

        return StripeManifest.Parse(rawJson);
    }

    public async Task<StripeDownloadResult> DownloadAsync(
        string prefix,
        string primaryZone,
        IPAddress? dnsServer = null,
        CancellationToken cancellationToken = default)
    {
        var manifest = await GetManifestAsync(prefix, primaryZone, dnsServer, cancellationToken);
        var chunks = new List<string>(manifest.Chunks);

        for (var chunkIndex = 0; chunkIndex < manifest.Chunks; chunkIndex++)
        {
            var zone = manifest.GetZoneForChunk(chunkIndex);
            var chunk = await dnsTxtClient.ResolveTxtAsync(
                $"{prefix}-{chunkIndex}.{zone}",
                dnsServer,
                cancellationToken);
            chunks.Add(chunk);
        }

        var bytes = StripeChunking.Decode(chunks, manifest.Compressed);
        var actualHash = StripeChunking.ComputeSha256Hex(bytes);
        var hashVerified = string.Equals(actualHash, manifest.Sha256, StringComparison.OrdinalIgnoreCase);
        return new StripeDownloadResult(manifest, bytes, hashVerified);
    }
}
