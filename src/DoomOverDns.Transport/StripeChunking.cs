using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace DoomOverDns.Transport;

public static class StripeChunking
{
    public const int ChunkSize = 2000;

    public static StripeEncodingResult Encode(byte[] fileBytes, bool compress)
    {
        var payloadBytes = compress ? Compress(fileBytes) : fileBytes;
        var base64 = Convert.ToBase64String(payloadBytes);

        var chunks = new List<string>();
        for (var i = 0; i < base64.Length; i += ChunkSize)
        {
            var length = Math.Min(ChunkSize, base64.Length - i);
            chunks.Add(base64.Substring(i, length));
        }

        return new StripeEncodingResult(
            payloadBytes,
            chunks,
            ComputeSha256Hex(fileBytes));
    }

    public static byte[] Decode(IReadOnlyList<string> chunks, bool compressed)
    {
        var builder = new StringBuilder();
        foreach (var chunk in chunks)
        {
            builder.Append(chunk);
        }

        var rawBytes = Convert.FromBase64String(builder.ToString());
        return compressed ? Decompress(rawBytes) : rawBytes;
    }

    public static string ComputeSha256Hex(byte[] bytes)
    {
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static byte[] Compress(byte[] bytes)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gzip.Write(bytes, 0, bytes.Length);
        }

        return output.ToArray();
    }

    private static byte[] Decompress(byte[] bytes)
    {
        using var input = new MemoryStream(bytes, writable: false);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return output.ToArray();
    }
}
