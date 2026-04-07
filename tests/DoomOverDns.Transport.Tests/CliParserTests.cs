using DoomOverDns.Cli;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DoomOverDns.Transport.Tests;

[TestClass]
public sealed class CliParserTests
{
    [TestMethod]
    public void PlayCommandParsesKnownOptionsAndPassThroughArgs()
    {
        var command = CliParser.Parse(new[]
        {
            "play",
            "--primary-zone", "example.com",
            "--wad-prefix", "doom-wad",
            "--libs-prefix", "doom-libs-linux",
            "--dns-server", "1.1.1.1",
            "--",
            "-warp", "1", "3"
        });

        var play = command as PlayCommand;
        Assert.IsNotNull(play);
        Assert.AreEqual("example.com", play.PrimaryZone);
        Assert.AreEqual("doom-libs-linux", play.LibsPrefix);
        CollectionAssert.AreEqual(new[] { "-warp", "1", "3" }, play.DoomArgs.ToArray());
    }

    [TestMethod]
    public void PublishCommandRequiresAtLeastOnePlatformBundle()
    {
        Assert.Throws<InvalidOperationException>(() => CliParser.Parse(new[]
        {
            "publish",
            "--wad-path", "DOOM1.WAD",
            "--zones", "example.com"
        }));
    }

    [TestMethod]
    public void PublishCommandParsesBothPlatformBundles()
    {
        var command = CliParser.Parse(new[]
        {
            "publish",
            "--wad-path", "DOOM1.WAD",
            "--zones", "z1.com", "z2.com",
            "--windows-publish-dir", "out/win",
            "--linux-publish-dir", "out/linux",
            "--force"
        });

        var publish = command as PublishCommand;
        Assert.IsNotNull(publish);
        Assert.AreEqual("out/win", publish.WindowsPublishDir);
        Assert.AreEqual("out/linux", publish.LinuxPublishDir);
        CollectionAssert.AreEqual(new[] { "z1.com", "z2.com" }, publish.Zones.ToArray());
        Assert.IsTrue(publish.Force);
    }
}
