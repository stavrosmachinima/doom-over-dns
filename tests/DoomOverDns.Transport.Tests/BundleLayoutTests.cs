using DoomOverDns.Transport;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DoomOverDns.Transport.Tests;

[TestClass]
public sealed class BundleLayoutTests
{
    [TestMethod]
    public void DetectLayoutTreatsFlatAssembliesAsLegacyWindowsBundle()
    {
        var layout = BundleBuilder.DetectLayout(new[]
        {
            "managed-doom.dll",
            "Silk.NET.OpenGL.dll",
            "TrippyGL.dll"
        });

        Assert.AreEqual(BundleLayout.FlatManagedAssemblies, layout);
    }

    [TestMethod]
    public void DetectLayoutTreatsDepsAndNestedFilesAsFullPublishBundle()
    {
        var layout = BundleBuilder.DetectLayout(new[]
        {
            "managed-doom.dll",
            "managed-doom.deps.json",
            "runtimes/linux-x64/native/libglfw.so"
        });

        Assert.AreEqual(BundleLayout.FullPublishDirectory, layout);
    }
}
