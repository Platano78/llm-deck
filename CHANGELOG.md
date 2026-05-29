# Changelog

All notable changes to Wigi-LLM are documented here. The format is based on
[Keep a Changelog](https://keepachangelog.com/), and this project uses semantic versioning.

## [2.1.0] - 2026-05-29

### Added
- **Router scripts now ship with the repo** — `scripts/start-router.sh`, `scripts/kill-all-llm.sh`, and `scripts/vram-utils.sh`. These are the helpers `router-control.sh` sources and calls; it no longer depends on files outside the repo.
- **Every widget has a `build.bat` and `deploy.bat`.** Builds are edition-agnostic — they locate Visual Studio / Build Tools via `vswhere` (Community/Professional/Enterprise/Preview/Build Tools) and verify the .NET Framework 4.7.2 targeting pack up front, pointing to the Developer Pack download if it's missing instead of failing with a cryptic error. `deploy.bat` copies `Newtonsoft.Json.dll` for the widgets that need it at runtime.
- **LLM Launcher is now configurable without recompiling** — optional top-level `router` `{host, port}` and `serverPorts[]` keys in `buttons.json` let you point at a router on a non-default host/port. Defaults preserve existing behavior.
- **Screenshot gallery** in the README, including a hero shot of the LLM Launcher running on the panel.

### Changed
- README rewritten for public use: complete "build a widget yourself" requirements (Visual Studio / Build Tools + .NET Framework 4.7.2 Developer Pack download links, the `WigiDashWidgetFramework.dll` SDK requirement and where to get it), every widget defined with its source folder, a `buttons.json` config reference, and an explicit note that the modern `dotnet` CLI cannot build these classic .NET Framework projects.

### Fixed
- Example configs and the launcher's in-code default referenced scripts/subcommands that didn't exist; both now match the shipped scripts.
- Context Monitor and Control Panel shared a placeholder assembly GUID — each now has a unique one.

### Removed
- Internal planning docs not relevant to the public project (Agent War Room / Kaiju Arena PRDs, inference-fingerprint plan).

### Security
- Scrubbed personal data from the repo: private IPs, usernames, home paths, and setup-specific ports; redacted a private IP and domain out of a widget screenshot.

## [2.0.0] - 2026-05-19

- Widget Suite + MCP/Claude Integration.

## [1.0.0]

- Wigi-LLM: Physical Control Panel for Local LLM Fleets (initial public release).
