# Contributing to HarmonyMap

Thanks for your interest in improving HarmonyMap. This is a focused tool, so small, well-scoped contributions are the easiest to review and merge.

## Ground rules

- HarmonyMap performs **static analysis only**. It must never load or execute scanned plugin assemblies. Any change that would run mod code will be rejected.
- Scans must stay offline. Do not add network calls to the scan path.
- Keep the HTML report self-contained: no CDN links, remote fonts or external scripts.

## Getting started

Requirements: [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```bash
git clone https://github.com/flaxdmin199/HarmonyMap.git
cd HarmonyMap
dotnet restore HarmonyMap.slnx
dotnet build HarmonyMap.slnx -c Release
dotnet test HarmonyMap.slnx -c Release
```

## Making a change

1. Open an issue first for anything beyond a small fix, so we can agree on the approach.
2. Create a branch from `main`.
3. Add or update tests in `tests/HarmonyMap.Tests`. New scanner behaviour needs a fixture that proves it.
4. Keep the public report model (`src/HarmonyMap.Core/Models.cs`) stable where possible. The JSON report is a contract for automation; breaking changes need a changelog entry.
5. Run the full build and test suite locally before opening a pull request.
6. Update `CHANGELOG.md` under `Unreleased`.

## Adding a new detection

The test fixtures are compiled assemblies that mimic real mods:

- `tests/Fixtures/GameLib` is a fake `Assembly-CSharp` with methods to patch.
- `tests/Fixtures/HarmonyLib` provides attribute shapes read by Cecil.
- `tests/Fixtures/Example.ModA` and `Example.ModB` are sample mods.

To cover a new case, add the pattern to a fixture mod, then assert on the resulting report. This keeps detections honest: if a fixture does not produce the signal, the detection does not ship.

## Commit messages

Short, present-tense summaries are preferred, for example `Detect reverse patch targets` or `Fix overload merge for constructors`. Conventional Commit prefixes are welcome but not required.

## Code of conduct

Be respectful and constructive. Assume good faith, keep discussion on the technical merits, and help newcomers.
