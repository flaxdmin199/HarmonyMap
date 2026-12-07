<div align="center">

# HarmonyMap

### See every Harmony patch. Find the collision before it finds you.

[![CI](https://github.com/flaxdmin199/HarmonyMap/actions/workflows/ci.yml/badge.svg)](https://github.com/flaxdmin199/HarmonyMap/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/flaxdmin199/HarmonyMap?display_name=tag&sort=semver)](https://github.com/flaxdmin199/HarmonyMap/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-4fd58f.svg)](LICENSE)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-5C2D91.svg)](https://dotnet.microsoft.com/)

**A static Harmony patch map and conflict detector for BepInEx and Unity modpacks.**

[Quick start](#quick-start) · [How it works](#how-it-works) · [CI usage](#use-in-ci) · [Limitations](#limitations)

</div>

![HarmonyMap HTML report showing a shared method patched by two example mods](docs/report-screenshot.png)

## Why HarmonyMap?

A heavily modded Unity game can have dozens of DLLs patching the same game methods. When the game starts crashing or behaviour changes, a log tells you *what failed*, but rarely gives you the complete patch topology.

HarmonyMap scans plugin assemblies **without executing them** and answers:

- Which mods patch each game method?
- Is the patch a prefix, postfix, transpiler, finalizer, IL manipulator or reverse patch?
- Which shared targets deserve attention first?
- What priorities and `before` / `after` constraints control ordering?
- Do plugins reference conflicting versions of the same dependency?

The result is a searchable, standalone HTML report plus optional machine-readable JSON.

## Quick start

### Download a release

Download the archive for your platform from [Releases](https://github.com/flaxdmin199/HarmonyMap/releases), extract it, then run:

```powershell
# Windows
.\hmap.exe scan `
  --plugins "C:\Games\YourGame\BepInEx\plugins" `
  --game "C:\Games\YourGame\YourGame_Data\Managed" `
  --html harmony-map.html `
  --json harmony-map.json
```

```bash
# Linux
./hmap scan \
  --plugins "$HOME/.steam/steam/steamapps/common/YourGame/BepInEx/plugins" \
  --game "$HOME/.steam/steam/steamapps/common/YourGame/YourGame_Data/Managed" \
  --html harmony-map.html \
  --json harmony-map.json
```

Open `harmony-map.html` in any modern browser. The report has no CDN, font or JavaScript dependencies and can be shared as one file.

### Install as a .NET tool

Until a package is published to NuGet, build and install it from this repository:

```bash
dotnet pack src/HarmonyMap.Cli/HarmonyMap.Cli.csproj -c Release -o artifacts
dotnet tool install --global --add-source artifacts HarmonyMap.Cli
hmap --help
```

## What it detects

| Area | Detection |
|---|---|
| Harmony targets | Class-level and method-level `HarmonyPatch` attributes, including split attributes |
| Patch kinds | Prefix, postfix, transpiler, finalizer, IL manipulator and reverse patch |
| Overloads | Argument type arrays and constructor / static constructor targets |
| Ordering | `HarmonyPriority`, `HarmonyBefore` and `HarmonyAfter` |
| Mod identity | BepInEx GUID, name and version from `BepInPlugin` |
| Runtime targets | `TargetMethod()` / `TargetMethods()` marked as incomplete static targets |
| Dependency drift | Different referenced versions of the same dependency across plugins |
| Reports | Interactive standalone HTML and stable camelCase JSON |

### Conflict severity

HarmonyMap is a **triage tool**, not a proof that two mods are incompatible.

- **Critical:** multiple mods rewrite the same target at IL level.
- **Warning:** an IL patch shares a target with another mod, or multiple prefixes have no explicit ordering.
- **Info:** multiple mods patch the same target in a pattern that is often safe but still worth knowing about.

## CLI reference

```text
hmap scan [options]

-p, --plugins <path>   Folder containing plugin DLLs. Defaults to the current directory.
-g, --game <path>      Optional game Managed folder used for assembly resolution.
-o, --html <path>      HTML output. Default: harmony-map.html
    --json <path>      Optional JSON output.
    --title <text>     HTML report title.
    --fail-on-conflict Exit code 2 when shared targets are found.
    --no-recursive     Scan only the top-level plugin folder.
-h, --help             Show help.
```

Exit codes:

| Code | Meaning |
|---:|---|
| `0` | Scan completed; no enforced failure condition |
| `1` | Invalid arguments, missing path or unexpected scan error |
| `2` | Scan completed and conflicts were found with `--fail-on-conflict` |

## Use in CI

The JSON report can be retained as a build artifact, while `--fail-on-conflict` acts as a simple quality gate:

```yaml
- name: Scan Harmony patches
  run: >-
    hmap scan
    --plugins ./package/plugins
    --html ./artifacts/harmony-map.html
    --json ./artifacts/harmony-map.json
    --fail-on-conflict
```

For an existing modpack, first review and baseline known shared targets. A non-zero exit on *every* shared target is intentionally strict and may not fit a pack with accepted overlaps.

## How it works

1. Enumerates plugin DLLs under the selected folder.
2. Opens metadata with [Mono.Cecil](https://github.com/jbevain/cecil). Assemblies are not loaded into the runtime and plugin code is not called.
3. Reads Harmony and BepInEx custom attributes by metadata name, so Harmony does not need to be installed beside the CLI.
4. Normalises patch targets and groups patches by game method.
5. Applies conservative conflict heuristics and dependency checks.
6. Writes reports locally.

## Privacy and safety

HarmonyMap performs local, read-only static analysis:

- It does not execute mod initialisers or patch methods.
- It does not modify the game, mod DLLs or configuration.
- It makes no network requests during a scan.
- The HTML report is self-contained.

Reports include local file paths and assembly metadata. Review them before posting publicly.

## Limitations

- Targets selected entirely inside arbitrary runtime code cannot be resolved statically. HarmonyMap records these as `<runtime-target>` and emits `HM020`.
- Dynamically generated patches and manual calls to patching APIs may not appear.
- Obfuscated or malformed assemblies can reduce report quality; unreadable DLLs are reported as diagnostics rather than aborting the full scan.
- Current analysis focuses on attribute-driven Harmony / HarmonyX patterns used by BepInEx plugins. MelonLoader-specific metadata and live runtime patch state are planned, not claimed today.
- A shared target is not automatically a bug. Final compatibility still requires testing the modpack.

## Build from source

Requirements: [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```bash
git clone https://github.com/flaxdmin199/HarmonyMap.git
cd HarmonyMap
dotnet restore HarmonyMap.slnx
dotnet build HarmonyMap.slnx -c Release --no-restore
dotnet test HarmonyMap.slnx -c Release --no-build
dotnet run --project src/HarmonyMap.Cli -- --help
```

The test suite compiles synthetic game and mod assemblies that cover overloads, split attributes, priorities, ordering, BepInEx metadata and runtime-selected targets.

## Project layout

```text
src/HarmonyMap.Core/       Cecil scanner, report model, JSON and HTML renderers
src/HarmonyMap.Cli/        hmap command-line application and .NET tool package
tests/HarmonyMap.Tests/    integration tests
tests/Fixtures/            synthetic Harmony, game and mod assemblies
docs/                      repository media
```

## Contributing

Bug reports and focused pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) before changing scanner behaviour. For security-sensitive reports, follow [SECURITY.md](SECURITY.md).

## License

HarmonyMap is released under the [MIT License](LICENSE).
