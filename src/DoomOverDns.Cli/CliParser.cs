namespace DoomOverDns.Cli;

public static class CliParser
{
    public static CliCommand Parse(string[] args)
    {
        if (args.Length == 0)
        {
            throw new InvalidOperationException(UsageText);
        }

        return args[0] switch
        {
            "play" => ParsePlay(args[1..]),
            "publish" => ParsePublish(args[1..]),
            "--help" or "-h" or "help" => throw new InvalidOperationException(UsageText),
            _ => throw new InvalidOperationException($"Unknown command '{args[0]}'.\n{UsageText}")
        };
    }

    private static CliCommand ParsePlay(string[] args)
    {
        string? primaryZone = null;
        string wadPrefix = "doom-wad";
        string libsPrefix = OperatingSystem.IsWindows() ? "doom-libs" : "doom-libs-linux";
        string wadName = "doom1";
        string? dnsServer = null;
        var doomArgs = new List<string>();

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            if (arg == "--")
            {
                doomArgs.AddRange(args[(index + 1)..]);
                break;
            }

            switch (arg)
            {
                case "--primary-zone":
                    primaryZone = GetRequiredValue(args, ref index, arg);
                    break;
                case "--wad-prefix":
                    wadPrefix = GetRequiredValue(args, ref index, arg);
                    break;
                case "--libs-prefix":
                    libsPrefix = GetRequiredValue(args, ref index, arg);
                    break;
                case "--wad-name":
                    wadName = GetRequiredValue(args, ref index, arg);
                    break;
                case "--dns-server":
                    dnsServer = GetRequiredValue(args, ref index, arg);
                    break;
                default:
                    doomArgs.Add(arg);
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(primaryZone))
        {
            throw new InvalidOperationException("The play command requires --primary-zone.");
        }

        return new PlayCommand(primaryZone, wadPrefix, libsPrefix, wadName, dnsServer, doomArgs);
    }

    private static CliCommand ParsePublish(string[] args)
    {
        string? wadPath = null;
        string? windowsPublishDir = null;
        string? linuxPublishDir = null;
        string wadPrefix = "doom-wad";
        string windowsLibsPrefix = "doom-libs";
        string linuxLibsPrefix = "doom-libs-linux";
        bool force = false;
        string? apiToken = null;
        var zones = new List<string>();

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];
            switch (arg)
            {
                case "--wad-path":
                    wadPath = GetRequiredValue(args, ref index, arg);
                    break;
                case "--windows-publish-dir":
                    windowsPublishDir = GetRequiredValue(args, ref index, arg);
                    break;
                case "--linux-publish-dir":
                    linuxPublishDir = GetRequiredValue(args, ref index, arg);
                    break;
                case "--wad-prefix":
                    wadPrefix = GetRequiredValue(args, ref index, arg);
                    break;
                case "--windows-libs-prefix":
                    windowsLibsPrefix = GetRequiredValue(args, ref index, arg);
                    break;
                case "--linux-libs-prefix":
                    linuxLibsPrefix = GetRequiredValue(args, ref index, arg);
                    break;
                case "--api-token":
                    apiToken = GetRequiredValue(args, ref index, arg);
                    break;
                case "--force":
                    force = true;
                    break;
                case "--zones":
                    index++;
                    while (index < args.Length && !args[index].StartsWith("--", StringComparison.Ordinal))
                    {
                        zones.Add(args[index]);
                        index++;
                    }

                    index--;
                    break;
                default:
                    throw new InvalidOperationException($"Unknown publish argument '{arg}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(wadPath))
        {
            throw new InvalidOperationException("The publish command requires --wad-path.");
        }

        if (zones.Count == 0)
        {
            throw new InvalidOperationException("The publish command requires one or more --zones values.");
        }

        if (string.IsNullOrWhiteSpace(windowsPublishDir) && string.IsNullOrWhiteSpace(linuxPublishDir))
        {
            throw new InvalidOperationException(
                "The publish command requires --windows-publish-dir, --linux-publish-dir, or both.");
        }

        return new PublishCommand(
            wadPath,
            zones,
            windowsPublishDir,
            linuxPublishDir,
            wadPrefix,
            windowsLibsPrefix,
            linuxLibsPrefix,
            force,
            apiToken);
    }
    private static string GetRequiredValue(string[] args, ref int index, string optionName)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Option '{optionName}' requires a value.");
        }

        index++;
        return args[index];
    }

    private const string UsageText =
        """
        Usage:
          doom-over-dns play --primary-zone <zone> [--dns-server <ip>] [--wad-name <doom1|doom|doom2|plutonia|tnt>] [--wad-prefix <prefix>] [--libs-prefix <prefix>] [--] <managed-doom args...>
          doom-over-dns publish --wad-path <file> --zones <zone...> [--windows-publish-dir <dir>] [--linux-publish-dir <dir>] [--wad-prefix <prefix>] [--windows-libs-prefix <prefix>] [--linux-libs-prefix <prefix>] [--force] [--api-token <token>]
        """;
}
