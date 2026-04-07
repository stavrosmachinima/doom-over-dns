using System.Reflection;
using System.Runtime.Loader;
using System.IO.Compression;
using DoomOverDns.Transport;

namespace DoomOverDns.Cli;

internal static class CliApplication
{
    public static async Task<int> RunAsync(CliCommand command)
    {
        switch (command)
        {
            case PlayCommand play:
                await RunPlayAsync(play);
                return 0;
            case PublishCommand publish:
                await RunPublishAsync(publish);
                return 0;
            default:
                throw new InvalidOperationException("Unsupported command.");
        }
    }

    private static async Task RunPlayAsync(PlayCommand command)
    {
        var dnsClient = new DnsTxtClient();
        var stripeReader = new StripeReader(dnsClient);
        var dnsServer = DnsTxtClient.TryParseServer(command.DnsServer);

        Console.WriteLine($"Fetching library bundle '{command.LibsPrefix}' from DNS...");
        var bundleResult = await stripeReader.DownloadAsync(command.LibsPrefix, command.PrimaryZone, dnsServer);
        if (!bundleResult.HashVerified)
        {
            Console.Error.WriteLine("Warning: the library bundle hash did not match the stripe manifest.");
        }

        Console.WriteLine($"Fetching WAD '{command.WadPrefix}' from DNS...");
        var wadResult = await stripeReader.DownloadAsync(command.WadPrefix, command.PrimaryZone, dnsServer);
        if (!wadResult.HashVerified)
        {
            Console.Error.WriteLine("Warning: the WAD hash did not match the stripe manifest.");
        }

        using var extractedBundle = ExtractBundle(bundleResult.Bytes);
        var loadContext = new BundleLoadContext(extractedBundle.MainAssemblyPath);

        try
        {
            var doomAssembly = loadContext.LoadFromAssemblyPath(extractedBundle.MainAssemblyPath);
            var silkProgramType = doomAssembly.GetType("ManagedDoom.Silk.SilkProgram")
                ?? throw new InvalidOperationException("ManagedDoom.Silk.SilkProgram was not found in the extracted bundle.");
            var runMethod = silkProgramType.GetMethod("RunFromStream", BindingFlags.Public | BindingFlags.Static)
                ?? throw new InvalidOperationException("SilkProgram.RunFromStream was not found.");

            using var wadStream = new MemoryStream(wadResult.Bytes, writable: false);
            try
            {
                runMethod.Invoke(null, new object?[] { wadStream, command.WadName, command.DoomArgs.ToArray() });
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                throw exception.InnerException;
            }
        }
        finally
        {
            loadContext.Unload();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    private static async Task RunPublishAsync(PublishCommand command)
    {
        var apiToken = command.ApiToken ?? Environment.GetEnvironmentVariable("CLOUDFLARE_API_TOKEN");
        if (string.IsNullOrWhiteSpace(apiToken))
        {
            throw new InvalidOperationException(
                "Publishing requires an API token. Pass --api-token or set CLOUDFLARE_API_TOKEN.");
        }

        using var cloudflareClient = new CloudflareClient(apiToken);
        var publisher = new StripePublisher(cloudflareClient);

        Console.WriteLine("Uploading shared WAD bundle...");
        var wadBytes = await File.ReadAllBytesAsync(command.WadPath);
        await publisher.PublishAsync(new PublishStripeRequest(
            command.WadPrefix,
            Path.GetFileName(command.WadPath),
            wadBytes,
            command.Zones,
            Compress: true,
            Force: command.Force));

        if (!string.IsNullOrWhiteSpace(command.WindowsPublishDir))
        {
            Console.WriteLine("Uploading Windows library bundle...");
            var windowsBundle = BundleBuilder.CreateWindowsLegacyBundle(command.WindowsPublishDir);
            await publisher.PublishAsync(new PublishStripeRequest(
                command.WindowsLibsPrefix,
                "windows-libs.zip",
                windowsBundle,
                command.Zones,
                Compress: true,
                Force: command.Force));
        }

        if (!string.IsNullOrWhiteSpace(command.LinuxPublishDir))
        {
            Console.WriteLine("Uploading Linux library bundle...");
            var linuxBundle = BundleBuilder.CreateLinuxBundle(command.LinuxPublishDir);
            await publisher.PublishAsync(new PublishStripeRequest(
                command.LinuxLibsPrefix,
                "linux-libs.zip",
                linuxBundle,
                command.Zones,
                Compress: true,
                Force: command.Force));
        }

        Console.WriteLine("All uploads complete.");
    }
    private static ExtractedBundle ExtractBundle(byte[] zipBytes)
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "doom-over-dns",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        using var input = new MemoryStream(zipBytes, writable: false);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);

        foreach (var entry in archive.Entries)
        {
            var destinationPath = Path.GetFullPath(Path.Combine(directory, entry.FullName));
            if (!destinationPath.StartsWith(Path.GetFullPath(directory), StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"The bundle entry '{entry.FullName}' escaped the extraction directory.");
            }

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }

            var destinationDirectory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrWhiteSpace(destinationDirectory))
            {
                Directory.CreateDirectory(destinationDirectory);
            }

