# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- Updated Spectre.Console and test infrastructure dependencies after cross-platform build, format and smoke-scan verification.

### Added

- Added a GitHub Pages landing page and a sanitised interactive example report generated from the test fixtures.

## [0.1.1] - 2026-12-07

### Changed

- Rebuilt the README as a visual landing page with product artwork, terminal preview, report showcase, architecture diagram and clearer installation paths.
- Added a complete CLI reference, roadmap, support guide, code of conduct and expanded contributor documentation.
- Added Dependabot, CODEOWNERS, issue forms, pull request checks and categorised release-note configuration.
- Updated GitHub Actions to current major versions and added formatting verification to CI.

## [0.1.0] - 2026-12-07

### Added

- Static Harmony patch scanner built on Mono.Cecil. Plugin assemblies are read as metadata and never executed.
- Detection of class-level and method-level `HarmonyPatch` attributes, including attributes split across several declarations.
- Patch kind resolution for prefix, postfix, transpiler, finalizer, IL manipulator and reverse patch, by attribute or by conventional method name.
- Target normalisation with argument types, constructors and static constructors, so overloads are not merged.
- Ordering metadata: `HarmonyPriority`, `HarmonyBefore` and `HarmonyAfter`.
- BepInEx plugin identity from `BepInPlugin` (GUID, name, version).
- Conflict grouping with critical, warning and info severities.
- Dependency drift detection across plugins (`HM010`).
- Diagnostics for unreadable files (`HM001`, `HM002`) and runtime-resolved targets (`HM020`).
- Standalone interactive HTML report with live filtering and no external assets.
- Stable camelCase JSON report for automation.
- `hmap` command-line application, also packable as a global .NET tool.
- `--fail-on-conflict` flag and exit code 2 for CI gating.
- Integration test suite with synthetic game, Harmony and mod assemblies.

[Unreleased]: https://github.com/flaxdmin199/HarmonyMap/compare/v0.1.1...HEAD
[0.1.1]: https://github.com/flaxdmin199/HarmonyMap/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/flaxdmin199/HarmonyMap/releases/tag/v0.1.0
