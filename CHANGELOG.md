# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.2] - 2026-12-07

### Added

- GitHub Pages project site with a sanitised interactive example report generated from the test fixtures.
- Animated terminal demo (`docs/terminal-demo.gif`), project logo, redesigned hero and architecture artwork and a 1280x640 social preview card.
- Reproducible media generation scripts in `scripts/`.

### Changed

- Redesigned the generated HTML report: brand lockup, status card with severity breakdown, sticky search with match counter, `/` and `Esc` keyboard shortcuts, animated disclosure rows and a unified palette shared with the project site.
- Rebuilt the GitHub Pages landing page with sticky navigation and Open Graph metadata.
- Updated Spectre.Console and test infrastructure dependencies after cross-platform build, format and smoke-scan verification.
- Aligned package versions across the CLI and Core projects.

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

[Unreleased]: https://github.com/flaxdmin199/HarmonyMap/compare/v0.1.2...HEAD
[0.1.2]: https://github.com/flaxdmin199/HarmonyMap/compare/v0.1.1...v0.1.2
[0.1.1]: https://github.com/flaxdmin199/HarmonyMap/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/flaxdmin199/HarmonyMap/releases/tag/v0.1.0
