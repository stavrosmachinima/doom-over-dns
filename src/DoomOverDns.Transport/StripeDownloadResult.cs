namespace DoomOverDns.Transport;

public sealed record StripeDownloadResult(
    StripeManifest Manifest,
    byte[] Bytes,
    bool HashVerified);
