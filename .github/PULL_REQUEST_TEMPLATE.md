## What changed?

<!-- Explain the user-visible change in two or three sentences. Link the issue. -->

Closes #

## Why?

<!-- What real scan, report or contributor workflow does this improve? -->

## Evidence

<!-- Add tests, fixture output, screenshots or a before/after JSON fragment. -->

## Checklist

- [ ] `dotnet format HarmonyMap.slnx --verify-no-changes` passes
- [ ] `dotnet test HarmonyMap.slnx -c Release` passes
- [ ] New scanner behaviour is covered by a compiled fixture and a test
- [ ] Scanned assemblies are still never loaded or executed
- [ ] The scan path remains offline
- [ ] The HTML report remains self-contained
- [ ] Public JSON model changes are intentional and documented
- [ ] `CHANGELOG.md` is updated under `Unreleased`
