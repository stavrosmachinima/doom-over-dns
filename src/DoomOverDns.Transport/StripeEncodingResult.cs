namespace DoomOverDns.Transport;

public sealed record StripeEncodingResult(
    byte[] EncodedBytes,
    IReadOnlyList<string> Chunks,
    string OriginalSha256);
