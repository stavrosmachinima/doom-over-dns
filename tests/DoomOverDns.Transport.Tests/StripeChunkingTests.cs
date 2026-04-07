using DoomOverDns.Transport;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DoomOverDns.Transport.Tests;

[TestClass]
public sealed class StripeChunkingTests
{
    [TestMethod]
    public void EncodeAndDecode_RoundTripsCompressedPayloads()
    {
        var originalBytes = System.Text.Encoding.UTF8.GetBytes(new string('a', 8192));

        var encoded = StripeChunking.Encode(originalBytes, compress: true);
        var decoded = StripeChunking.Decode(encoded.Chunks, compressed: true);

        CollectionAssert.AreEqual(originalBytes, decoded);
        Assert.AreEqual(StripeChunking.ComputeSha256Hex(originalBytes), encoded.OriginalSha256);
    }
}
