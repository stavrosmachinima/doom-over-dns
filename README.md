# DOOM Over DNS

![Demo](demo.svg)

At some point, a reasonable person asked "*DNS resolves names to IP addresses, what else can it do?*" The answer, apparently, is run DOOM.

DNS TXT records can hold arbitrary text. Cloudflare will serve them globally, for free, cached at the edge, to anyone who asks. They are not a file storage system. They were not designed to be a file storage system. Nobody at the IETF was thinking about them being used as a file storage system when they wrote RFC 1035. And yet here we are.

This repo now has three layers:

- `doom-over-dns` CLI: the primary cross-platform interface for `play` and `publish`
- `TXTRecords`: the original PowerShell/Cloudflare TXT publishing module
- `managed-doom`: the engine fork, with a retained Win32 backend for legacy Windows launches and a Linux runtime backend for the new CLI path

The WAD is still fetched into memory. The legacy Windows PowerShell path still keeps managed assemblies in memory. The Linux CLI path extracts runtime assets to a temp directory so native dependency resolution works correctly.

It was always DNS.

Read the full article [here](https://blog.rice.is/post/doom-over-dns/).

---

# Quick Start

## Supported Targets

- Windows: supported through both the new CLI and the legacy PowerShell scripts
- Linux (`linux-x64`): supported through the new CLI
- macOS: not supported in this repo

## Build

```bash
# Build the CLI
dotnet publish src/DoomOverDns.Cli/DoomOverDns.Cli.csproj -c Release -r linux-x64 -o publish/cli-linux

# Build managed-doom for Linux
dotnet publish managed-doom/ManagedDoom/ManagedDoom.csproj -c Release -r linux-x64 -o publish/managed-doom-linux

# Optional: build managed-doom for Windows-compatible legacy publishing
dotnet publish managed-doom/ManagedDoom/ManagedDoom.csproj -c Release -r win-x64 -o publish/managed-doom-win
```

## Publish

The CLI uploads one shared WAD stripe plus one or both platform-specific library bundles:

- Windows libs prefix: `doom-libs`
- Linux libs prefix: `doom-libs-linux`
- Shared WAD prefix: `doom-wad`

```bash
export CLOUDFLARE_API_TOKEN=your-token

./publish/cli-linux/doom-over-dns publish \
  --wad-path DOOM1.WAD \
  --zones example.com \
  --linux-publish-dir publish/managed-doom-linux \
  --windows-publish-dir publish/managed-doom-win
```

If you only care about Linux playback, omit `--windows-publish-dir`.

## Play

```bash
./publish/cli-linux/doom-over-dns play \
  --primary-zone example.com \
  -- --warp 1 3 -skill 4
```

On Linux, the CLI defaults to `doom-libs-linux`. On Windows, it defaults to `doom-libs`.

---

# CLI

## `doom-over-dns play`

```text
doom-over-dns play --primary-zone <zone>
  [--dns-server <ip>]
  [--wad-name <doom1|doom|doom2|plutonia|tnt>]
  [--wad-prefix <prefix>]
  [--libs-prefix <prefix>]
  [--] <managed-doom args...>
```

- `--primary-zone`: zone containing the `stripe-meta` record
- `--dns-server`: optional DNS resolver IP such as `1.1.1.1`
- `--wad-name`: WAD mode hint forwarded to `managed-doom`
- `--wad-prefix`: defaults to `doom-wad`
- `--libs-prefix`: defaults by platform (`doom-libs` on Windows, `doom-libs-linux` on Linux)
- arguments after `--`: passed directly to `managed-doom`

## `doom-over-dns publish`

```text
doom-over-dns publish --wad-path <file> --zones <zone...>
  [--windows-publish-dir <dir>]
  [--linux-publish-dir <dir>]
  [--wad-prefix <prefix>]
  [--windows-libs-prefix <prefix>]
  [--linux-libs-prefix <prefix>]
  [--force]
  [--api-token <token>]
```

- `--wad-path`: IWAD file to publish
- `--zones`: ordered Cloudflare zones used for striping
- `--windows-publish-dir`: uploads a legacy-compatible Windows libs bundle to `doom-libs`
- `--linux-publish-dir`: uploads a full Linux publish bundle to `doom-libs-linux`
- `--api-token`: optional; falls back to `CLOUDFLARE_API_TOKEN`
- `--force`: deletes existing matching prefixes before upload

# Legacy PowerShell Flow

The old PowerShell scripts remain available for backward-compatible Windows launches:

- [Start-DoomOverDNS.ps1](./Start-DoomOverDNS.ps1)
- [Publish-DoomOverDNS.ps1](./Publish-DoomOverDNS.ps1)
- [TXTRecords](./TXTRecords/README.md)

That path is still Windows-oriented and still defaults to the Windows libs prefix, `doom-libs`.

---

# DNS Layout

The stripe manifest format is intentionally preserved so the new CLI and the original PowerShell tooling can read the same TXT layout.

Shared WAD:

- `doom-wad-stripe-meta.<zone>`
- `doom-wad-<n>.<zone>`

Windows libs:

- `doom-libs-stripe-meta.<zone>`
- `doom-libs-<n>.<zone>`

Linux libs:

- `doom-libs-linux-stripe-meta.<zone>`
- `doom-libs-linux-<n>.<zone>`

The manifest keeps the same fields used by `TXTRecords`, including:

- `filename`
- `size`
- `sha256`
- `chunks`
- `zones`
- `zone_capacities`
- `chunks_per_zone`
- `compressed`

---

# managed-doom Fork

Upstream [managed-doom](https://github.com/sinshu/managed-doom) uses Native AOT and a different runtime boundary. This fork keeps the engine changes focused on Doom-over-DNS needs:

- stream-based WAD loading via `SilkProgram.RunFromStream`
- Windows Win32 backend retained for legacy script compatibility
- Linux window/input backend for the new CLI runtime
- audio still disabled via `NullSound` and `NullMusic`
- .NET 8 build target for the engine and tests

See [managed-doom/README.md](./managed-doom/README.md) for engine-specific notes.

---

# Components

[managed-doom](https://github.com/sinshu/managed-doom) | [Silk.NET](https://github.com/dotnet/Silk.NET) | [TrippyGL](https://github.com/SilkCommunity/TrippyGL) | DOOM1.WAD (id Software) | [Cloudflare DNS API](https://developers.cloudflare.com/api/)
