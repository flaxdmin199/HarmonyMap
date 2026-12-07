# Contributing to HarmonyMap

Thank you for improving HarmonyMap. Small, focused changes with a compiled fixture are the fastest to review and the least likely to produce false confidence in scan results.

Please follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Non-negotiable design rules

- **Static analysis only.** Never load or execute a scanned plugin assembly.
- **Offline scans.** Do not add network calls to the scan path.
- **Read-only inputs.** Never modify game files, plugin DLLs or their configuration.
- **Self-contained reports.** No CDN, remote font, image, script or stylesheet in generated HTML.
- **Evidence over guesses.** Every new detection needs a compiled fixture and an assertion.

## Development setup

Install the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0), then:

```bash
git clone https://github.com/flaxdmin199/HarmonyMap.git
cd HarmonyMap
dotnet restore HarmonyMap.slnx
dotnet build HarmonyMap.slnx -c Release
dotnet test HarmonyMap.slnx -c Release
dotnet format HarmonyMap.slnx --verify-no-changes
```

## Choose the right change

Good first contributions:

- A minimal fixture for a Harmony attribute shape not currently covered.
- A report accessibility or keyboard-navigation fix.
- A diagnostic with a concrete real-world trigger.
- Documentation corrections with verified commands.

Discuss first:

- JSON schema changes.
- New conflict severity rules.
- Support for another mod loader.
- Runtime inspection or anything that requires launching a game.
- New dependencies in the scanner or generated report.

## Workflow

1. Search existing issues and the [roadmap](ROADMAP.md).
2. Open an issue before a non-trivial change so the approach can be agreed.
3. Branch from `main` and keep the change focused.
4. Add or update fixtures and tests.
5. Run format, build and tests locally.
6. Update `CHANGELOG.md` under `Unreleased` for user-visible changes.
7. Open a pull request and include the evidence used to validate it.

## Adding a scanner detection

Fixtures are compiled assemblies, not mocked attribute strings:

- `tests/Fixtures/GameLib` — synthetic `Assembly-CSharp` targets.
- `tests/Fixtures/HarmonyLib` — Harmony and BepInEx attribute shapes read by Cecil.
- `tests/Fixtures/Example.ModA` and `Example.ModB` — synthetic plugins.
- `tests/HarmonyMap.Tests` — end-to-end assertions over the generated model.

Add the smallest patch declaration that proves the new shape. Assert both the intended match and any boundary case that could create a false positive.

## Public contracts

Treat `src/HarmonyMap.Core/Models.cs` and the JSON report as public automation contracts. Before changing them, explain:

- Why the existing model is insufficient.
- Whether consumers can continue reading old fields.
- How the change will be versioned before `1.0.0`.

## Commit and pull request style

Use short, present-tense commit subjects, for example:

- `Detect reverse patch targets`
- `Fix constructor overload grouping`
- `Improve report keyboard navigation`

Conventional Commit prefixes are welcome but not required. Pull requests should contain one logical change, a linked issue when applicable and proof that the result works.

## Security-sensitive findings

Do not open a public issue for a crafted assembly that triggers code execution, path traversal, denial of service or another vulnerability. Follow [SECURITY.md](SECURITY.md).
