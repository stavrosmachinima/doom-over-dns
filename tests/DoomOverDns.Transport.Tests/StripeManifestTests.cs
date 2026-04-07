using DoomOverDns.Transport;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DoomOverDns.Transport.Tests;

[TestClass]
public sealed class StripeManifestTests
{
    [TestMethod]
    public void ParseNormalizesLegacyChunksPerZoneMetadata()
    {
        const string json =
            """
            {"filename":"archive.bin","size":1024,"sha256":"abc123","chunks":6,"zones":["z1.com","z2.com"],"chunks_per_zone":4,"compressed":true}
            """;

        var manifest = StripeManifest.Parse(json);

        CollectionAssert.AreEqual(new[] { 4, 4 }, manifest.GetNormalizedZoneCapacities().ToArray());
        Assert.AreEqual("z1.com", manifest.GetZoneForChunk(0));
        Assert.AreEqual("z1.com", manifest.GetZoneForChunk(3));
        Assert.AreEqual("z2.com", manifest.GetZoneForChunk(4));
    }

    [TestMethod]
    public void ToJsonPreservesZoneCapacitiesField()
    {
        var manifest = new StripeManifest
        {
            Filename = "linux-libs.zip",
            Size = 4096,
            Sha256 = "deadbeef",
            Chunks = 10,
            Zones = new[] { "z1.com", "z2.com" },
            ZoneCapacities = new[] { 3400, 185 },
            ChunksPerZone = 3400,
            Compressed = true
        };

        var parsed = StripeManifest.Parse(manifest.ToJson());

        CollectionAssert.AreEqual(new[] { 3400, 185 }, parsed.GetNormalizedZoneCapacities().ToArray());
        Assert.IsTrue(parsed.Compressed);
    }

    [TestMethod]
    public void ChunkingRoundTripsCompressedPayloadAndHash()
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes("doom-over-dns");
        var encoded = StripeChunking.Encode(bytes, compress: true);
        var decoded = StripeChunking.Decode(encoded.Chunks, compressed: true);

        CollectionAssert.AreEqual(bytes, decoded);
        Assert.AreEqual(StripeChunking.ComputeSha256Hex(bytes), encoded.OriginalSha256);
    }
}
