using System.Text.Json;

namespace DoomOverDns.Transport;

internal static class JsonOptions
{
    public static readonly JsonSerializerOptions Default = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = false
    };
}
