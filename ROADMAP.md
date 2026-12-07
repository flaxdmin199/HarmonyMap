# HarmonyMap Roadmap

HarmonyMap is intentionally focused: make Harmony patch topology understandable before expanding into a general-purpose mod manager.

This roadmap describes direction, not a promise of dates. Priorities can change when real modpacks expose more valuable edge cases.

## Now — harden the static scanner

The next releases focus on making current results more complete and dependable.

- [ ] Validate against real BepInEx modpacks from several Unity games.
- [ ] Expand fixtures for nested types, generic targets and inherited patch classes.
- [ ] Improve diagnostics for obfuscated and partially resolvable assemblies.
- [ ] Add JSON schema versioning before `1.0.0`.
- [ ] Make conflict policy configurable instead of treating every shared target equally in CI.
- [ ] Publish the global tool package to NuGet.org.

## Next — improve investigation workflows

- [ ] Compare two reports to show patch topology changes after a game or modpack update.
- [ ] Export a graph representation for external visualisation tools.
- [ ] Add include/exclude filters for plugin folders and assembly names.
- [ ] Add baselines so accepted overlaps do not fail CI.
- [ ] Link diagnostics and conflict rules to concise remediation guidance.
- [ ] Improve report accessibility and keyboard navigation.

## Later — broaden loader and runtime coverage

- [ ] MelonLoader plugin metadata.
- [ ] Optional live runtime companion for dynamically selected targets.
- [ ] Harmony owner/order data captured from a running game.
- [ ] IL2CPP-oriented reporting where static metadata is available.
- [ ] Cross-platform desktop launcher for users who do not want a CLI.

## Non-goals

The following are deliberately outside the current scope:

- Installing, updating or deleting mods.
- Declaring two mods definitively compatible or incompatible.
- Executing untrusted plugin code during a static scan.
- Uploading assemblies or reports to a hosted analysis service.
- Replacing Harmony's own runtime patch inspection APIs.

## How to influence the roadmap

Open a [feature request](https://github.com/flaxdmin199/HarmonyMap/issues/new?template=feature_request.yml) with:

1. The concrete workflow that is currently painful.
2. A real example or minimal fixture when possible.
3. The output you need from HarmonyMap.
4. Whether the feature must work in static analysis, CI, or a live game process.

Reproducible real-world cases carry more weight than broad feature lists.