            using var source = entry.Open();
            using var destination = File.Create(destinationPath);
            source.CopyTo(destination);
        }

        var mainAssemblyPath = Directory
            .EnumerateFiles(directory, "managed-doom.dll", SearchOption.AllDirectories)
            .OrderBy(path => path.Length)
            .FirstOrDefault();

        if (mainAssemblyPath is null)
        {
            throw new InvalidOperationException("The extracted bundle does not contain managed-doom.dll.");
        }

        return new ExtractedBundle(directory, mainAssemblyPath);
    }
}

internal sealed class ExtractedBundle : IDisposable
{
    public ExtractedBundle(string directoryPath, string mainAssemblyPath)
    {
        DirectoryPath = directoryPath;
        MainAssemblyPath = mainAssemblyPath;
    }

    public string DirectoryPath { get; }

    public string MainAssemblyPath { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(DirectoryPath, recursive: true);
        }
        catch
        {
        }
    }
}

internal sealed class BundleLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver resolver;
    private readonly string baseDirectory;

    public BundleLoadContext(string mainAssemblyPath)
        : base(isCollectible: true)
    {
        resolver = new AssemblyDependencyResolver(mainAssemblyPath);
        baseDirectory = Path.GetDirectoryName(mainAssemblyPath)
            ?? throw new InvalidOperationException("The bundle path does not have a base directory.");
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var resolvedPath = resolver.ResolveAssemblyToPath(assemblyName);
        if (resolvedPath is not null)
        {
            return LoadFromAssemblyPath(resolvedPath);
        }

        var localCandidate = Path.Combine(baseDirectory, $"{assemblyName.Name}.dll");
        return File.Exists(localCandidate) ? LoadFromAssemblyPath(localCandidate) : null;
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        var resolvedPath = resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        if (resolvedPath is not null)
        {
            return LoadUnmanagedDllFromPath(resolvedPath);
        }

        foreach (var candidate in GetLocalUnmanagedCandidates(unmanagedDllName))
        {
            if (File.Exists(candidate))
            {
                return LoadUnmanagedDllFromPath(candidate);
            }
        }

        return IntPtr.Zero;
    }

    private IEnumerable<string> GetLocalUnmanagedCandidates(string unmanagedDllName)
    {
        yield return Path.Combine(baseDirectory, unmanagedDllName);

        if (OperatingSystem.IsWindows())
        {
            yield return Path.Combine(baseDirectory, $"{unmanagedDllName}.dll");
        }
        else if (OperatingSystem.IsLinux())
        {
            yield return Path.Combine(baseDirectory, $"{unmanagedDllName}.so");
            yield return Path.Combine(baseDirectory, $"lib{unmanagedDllName}.so");
        }
        else if (OperatingSystem.IsMacOS())
        {
            yield return Path.Combine(baseDirectory, $"{unmanagedDllName}.dylib");
            yield return Path.Combine(baseDirectory, $"lib{unmanagedDllName}.dylib");
        }
    }
}
