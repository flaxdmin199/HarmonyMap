<div align="center">
  <img src="docs/hero.svg" alt="HarmonyMap — static Harmony patch analysis" width="100%" />

  <br /><br />

  [![CI](https://img.shields.io/github/actions/workflow/status/flaxdmin199/HarmonyMap/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/flaxdmin199/HarmonyMap/actions/workflows/ci.yml)
  [![Release](https://img.shields.io/github/v/release/flaxdmin199/HarmonyMap?display_name=tag&sort=semver&style=for-the-badge&color=a78bfa)](https://github.com/flaxdmin199/HarmonyMap/releases/latest)
  [![Downloads](https://img.shields.io/github/downloads/flaxdmin199/HarmonyMap/total?style=for-the-badge&color=5fb2ff)](https://github.com/flaxdmin199/HarmonyMap/releases)
  [![License](https://img.shields.io/github/license/flaxdmin199/HarmonyMap?style=for-the-badge&color=4fd58f)](LICENSE)
  [![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/9.0)

  <p><strong>A local, read-only map of every detectable Harmony patch in a BepInEx modpack.</strong></p>
  <p>Find shared targets, ordering gaps, IL-level collisions and dependency drift<br/>without starting the game or executing a single mod assembly.</p>

  [**Download**](https://github.com/flaxdmin199/HarmonyMap/releases/latest) &nbsp;·&nbsp; [**Quick start**](#quick-start) &nbsp;·&nbsp; [**Project site**](https://flaxdmin199.github.io/HarmonyMap/) &nbsp;·&nbsp; [**Live report**](https://flaxdmin199.github.io/HarmonyMap/demo.html) &nbsp;·&nbsp; [**Use in CI**](#use-in-ci) &nbsp;·&nbsp; [**Roadmap**](ROADMAP.md)

</div>

---

## Why HarmonyMap exists

Large Unity modpacks become opaque quickly. Fifty DLLs can patch hundreds of methods, and when behaviour changes the useful question is rarely "which mod logged an error?" but:

> **Which mods touch the same game method, in what order, and how risky is that overlap?**

HarmonyMap turns a `BepInEx/plugins` folder into a searchable patch topology.

<table>
<tr>
<td width="33%" valign="top">

**🔎 See the whole patch surface**

Prefixes, postfixes, transpilers, finalizers, IL manipulators and reverse patches are grouped by their actual target method.

</td>
<td width="33%" valign="top">

**⚠️ Triage collisions faster**

Conservative severity rules surface likely IL collisions first, separate from overlaps that are usually compatible but still worth knowing about.

</td>
<td width="33%" valign="top">

**🛡️ Scan untrusted mods safely**

Assemblies are inspected as metadata only. HarmonyMap never loads plugins, calls initialisers, modifies DLLs or contacts a server.

</td>
</tr>
</table>

<p align="center">
  <a href="https://flaxdmin199.github.io/HarmonyMap/demo.html">
    <img src="docs/terminal-demo.gif" alt="Animated HarmonyMap scan showing shared Harmony patch targets" width="94%" />
  </a>
</p>
<p align="center"><sub>Real CLI flow rendered from the deterministic test fixtures. <a href="docs/terminal-demo.png">View the static frame</a>.</sub></p>

---

## Quick start

### 1 — Download

Pick the right archive from [**Releases**](https://github.com/flaxdmin199/HarmonyMap/releases/latest):

| Platform | Asset | Requires .NET? |
|---|---|---|
| Windows x64 | `hmap-vX.Y.Z-win-x64.zip` | No — single self-contained EXE |
| Linux x64 | `hmap-vX.Y.Z-linux-x64.tar.gz` | No — single self-contained binary |
| Any OS | `HarmonyMap.Cli.X.Y.Z.nupkg` | Yes — install as `dotnet tool` |

Verify with the `SHA256SUMS.txt` included in every release.

### 2 — Scan a modpack

**Windows**

```powershell
.\hmap.exe scan `
  --plugins "C:\Games\YourGame\BepInEx\plugins" `
  --game    "C:\Games\YourGame\YourGame_Data\Managed" `
  --html    harmony-map.html `
  --json    harmony-map.json
```

**Linux**

```bash
./hmap scan \
  --plugins "$HOME/.steam/steam/steamapps/common/YourGame/BepInEx/plugins" \
  --game    "$HOME/.steam/steam/steamapps/common/YourGame/YourGame_Data/Managed" \
  --html    harmony-map.html \
  --json    harmony-map.json
```

> [!TIP]
> `--game` is optional. Pointing it at the game's `Managed` folder improves type and method resolution.

### 3 — Read the report

Open `harmony-map.html` in any modern browser. The report is a single standalone file with no CDN, remote font, script or network dependency — share it as an attachment.

---

## The report

<p align="center">
  <a href="https://flaxdmin199.github.io/HarmonyMap/demo.html">
    <img src="docs/report-screenshot.png" alt="HarmonyMap interactive HTML report" width="100%" />
  </a>
</p>

[**Open the interactive example report →**](https://flaxdmin199.github.io/HarmonyMap/demo.html) It is generated from the synthetic test fixtures and contains no real user or modpack data.

The HTML report is designed for modpack diagnosis, not just inventory:

- **Health summary** — assemblies, patch classes, methods, shared targets and diagnostics at a glance.
- **Live search** — filter across targets, mod names and patch kinds without reloading.
- **Conflict-first order** — critical groups listed before warnings and informational items.
- **Per-target context** — priority values and `before` / `after` constraints shown per patch.
- **Dependency inventory** — version drift across plugins surfaced as `HM010` diagnostics.
- **Portable** — single HTML file, works offline, no installation.

The JSON report contains the same model in stable camelCase for automation and custom tooling.

---

## What HarmonyMap detects

| Area | Current support |
|---|---|
| Harmony targets | Class-level and method-level `HarmonyPatch`, including split attributes |
| Patch kinds | Prefix · postfix · transpiler · finalizer · IL manipulator · reverse patch |
| Overloads | Argument type arrays, constructors and static constructors |
| Ordering metadata | `HarmonyPriority` · `HarmonyBefore` · `HarmonyAfter` |
| Mod identity | GUID, name and version from `BepInPlugin` |
| Runtime selectors | `TargetMethod()` / `TargetMethods()` marked as incomplete static targets |
| Dependency drift | Conflicting reference versions of the same dependency across plugins |

### Conflict severity

| Level | Meaning |
|---|---|
| **Critical** | Multiple mods rewrite a target at IL level (e.g. two transpilers on one method) |
| **Warning** | An IL patch overlaps another mod's patch, or multiple prefixes have no explicit ordering |
| **Info** | Multiple mods share a target in a pattern that is often compatible but worth knowing |

A shared target is evidence to investigate, not proof of a bug. Final compatibility requires testing.

---

## Use in CI

`--fail-on-conflict` returns exit code `2` when any shared target is found, making HarmonyMap a simple quality gate.

```yaml
- name: Scan Harmony patches
  run: >-
    hmap scan
    --plugins   ./package/plugins
    --html      ./artifacts/harmony-map.html
    --json      ./artifacts/harmony-map.json
    --fail-on-conflict

- name: Upload report
  uses: actions/upload-artifact@v7
  if: always()
  with:
    name: harmony-map
    path: ./artifacts/harmony-map.*
```

| Exit code | Meaning |
|---:|---|
| `0` | Scan completed; no enforced failure condition met |
| `1` | Invalid input, missing path or unexpected scan error |
| `2` | Scan completed; conflicts found with `--fail-on-conflict` |

---

## How it works

<p align="center">
  <img src="docs/architecture.svg" alt="HarmonyMap analysis pipeline diagram" width="100%" />
</p>

1. Enumerate plugin DLLs recursively under the given folder.
2. Open each assembly as metadata with [Mono.Cecil](https://github.com/jbevain/cecil). Plugin code is never executed.
3. Identify Harmony and BepInEx attributes by metadata name — no live Harmony installation required.
4. Normalise patch declarations into typed target keys and group by game method.
5. Apply conservative conflict heuristics and dependency drift checks.
6. Write a standalone HTML report and optional JSON locally.

---

## CLI reference

```text
hmap scan [options]

  -p, --plugins <path>    Plugin DLL folder. Defaults to the current directory.
  -g, --game <path>       Optional game Managed folder for assembly resolution.
  -o, --html <path>       HTML output. Default: harmony-map.html
      --json <path>       Optional JSON output.
      --title <text>      Report title shown in the HTML header.
      --fail-on-conflict  Exit with code 2 when shared targets are found.
      --no-recursive      Scan only the top-level plugin folder.
  -h, --help              Show help and exit.
```

---

## Privacy and safety

- **No execution.** Scanned assemblies are never loaded or invoked.
- **No mutation.** Game files, plugin DLLs and configuration stay untouched.
- **No network.** A scan makes no outbound connections of any kind.
- **No remote assets.** The HTML report is entirely self-contained.

Generated reports include local file paths and assembly metadata. Review them before sharing. Security issues should be reported through [SECURITY.md](SECURITY.md).

---

## Known limits

- Targets selected through arbitrary runtime code appear as `<runtime-target>` with diagnostic `HM020`.
- Dynamically generated patches and direct runtime patch API calls may not be visible.
- Obfuscated or malformed assemblies reduce report quality; unreadable files produce diagnostics rather than halting the whole scan.
- MelonLoader-specific metadata and live runtime patch state are planned, not in this release.

---

## Build from source

**Requirement:** [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

```bash
git clone https://github.com/flaxdmin199/HarmonyMap.git
cd HarmonyMap
dotnet restore HarmonyMap.slnx
dotnet build   HarmonyMap.slnx -c Release --no-restore
dotnet test    HarmonyMap.slnx -c Release --no-build
dotnet run --project src/HarmonyMap.Cli -- --help
```

The test suite compiles synthetic game and mod assemblies covering overloads, split attributes, priorities, ordering constraints, BepInEx metadata, constructors and runtime-selected targets.

Repository media is reproducible too: run `python scripts/render_demo.py` and `python scripts/render_social.py` with Pillow installed to regenerate the terminal animation and social preview.

<details>
<summary>Project layout</summary>

```text
src/HarmonyMap.Core/      Cecil scanner, report model, JSON and HTML writers
src/HarmonyMap.Cli/       hmap CLI and .NET tool package
tests/HarmonyMap.Tests/   integration test suite
tests/Fixtures/           synthetic Harmony, game and mod assemblies
docs/                     project site, live report, CLI reference and media
scripts/                  deterministic PNG, GIF and social-card renderers
```

</details>

---

## Project status

HarmonyMap is **pre-1.0.** The scan and report workflow is production-ready today; the JSON schema and heuristics may change between minor releases.

- Shipped changes — [CHANGELOG.md](CHANGELOG.md)
- Planned work — [ROADMAP.md](ROADMAP.md)
- Bug reports — [open an issue](https://github.com/flaxdmin199/HarmonyMap/issues/new?template=bug_report.yml)
- Feature requests — [open an issue](https://github.com/flaxdmin199/HarmonyMap/issues/new?template=feature_request.yml)

---

## Contributing

Focused fixes, real-world mod fixtures and detection improvements are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) first, keep all scans static and offline, and cover every new detection with a fixture.

---

## License

Released under the [MIT License](LICENSE).

<div align="center">
  <br />
  <sub>Built for the people who debug the modpack after "just one more mod."</sub>
</div>
