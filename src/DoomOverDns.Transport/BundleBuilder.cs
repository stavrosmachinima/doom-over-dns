using System.IO.Compression;

namespace DoomOverDns.Transport;

public static class BundleBuilder
{
    public static byte[] CreateWindowsLegacyBundle(string publishDirectory)
    {
        var root = new DirectoryInfo(publishDirectory);
        if (!root.Exists)
        {
            throw new DirectoryNotFoundException($"Publish directory '{publishDirectory}' was not found.");
        }

        var files = root
            .EnumerateFiles("*", SearchOption.TopDirectoryOnly)
            .Where(file => file.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase) ||
                           file.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
            .OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return CreateZip(files.Select(file => (file.FullName, file.Name)));
    }

    public static byte[] CreateLinuxBundle(string publishDirectory)
    {
        var root = new DirectoryInfo(publishDirectory);
        if (!root.Exists)
        {
            throw new DirectoryNotFoundException($"Publish directory '{publishDirectory}' was not found.");
        }

        var files = root
            .EnumerateFiles("*", SearchOption.AllDirectories)
            .OrderBy(file => file.FullName, StringComparer.OrdinalIgnoreCase)
            .Select(file =>
            {
                var relativePath = Path.GetRelativePath(root.FullName, file.FullName)
                    .Replace(Path.DirectorySeparatorChar, '/');
                return (file.FullName, relativePath);
            });

        return CreateZip(files);
    }

    public static BundleLayout DetectLayout(IEnumerable<string> entries)
    {
        var normalized = entries
            .Where(entry => !string.IsNullOrWhiteSpace(entry))
            .Select(entry => entry.Replace('\\', '/'))
            .ToArray();

        var hasNestedEntries = normalized.Any(entry => entry.Contains('/'));
        var hasDepsFile = normalized.Any(entry => entry.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase));
        var hasRuntimeConfig = normalized.Any(entry => entry.EndsWith(".runtimeconfig.json", StringComparison.OrdinalIgnoreCase));

        return hasNestedEntries || hasDepsFile || hasRuntimeConfig
            ? BundleLayout.FullPublishDirectory
            : BundleLayout.FlatManagedAssemblies;
    }

    private static byte[] CreateZip(IEnumerable<(string sourcePath, string entryPath)> files)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (sourcePath, entryPath) in files)
            {
                zip.CreateEntryFromFile(sourcePath, entryPath, CompressionLevel.SmallestSize);
            }
        }

        return output.ToArray();
    }
}
