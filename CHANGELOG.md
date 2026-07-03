# Changelog

All notable changes to Wigi-LLM are documented here. The format is based on
[Keep a Changelog](https://keepachangelog.com/), and this project uses semantic versioning.

## [2.2.0] - 2026-07-03

### Added
- **Real JSON parsing for `buttons.json`** — new dependency-free recursive-descent parser (`JsonConfig.cs`) replaces the launcher's regex-based parser, which truncated at the first `]` inside any value. The writer now escapes all strings, and saved configs round-trip every field (`router`, `serverPorts`, `radioGroup`, `pollHost` were previously dropped on save). Malformed configs fall back to defaults instead of half-parsing.
- **CI for repo invariants** — GitHub Actions validates example JSON, shellchecks the scripts, compiles `gpu-vram-server.py`, and enforces the paired-icon convention on every push/PR.
- **`WIGI_DEBUG` env var** — debug log files (`C:\temp\widget_debug.txt`, the launcher's detection log) are now opt-in; released widgets no longer write logs to disk continuously.

### Changed
- **Router and VRAM server bind loopback by default.** `start-router.sh` and `gpu-vram-server.py` listened on `0.0.0.0` with no auth; LAN exposure is now an explicit opt-in (`ROUTER_HOST=0.0.0.0` / `--bind 0.0.0.0`), documented in the README.
- Settings panel polls the router host/port configured in `buttons.json` (was hardcoded `127.0.0.1:8081`) with a 750 ms connect timeout instead of a blocking connect on the UI thread.
- README documents the `buttons.json` trust model: `scriptPath` runs verbatim via `cmd.exe /c` — treat the file like a startup script.

### Fixed
- **Launcher thread safety** — two dictionaries shared between the 30 FPS render thread and button-exec threads are now lock-guarded (concurrent resize could corrupt state or throw).
- **Process handle leak** — the launcher now disposes every `Process` it starts (one leaked handle per button press in a widget that runs for days).
- **Clipboard Agent couldn't build from a fresh clone** — its csproj referenced a nonexistent `icon.png` and a non-standard framework DLL path; both conform to the repo conventions now.
- Static thumbnail previews in Brain Monitor / Control Center no longer hardcode a 16 GB card; leftover SDK-template website URL in Clipboard Agent fixed.
- `GpuInfo` reuses a single `HttpClient` for remote VRAM polls instead of allocating one per request.

### Removed
- Dead `ProcessLauncher.cs` in the launcher (unreferenced; pointed at a script that doesn't exist).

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
