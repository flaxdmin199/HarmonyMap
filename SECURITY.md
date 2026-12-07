# Security Policy

## Scope

HarmonyMap is a local, read-only static analysis tool. It reads assembly metadata with Mono.Cecil, does not execute scanned plugins, does not modify games or mods, and makes no network requests during a scan.

Because scans often run against untrusted third-party mod DLLs, the most relevant security concerns are:

- A crafted or malformed assembly causing a crash, hang or excessive resource use in the scanner.
- A path or report-generation issue that could write outside the intended output location.
- Any code path that could cause scanned assembly code to execute.

## Supported versions

The latest released version receives security fixes. Pre-1.0, only the most recent tag is supported.

## Reporting a vulnerability

Please do not open a public issue for a security vulnerability.

Instead, use GitHub's private vulnerability reporting:

1. Go to the repository's **Security** tab.
2. Choose **Report a vulnerability**.
3. Include steps to reproduce, affected version, and a sample assembly if one is needed to trigger the issue.

You can expect an initial response within a few days. Once a fix is available, it will be released and the report credited unless you prefer to stay anonymous.

## Safe handling of reports

Generated reports contain local file paths and assembly metadata. Review HTML and JSON output before sharing it publicly.
