# Wigi-LLM — AGENTS.md (router / the map)

You are the generic agent. Reading this makes you the **wigi-llm** agent.
On entry: read this map → route to the area for the task → load ONLY that area's Inputs.

## What this is
A C# widget suite for the G.SKILL WigiDash touchscreen panel — turns the panel into a
hardware-level control + monitoring surface for local LLM infrastructure. .NET Framework
4.7.2, references `WigiDashWidgetFramework.dll`. Daily-driver is **LLMLauncherWidget**
(reads `buttons.json` at runtime); the other widgets are experimental. Flow: Panel →
Windows → WSL → `scripts/router-control.sh` → llama.cpp router API (:8081) → GPU.

## Areas (route by task — load Inputs, skip the rest)

| If the task is about… | Read (Inputs) | Skip |
|---|---|---|
| **LLM Launcher / buttons.json config** | `wigidash/src/LLMLauncherWidget/`, `wigidash/examples/buttons-starter.json`, `wigidash/examples/buttons-full-fleet.json` | experimental widgets, `wigidash/src/Shared/` (Launcher is self-contained) |
| **Experimental widgets** (model/router/brain dashboards, clipboard, etc.) | `wigidash/src/{LLMControlCenter,LLMBrainMonitor,LLMRouterStatus,LLMModelSelector,LLMStats,LLMStatus,ClipboardAgent,ContextMonitor,ControlPanel,IntegrationHealth,MCPPulse}Widget/`, plus `wigidash/src/Shared/GpuInfo.cs` (linked via `<Compile Include>`) | `LLMLauncherWidget/`, `scripts/` |
| **Shared C# helpers** | `wigidash/src/Shared/GpuInfo.cs` (VRAM auto-detect), `wigidash/src/Shared/WslPaths.cs` | `LLMLauncherWidget/` (does NOT use Shared) |
| **Router & VRAM scripts** | `scripts/router-control.sh`, `scripts/start-router.sh`, `scripts/kill-all-llm.sh`, `scripts/vram-utils.sh`, `scripts/gpu-vram-server.py` | `wigidash/src/` |
| **Model button icons** | `wigidash/icons/` (28 paired `icon_<name>_active.png` / `icon_<name>_off.png`) | source dirs, scripts |
| **Docs & screenshots** | `docs/wigidash-development-learnings.md`, `docs/screenshots/`, `docs/showcase-posts.md` (private, gitignored — absent in public clones) | source, scripts |

## Verbs
- `pickup`  → read `_pickup-handoff.md` §pickup, then route to the named area.
- `handoff` → read `_pickup-handoff.md` §handoff.

## Naming conventions (locate, don't grep)
- Widget directories end in `*Widget` under `wigidash/src/`; each has its own `.csproj`.
- Icons are paired: every `icon_<name>_active.png` has an `icon_<name>_off.png`.
- Example configs are `wigidash/examples/buttons-*.json` (the real per-user `buttons.json` is gitignored).
- Experimental widgets link `Shared/GpuInfo.cs` via `<Compile Include="..\Shared\GpuInfo.cs" Link="GpuInfo.cs" />`; LLMLauncherWidget does not.

## Fallback law
Task not on this map → ask which area, or stay here. Keep `buttons.json` examples valid JSON;
`router-control.sh` must stay standalone (curl/bash/jq only). Widgets need
`WigiDashWidgetFramework.dll` dropped next to the `.csproj` to build. No hardcoded
paths/IPs/usernames/VRAM in shared files — use `GpuInfo.cs`. Wrong project → `../AGENTS.md`.
