# Wigi-LLM

A physical control surface for local LLM infrastructure, built on the G.SKILL WigiDash touchscreen panel.

The core of this project is **LLM Launcher** — a `buttons.json` config that turns the WigiDash into a one-touch model switcher for your llama.cpp router. No build step, no .NET, just JSON. It's what I use every day.

The repo also includes a suite of experimental C# widgets (model dashboards, brain monitors, a clipboard agent) that go further into custom UI territory. They work, but they're not as battle-tested as the launcher and I rarely reach for them. Treat them as reference implementations or starting points.

---

## Table of Contents

- [LLM Launcher (the main event)](#llm-launcher-the-main-event)
- [Scripts](#scripts)
- [Architecture](#architecture)
- [Prerequisites](#prerequisites)
- [Quick Start](#quick-start)
- [Configuration Reference](#configuration-reference)
- [Experimental: C# Widgets](#experimental-c-widgets)
- [Project Structure](#project-structure)
- [License](#license)

---

## LLM Launcher (the main event)

![LLM Launcher on the WigiDash panel](docs/screenshots/llmlauncher.png)

*The launcher on the panel: a tap-to-switch grid of model buttons. Active models glow (Router ON, OmniCoder); the top bar shows the live loaded model, and a dedicated KILL button flushes VRAM.*

**Type:** C# WigiDash widget driven by a `buttons.json` config.

Architecturally a hybrid: a compiled C# widget DLL handles rendering, polling, and click dispatch; a JSON config file drives what each button does. End users typically only edit the JSON — the DLL stays as-is.

- **One-touch model switching** — tap a button, the model loads
- **Radio group behavior** — loading one model auto-unloads others in the same group, preventing VRAM overflow
- **Health polling** — buttons show active/inactive icons based on real-time `/health` checks
- **Remote monitoring** — poll models running on other machines across your network
- **Kill switch** — dedicated button to unload everything and flush VRAM

**Source:** `wigidash/src/LLMLauncherWidget/` — ~2,400 lines of C# / XAML. Build with `build.bat`, deploy with `deploy.bat`.

**Config examples:**

| File | Description |
|------|-------------|
| `wigidash/examples/buttons-starter.json` | Minimal: kill switch, router toggle, two model slots |
| `wigidash/examples/buttons-full-fleet.json` | Full fleet: kill, router, remote monitors, multiple model presets |

---

## Scripts

### router-control.sh

Core bash script that interfaces with the llama.cpp router API. This is what the WigiDash buttons execute via `wsl --exec`.

| Command | Description |
|---------|-------------|
| `list` | List all available model presets in the router |
| `load <preset>` | Load a model with progress spinner and VRAM tracking |
| `unload <preset>` | Unload a model and verify VRAM release |
| `switch <preset>` | Unload all loaded models, then load the new one (the main command) |
| `status` | Show loaded models with VRAM estimates |

**Features:**
- VRAM-aware switching — checks free VRAM before loading, auto-unloads if needed
- Auto-starts the router if it isn't running
- Drops page cache before model loads to prevent system stalls
- Color-coded terminal output

```bash
# From WSL
./scripts/router-control.sh switch my-model
./scripts/router-control.sh status
./scripts/router-control.sh list
```

> `router-control.sh` sources `vram-utils.sh` from the same directory — keep the two together. It also calls `start-router.sh` to auto-start the router. All three ship in `scripts/`.

### start-router.sh

Manages the llama.cpp router server lifecycle. This is what the WigiDash **Router ON** button runs (`start-router.sh start`), and what `router-control.sh` calls to auto-start the router.

| Command | Description |
|---------|-------------|
| `start` | Launch the router server in the background and wait for `/health` |
| `stop` | Graceful shutdown, force-kill fallback |
| `restart` | Stop, then start |
| `status` | Show PID, health, and loaded models |
| `logs` | Follow the server log (`tail -f`) |

It expects a `llama-server` binary and a models-preset config. Point it at yours with environment variables instead of editing the script:

| Env var | Default | What it sets |
|---|---|---|
| `LLAMA_SERVER_BIN` | `./build/bin/llama-server` | Path to the `llama-server` binary |
| `ROUTER_CONFIG` | `./router-config.ini` | Path to your `--models-preset` config |
| `ROUTER_PORT` | `8081` | Port the router listens on |
| `ROUTER_HOST` | `127.0.0.1` | Interface the router binds. Loopback by default — the panel reaches it via WSL exec, and the router API has no auth. Set `0.0.0.0` to expose it to your LAN deliberately |

> `router-config.ini` is your own llama.cpp models-preset file (which presets exist, their model paths, GPU layers, etc.) — it's per-user and not bundled in this repo, exactly like `buttons.json`.

### kill-all-llm.sh

The **KILL** button's script. Stops the router gracefully via `start-router.sh stop`, force-kills any stray `llama-server` processes, and verifies the router port (`8081`) is released — flushing VRAM in one tap.

### gpu-vram-server.py

Lightweight Python HTTP server for exposing GPU VRAM on remote machines. Used by the experimental widgets for cross-network VRAM monitoring.

```bash
python3 scripts/gpu-vram-server.py                # loopback only, port 8089
python3 scripts/gpu-vram-server.py --bind 0.0.0.0 # expose to the LAN — required for
                                                  # remote monitoring; no auth, opt in
python3 scripts/gpu-vram-server.py --port 9090
```

| Route | Response |
|-------|----------|
| `GET /gpu` | `{"vram_used_mb": 15719, "vram_total_mb": 16303}` |
| `GET /health` | `{"status": "ok"}` |

No dependencies beyond Python 3 stdlib and `nvidia-smi` on PATH.

---

## Architecture

```
[ WigiDash Panel ]
        |
        v
[ Windows Host ]
        |
        v  (wsl --exec)
[ WSL2 / Linux ]
        |
        v
[ llama.cpp Router API ]   (localhost:8081)
        |
        v
[ GPU ]

Remote monitoring (optional):
  Widget --HTTP--> REMOTE_IP:8089/gpu       (VRAM via gpu-vram-server.py)
  Widget --HTTP--> REMOTE_IP:PORT/health    (model health status)
```

The WigiDash runs on Windows. Model management scripts live in WSL2. The `wsl --exec` bridge connects the two. For remote machines, widgets query HTTP endpoints directly — no WSL needed for monitoring, only for control actions.

---

## Prerequisites

- **G.SKILL WigiDash** + WigiDash Manager software
- **Windows 10/11** with WSL2 installed
- **NVIDIA GPU** with `nvidia-smi` available
- **llama.cpp** running in router mode — or any OpenAI-compatible local LLM server
- **jq** in WSL (`sudo apt-get install jq`) — required by `router-control.sh`
- **Visual Studio 2022 / MSBuild + .NET Framework 4.7.2** — for building any C# widget. This is *classic* .NET; the modern `dotnet` CLI can't build it (see [Building](#building))
- **`WigiDashWidgetFramework.dll`** — the WigiDash SDK assembly every widget links against. It's not redistributed in this repo; copy it from your WigiDash Manager install next to each widget's `.csproj`. (Context Monitor and Control Panel also need `Newtonsoft.Json.dll`.)

---

## Quick Start

1. Install WigiDash Manager
2. Build the LLM Launcher widget (see [Building a widget yourself](#building-a-widget-yourself) for full requirements):
   ```bash
   cd wigidash/src/LLMLauncherWidget
   # First: copy WigiDashWidgetFramework.dll from your WigiDash Manager install into this folder
   build.bat
   deploy.bat
   ```
   The widget uses GUID `B8C9D0E1-F2A3-4567-8901-BCDEF1234567` and deploys to:
   ```
   %APPDATA%\G.SKILL\WigiDashManager\Widgets\B8C9D0E1-F2A3-4567-8901-BCDEF1234567\
   ```
3. Copy `wigidash/examples/buttons-starter.json` to that same folder as `buttons.json`
4. Copy the `wigidash/icons/` directory contents to that folder too
5. Edit `buttons.json` — update every `scriptPath` to point to your WSL path:
   ```json
   "scriptPath": "wsl --exec /home/YOUR_USER/wigi-llm/scripts/router-control.sh switch model-name"
   ```
6. For remote machine monitoring, set `pollHost` to the remote machine IP:
   ```json
   "pollHost": "REMOTE_IP"
   ```
7. Restart WigiDash Manager to load the widget

---

## Configuration Reference

### buttons.json

> **Trust model:** every `scriptPath` in `buttons.json` is executed verbatim via `cmd.exe /c` when its button is tapped. Whoever can write this file can run arbitrary commands as the user hosting the WigiDash panel — treat it like a startup script, not like data.

```json
{
  "version": 2,
  "layout": {
    "type": "dynamic",
    "maxColumns": 4,
    "buttonSpacing": 8,
    "buttonPadding": 4
  },
  "router": {
    "host": "127.0.0.1",
    "port": 8081
  },
  "serverPorts": [8081],
  "buttons": [
    {
      "id": "model-a",
      "displayName": "Model A",
      "scriptPath": "wsl --exec /home/YOUR_USER/wigi-llm/scripts/router-control.sh switch model-a",
      "port": 8081,
      "expectedModel": "model-a",
      "serverType": "LlamaCpp",
      "radioGroup": 1,
      "icons": {
        "active": "icon_model_a_active.png",
        "inactive": "icon_model_a_off.png"
      }
    }
  ]
}
```

**Top-level keys** (all optional — omit them and the defaults below apply, so existing configs keep working):

| Key | Default | Description |
|-----|---------|-------------|
| `router.host` | `127.0.0.1` | Host the launcher queries for router status (`/models`, `/metrics`) |
| `router.port` | `8081` | Port for that router status query |
| `serverPorts` | `[8081]` | Local ports the **KILL** button scans to decide whether any LLM server is still alive. List every port one of your start buttons can leave a server on. |

**Per-button fields:**

| Field | Description |
|-------|-------------|
| `id` | Unique button identifier |
| `displayName` | Label shown on the WigiDash |
| `scriptPath` | Command executed on tap. Use `wsl --exec` to bridge to WSL2 scripts |
| `stopScriptPath` | Optional. If set, the button toggles: `scriptPath` runs when stopped, `stopScriptPath` when running (e.g. `docker start`/`docker stop`) |
| `port` | Port to poll for health checks. Set to `-1` for non-pollable buttons (like kill) |
| `pollHost` | IP for remote health polling. Omit for localhost |
| `expectedModel` | Model name to match against the router's loaded model |
| `serverType` | `"LlamaCpp"` for router API, `"Generic"` for plain HTTP 200 checks, `"Kill"` for kill buttons |
| `radioGroup` | Integer group ID. Buttons in a group visually toggle — only one active at a time. Omit for independent buttons |
| `icons.active` | Icon shown when model is loaded / healthy |
| `icons.inactive` | Icon shown when model is unloaded / offline |

---

## Experimental: C# Widgets

> **Status: experimental.** These widgets compile and run, but I rarely use them in daily practice — the buttons.json launcher above covers most of what I actually need. They live here as reference implementations for anyone who wants to build custom WigiDash widgets in C#, or fork pieces of them. Don't expect the same level of polish or stability as the launcher. Like the launcher, they ship as **source** — see [Building a widget yourself](#building-a-widget-yourself); there are no prebuilt DLLs to drop in.

A few of them running on the panel:

| | |
|---|---|
| **LLM Control Center** — model dashboard, VRAM bar, port health | **LLM Model Selector** — dropdown picker with load/unload |
| ![LLM Control Center](docs/screenshots/llmcontrolcenter.png) | ![LLM Model Selector](docs/screenshots/llmmodelselector.png) |
| **LLM Brain Monitor** — cockpit (gauges + VRAM) | **LLM Brain Monitor** — hidden "autopilot" game mode (tok/s flies the ship) |
| ![LLM Brain Monitor cockpit](docs/screenshots/brainmonitorA.png) | ![LLM Brain Monitor autopilot](docs/screenshots/brainmonitorB.png) |
| **MCP Pulse** — MCP server topology + health | **Clipboard Agent** — clipboard → LLM action grid |
| ![MCP Pulse](docs/screenshots/mcppulse.png) | ![Clipboard Agent](docs/screenshots/clipboardagent.png) |
| **Context Monitor** — multi-session context %, mascot, 5h/7d quota | **LLM Stats** — glanceable tokens/sec (shown offline) |
| ![Context Monitor](docs/screenshots/contextmanager.png) | ![LLM Stats](docs/screenshots/llmstats.png) |
| **Integration Health** — service status + start/stop/restart | |
| ![Integration Health](docs/screenshots/integrationhealth.png) | |

A growing collection of C# widgets sharing common helpers (`GpuInfo.cs`, `WslPaths.cs`). All target .NET Framework 4.7.2 and reference `WigiDashWidgetFramework.dll`. Most also pin `LangVersion 5` (intentional — the WigiDash framework was historically wired against the C# 5 surface, and the launcher + newer widgets stick to that for parity; a few older imported widgets use C# 6+ syntax and will be normalized over time).

Every widget below is **experimental** (only the LLM Launcher above is a daily-driver). Each row lists the widget's on-panel display name, its source folder under `wigidash/src/`, and its status: **maintained** widgets see active use and get fixes/features; **frozen** widgets still build (CI keeps them compiling) and remain useful as reference implementations, but get no feature effort — several were superseded by the launcher itself.

**LLM server management:**

| Widget | Folder | Status | Purpose |
|--------|--------|--------|---------|
| **LLM Brain Monitor** | `LLMBrainMonitorWidget/` | maintained | Full-screen 4×2 visual: animated waveform, VRAM gauge, KV cache, context window, tokens/sec, loading animations |
| **LLM Control Center** | `LLMControlCenterWidget/` | frozen | Full model dashboard: load/unload/switch buttons, VRAM bar, model dropdown, tokens/sec, port health. Superseded by the launcher |
| **LLM Router Status** | `LLMRouterStatusWidget/` | frozen | Compact router health: VRAM bar with green/yellow/red thresholds, switch timing, pending requests, remote GPU support. Router URL is editable in the widget's settings panel |
| **LLM Model Selector** | `LLMModelSelectorWidget/` | frozen | Minimal model picker: list with loaded indicators, VRAM display, tap-to-switch. Superseded by the launcher's radio-group buttons |
| **LLM Monitor** | `LLMStatusWidget/` | frozen | LLM server health monitor — polls `/health` and `/v1/models` on llama.cpp / vLLM / Ollama-style endpoints. Different from Stats (which is tokens/sec) |
| **LLM Stats** | `LLMStatsWidget/` | frozen | Live tokens/sec readout for the loaded model — small, glanceable |

**MCP & Claude Code integration:**

| Widget | Folder | Status | Purpose |
|--------|--------|--------|---------|
| **MCP Pulse** | `MCPPulseWidget/` | maintained | Live MCP server topology + tool-call activity visualization. Polls the MCP gateway `/health` for server-state nodes, tails `mcp.log` for activity beams. Three render modes via double-tap: full / topology-only / activity-only |
| **Context Monitor** | `ContextMonitorWidget/` | maintained | Claude Code context watcher across all live sessions. Reads per-session statusline files from `/dev/shm/claude_statusline_*.json` for context %, filters sessions inactive for >10 min, sorts by most-recent activity. Top-right shows your Anthropic 5h/7d subscription quota (`/dev/shm/claude_usage_cache.json`) with reset countdown — same data `ccstatusline` reads. Animated procedural pixel mascot whose mood tracks the top session's tier (calm / busy / alarm). Three animation intensities via `CC_ANIMATION_INTENSITY` env var. **Needs `Newtonsoft.Json.dll`.** |
| **Integration Health** | `IntegrationHealthWidget/` | maintained | Service health for a stack of HTTP/WSL services with start/stop/restart actions. Configurable PowerShell trigger script |
| **Control Panel** | `ControlPanelWidget/` | frozen | Quick-action button grid for git / build / test / deploy commands. Button actions not yet wired up — closest to a scaffold. Configurable shell-out per button. **Needs `Newtonsoft.Json.dll`.** |

**Other:**

| Widget | Folder | Status | Purpose |
|--------|--------|--------|---------|
| **Clipboard Agent** | `ClipboardAgentWidget/` | frozen | Hardware clipboard → LLM pipeline. Detects content type (code/JSON/URL/text), runs Summarize/Refactor/Explain/Fix-Bug actions on any OpenAI-compatible endpoint, writes result back to clipboard. Auto-discovers llama.cpp (8081), LM Studio (1234), vLLM (8000), Ollama (11434), Text Generation WebUI (5000) |

**Shared helpers — `wigidash/src/Shared/`:**

- **`GpuInfo.cs`** — VRAM detection. Local mode shells out to `nvidia-smi.exe`; remote mode HTTP-queries `gpu-vram-server.py`. Thread-safe with a 5s cache.
- **`WslPaths.cs`** — translates WSL POSIX paths to Windows UNC form (`\\wsl.localhost\<distro>\...`). Configurable per-environment via env vars (see below). If env vars are unset and the lowercased Windows username doesn't match an existing WSL home dir, it probes `\\wsl.localhost\<distro>\home\` and picks the first real user directory. Strips embedded quote chars from env var values (works around `setx` quoting).

### Per-environment configuration

The widgets that read files from WSL (Context Monitor, MCP Pulse, Integration Health) need to know your distro and home path. Defaults work if your WSL setup mirrors a typical install. Override via environment variables on the Windows side:

| Env var | Default | What it sets |
|---|---|---|
| `WSL_DISTRO` | `Ubuntu` | Distro name in the UNC path |
| `WSL_USER_HOME` | _(see below)_ | Full WSL home path, e.g. `/home/foo`. Use PowerShell's `[Environment]::SetEnvironmentVariable(...)` instead of `setx` — `setx` embeds literal quote chars into the value (the widget defensively strips them, but cleaner to avoid). |
| `WSL_USER` | _(see below)_ | Username only — builds `/home/<name>` if `WSL_USER_HOME` unset |
| `CC_ANIMATION_INTENSITY` | `adaptive` | Context Monitor only. `subtle` = restrained motion everywhere; `bold` = pronounced motion at all tiers; `adaptive` = quiet at calm, bold at busy/alarm. |
| `WIGI_DEBUG` | _(unset)_ | Set to `1` to enable debug log files: `C:\temp\widget_debug.txt` for the WSL-reading widgets, and the launcher's detection log (Desktop, falling back to the widget dir / `%TEMP%`). Off by default — released widgets no longer write logs continuously. |

Resolution order for the WSL user-home path: `WSL_USER_HOME` → `WSL_USER` → lowercased `Environment.UserName` (verified to exist) → first real directory under `\\wsl.localhost\<distro>\home\`. This last step means the widget usually Just Works without any env var set, even when your WSL username differs from your Windows username.

Env vars are read from the registry at process start, which means **Explorer.exe needs to have inherited the new value before launching WigiDash Manager**. If Explorer was running when you set the var, log out / log back in (or restart Explorer) so WigiDash picks it up.

For the development gotchas list (build flow, threading rules, .NET 4.7.2 / LangVersion 5 limits), see [`docs/wigidash-development-learnings.md`](docs/wigidash-development-learnings.md).

### Building a widget yourself

Want to build one of these (or fork one into your own widget)? Here's everything you need.

#### What you'll need

| Requirement | Notes |
|---|---|
| **Windows 10/11** | The widgets are WPF/WinForms on .NET Framework — Windows only. (You can build from WSL via `cmd.exe` interop, but the toolchain itself is Windows.) |
| **[Visual Studio 2022 or newer](https://visualstudio.microsoft.com/downloads/)** (Community is free) *or* **Build Tools for Visual Studio** | Either works — `build.bat` finds whichever you have via `vswhere`. Install the **".NET desktop development"** workload. Build Tools is the smaller, IDE-less option on that same download page (under "Tools for Visual Studio" → "Build Tools for Visual Studio"). |
| **[.NET Framework 4.7.2 Developer Pack](https://dotnet.microsoft.com/download/dotnet-framework/net472)** | The *classic* .NET Framework targeting pack MSBuild compiles against. The ".NET desktop development" workload normally installs it; if a build complains the **v4.7.2** target isn't installed, get the **Developer Pack** (offline installer) from this link. ⚠️ This is **.NET Framework**, *not* modern .NET — the **`dotnet` CLI / .NET SDK (5/6/7/8/9…) cannot build these projects**. You must use **MSBuild** (from VS or Build Tools) with this 4.7.2 pack; a newer .NET SDK alone will not work. |
| **`WigiDashWidgetFramework.dll`** | The WigiDash SDK assembly **every** widget links against. Not redistributed here (`*.dll` is git-ignored). Copy it out of your **WigiDash Manager** install and drop it next to the widget's `.csproj`. |
| **`Newtonsoft.Json.dll`** | Only for **Context Monitor** and **Control Panel**. Get it from NuGet (`Newtonsoft.Json`, 13.x for net472) and drop it next to those two `.csproj` files. |
| **G.SKILL WigiDash + WigiDash Manager** | To actually run the widget you build. |

> Dependencies are referenced by **bare filename** (`HintPath` = filename only), so each required `.dll` must sit **in the same folder as the `.csproj`** before you build. A fresh clone ships **no** DLLs — supply your own as above. Most widgets pin `LangVersion 5` (the framework was historically wired against the C# 5 surface); a few imported ones use C# 6+.

#### Build

Each widget folder has a `build.bat` that first checks the .NET Framework 4.7.2 targeting pack is installed (and prints the Developer Pack link above if it isn't — no cryptic MSBuild error), then locates your VS/Build Tools install automatically via `vswhere` (so it works on Community/Professional/Enterprise/Preview/Build Tools), and builds Release:

```bat
cd wigidash\src\LLMLauncherWidget
build.bat
```

Or build by hand from a **Developer Command Prompt for VS 2022** (any edition):

```bat
msbuild LLMLauncherWidget.csproj /t:Build /p:Configuration=Release
```

The output is a **GUID-named DLL** (the widget's ID), e.g. `bin\Release\B8C9D0E1-….dll`.

#### Deploy

> **Heads up:** this repo ships **source only — there are no prebuilt DLLs** (`*.dll` is git-ignored). You can't drop a clone straight onto the panel; every widget you want must be **built first** (above), then deployed.

Every widget has a `deploy.bat` that copies the built DLL — plus `icon.png` and `Newtonsoft.Json.dll` when present — into the WigiDash widgets directory:

```
%APPDATA%\G.SKILL\WigiDashManager\Widgets\{WIDGET-GUID}\
```

```bat
cd wigidash\src\LLMLauncherWidget
deploy.bat
```

Then **restart WigiDash Manager** to load it. Notes:
- **Context Monitor** and **Control Panel** depend on `Newtonsoft.Json.dll` at runtime — `deploy.bat` copies it next to the widget DLL automatically (so make sure it was in the build folder).
- For the **LLM Launcher**, also drop your `buttons.json` and model icons into that same folder (per-user config, not bundled in the DLL).
- If a deploy fails with "access denied", the widget is live on a tile — **fully exit** WigiDash Manager from the system tray (not just close the window), then re-run `deploy.bat`.

#### Rolling your own from scratch

A widget is a class implementing the WigiDash framework interfaces, identified by a **unique GUID** (generate a fresh one — don't reuse these). Reference `WigiDashWidgetFramework.dll`, target .NET Framework 4.7.2, and use the existing widgets as templates. The experimental widgets also share `wigidash/src/Shared/GpuInfo.cs` and `WslPaths.cs` as linked files (`..\Shared\…`) — the LLM Launcher is self-contained and depends on neither. Read [`docs/wigidash-development-learnings.md`](docs/wigidash-development-learnings.md) first: it documents the build flow, threading rules, and the .NET 4.7.2 / LangVersion 5 gotchas that are expensive to rediscover.

---

## Project Structure

```
wigi-llm/
├── README.md
├── CLAUDE.md
├── LICENSE
├── scripts/
│   ├── router-control.sh          # CLI wrapper for llama.cpp router API (the main command)
│   ├── start-router.sh            # Router server lifecycle (start/stop/status)
│   ├── kill-all-llm.sh            # KILL button: stop router + flush VRAM
│   ├── vram-utils.sh              # VRAM helpers sourced by router-control.sh
│   └── gpu-vram-server.py         # Remote GPU VRAM HTTP server
└── wigidash/
    ├── README.md                   # WigiDash-specific setup guide
    ├── examples/
    │   ├── buttons-starter.json    # Minimal config (kill + router + 2 models)
    │   └── buttons-full-fleet.json # Full fleet config with remote monitors
    ├── icons/                      # Pixel art icons (active/inactive pairs)
    └── src/                          # C# widget source
        ├── LLMLauncherWidget/        # The launcher (buttons.json driven) — the daily-driver
        ├── Shared/
        │   ├── GpuInfo.cs            # GPU VRAM detection (local + remote)
        │   └── WslPaths.cs           # WSL POSIX → Windows UNC translation
        ├── LLMControlCenterWidget/   # [experimental] Full model management dashboard
        ├── LLMBrainMonitorWidget/    # [experimental] Full-screen brain visualization
        ├── LLMRouterStatusWidget/    # [experimental] Compact router health display
        ├── LLMModelSelectorWidget/   # [experimental] Minimal model picker
        ├── LLMStatsWidget/           # [experimental] "LLM Stats" — tokens/sec readout
        ├── LLMStatusWidget/          # [experimental] "LLM Monitor" — LLM server health monitor
        ├── MCPPulseWidget/           # [experimental] MCP topology + activity visualization
        ├── ContextMonitorWidget/     # [experimental] Claude Code token-budget watcher
        ├── IntegrationHealthWidget/  # [experimental] Service health + start/stop actions
        ├── ControlPanelWidget/       # [experimental] Quick-action button grid
        └── ClipboardAgentWidget/     # [experimental] Hardware clipboard + LLM actions
```

---

## Working with an AI assistant

This repo was built with [Claude Code](https://claude.com/claude-code) and is meant to be LLM-navigable. The build is fiddly (the WigiDash SDK DLL, per-widget GUIDs, the WSL bridge, .NET Framework 4.7.2), so if any of it trips you up, point your AI assistant at the cloned repo and let it walk you through building, deploying, or adapting a widget. The repo's `CLAUDE.md` gives an assistant the project rules and structure up front.

## License

MIT License. See [LICENSE](LICENSE) for details.

Built by a local LLM enthusiast who got tired of typing model switch commands. Contributions welcome — fork it, improve it, send a PR.
