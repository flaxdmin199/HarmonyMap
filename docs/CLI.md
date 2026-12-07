# HarmonyMap CLI Reference

`hmap` scans .NET plugin assemblies for Harmony patch metadata and writes a standalone HTML report with optional JSON.

## Synopsis

```text
hmap scan [options]
hmap scan <plugins-path> [options]
hmap --help
```

`scan` is optional in the current CLI; a positional plugin path is accepted. Using the explicit `scan` form is recommended for scripts.

## Options

| Option | Short | Value | Default | Description |
|---|---:|---|---|---|
| `--plugins` | `-p` | directory | current directory | Root plugin folder to scan |
| `--game` | `-g` | directory | none | Optional game `Managed` folder used for assembly resolution |
| `--html` | `-o` | file | `harmony-map.html` | Standalone HTML report path |
| `--json` | — | file | none | Optional machine-readable JSON report path |
| `--title` | — | text | `HarmonyMap report` | Title displayed in the HTML report |
| `--fail-on-conflict` | — | flag | off | Return exit code `2` when shared targets exist |
| `--no-recursive` | — | flag | off | Scan only DLLs directly under the plugin root |
| `--help` | `-h` | flag | — | Print help and exit |

## Exit codes

| Code | Meaning |
|---:|---|
| `0` | Scan completed and no enforced failure condition was met |
| `1` | Invalid arguments, missing input path or unexpected scan error |
| `2` | Scan completed and at least one conflict group was found while `--fail-on-conflict` was enabled |

## Examples

### Basic scan

```powershell
hmap scan --plugins "C:\Games\Game\BepInEx\plugins"
```

Creates `harmony-map.html` in the current directory.

### Scan with game assembly resolution

```powershell
hmap scan `
  --plugins "C:\Games\Game\BepInEx\plugins" `
  --game "C:\Games\Game\Game_Data\Managed" `
  --html ".\reports\patch-map.html" `
  --json ".\reports\patch-map.json" `
  --title "Production modpack"
```

### Scan only one directory level

```bash
./hmap scan --plugins ./BepInEx/plugins --no-recursive
```

### CI quality gate

```bash
hmap scan \
  --plugins ./package/plugins \
  --html ./artifacts/harmony-map.html \
  --json ./artifacts/harmony-map.json \
  --fail-on-conflict
```

A conflict returns `2`, allowing a script to distinguish a successful scan with findings from a scanner failure.

```bash
set +e
hmap scan --plugins ./plugins --fail-on-conflict
code=$?
set -e

if [ "$code" -eq 2 ]; then
  echo "Harmony overlap detected; inspect harmony-map.html"
elif [ "$code" -ne 0 ]; then
  echo "HarmonyMap failed"
  exit "$code"
fi
```

## Resolution behaviour

HarmonyMap resolves references from:

1. The directory containing the plugin currently being scanned.
2. The plugin root and its scanned subdirectories.
3. The optional folder supplied through `--game`.

The scanner can still recover useful attribute metadata when some references are unavailable. Resolution failures that affect output are written as diagnostics rather than stopping the whole scan where possible.

## Output and privacy

- HTML is standalone and contains its own CSS and JavaScript.
- JSON uses camelCase property names.
- Reports can include absolute local paths and assembly metadata.
- Scanned assemblies are never loaded or executed.
- The scan path performs no network requests.

Set `HMAP_DEBUG=1` to include a full exception in terminal output after an unexpected CLI failure.
