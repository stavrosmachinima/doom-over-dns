namespace DoomOverDns.Cli;

public abstract record CliCommand;

public sealed record PlayCommand(
    string PrimaryZone,
    string WadPrefix,
    string LibsPrefix,
    string WadName,
    string? DnsServer,
    IReadOnlyList<string> DoomArgs) : CliCommand;

public sealed record PublishCommand(
    string WadPath,
    IReadOnlyList<string> Zones,
    string? WindowsPublishDir,
    string? LinuxPublishDir,
    string WadPrefix,
    string WindowsLibsPrefix,
    string LinuxLibsPrefix,
    bool Force,
    string? ApiToken) : CliCommand;
