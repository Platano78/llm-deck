# Wigi-LLM — Completion Plan

**Date:** 2026-07-03 · **Baseline:** `master` @ `ca44338` · **Status of this doc:** living plan — check off items as they land.

This plan is the output of a full-repo audit (inventory + code/sanitization audit, all findings
verified at file:line against the working tree). It defines what "complete" means for this
project and the ordered work to get there.

---

## 1. Verdict — is the project going in the right direction?

**Yes.** The v2.1.0 public-share push landed cleanly and the repo is in genuinely good shape:

- **Sanitization is verified clean.** No personal IPs, usernames, hostnames, home paths, or
  secrets in any tracked file. Placeholder discipline (`YOUR_USER`) holds everywhere. The only
  personal string is the intentional public repo URL.
- **README claims all corroborate.** Every widget, script, screenshot, and build claim in the
  README maps to something real in the tree. No vaporware.
- **Structure is consistent.** 12 widgets, all .NET Framework 4.7.2, all with `build.bat` +
  `deploy.bat`, all documented. Icons fully paired (14 active/off sets, zero strays). Both
  example configs are valid JSON. No committed binaries; the proprietary
  `WigiDashWidgetFramework.dll` is correctly excluded.
- **The 9c120c6 configurability work landed correctly.** `RouterHost`/`RouterPort`/`ServerPorts`
  are now real defaults overridable via `buttons.json` (`ButtonConfig.cs:86-88,118-141`,
  `WidgetInstance.cs:117-122`). The previously documented "accepted debt" is resolved.

What remains is not a direction change — it's finishing: a handful of real correctness defects
in the daily-driver, two insecure network defaults, and cleanup/guardrails so the public repo
stays healthy without manual vigilance.

**Definition of complete (v2.2.0):** daily-driver has no known correctness defects; network
defaults are safe for copy-paste users; dead code and debug cruft removed; repo hygiene
committed; lightweight CI guards the invariants; release tagged.

---

## 2. Phase 0 — Repo hygiene (≈30 min, zero risk)

- [x] **Commit the ICM router files.** `AGENTS.md`, `_pickup-handoff.md`, and the `CLAUDE.md`
      redirect banner have sat uncommitted since 2026-06-16 despite the handoff marking them
      "verified." One commit.
- [x] **Remove the stray root screenshot** (`Screenshot2026-06-19090552.png`). It is a personal
      Gmail capture — it must never be committed. Delete or move out of the repo.
- [x] **Fix the stale `CLAUDE.md` Key Files list.** It names only 5 experimental widgets and
      omits ContextMonitor, MCPPulse, IntegrationHealth, ControlPanel, LLMStats, LLMStatus.
      Either sync it or thin it to defer fully to `AGENTS.md` (the accurate map).
- [x] **Fix `AGENTS.md` referencing a git-ignored file.** The "Docs & screenshots" area lists
      `docs/showcase-posts.md`, which doesn't exist in a fresh public clone. Annotate it as
      private/optional or drop it from the Inputs.

---

## 3. Phase 1 — Daily-driver correctness (the real work)

All in `wigidash/src/LLMLauncherWidget/`. These are verified defects, ordered by user impact.

- [x] **M3 — Replace the regex JSON parser and non-escaping writer** (`ButtonConfig.cs`).
      - Parser: `@"""buttons""\s*:\s*\[([^\]]+)\]"` (`:144`) truncates at the first `]` inside
        any value; `router`/`serverPorts` parsing is similarly positional.
      - Writer: `SaveToFile` (`:255-302`) concatenates raw strings with no JSON escaping — a
        `DisplayName` containing `"` or `\` writes invalid JSON, and `CreateDefault` +
        `SaveToFile` runs automatically on first load (`:101`). This directly violates the
        project rule "keep buttons.json valid JSON at all times."
      - **Ruling:** keep the launcher dependency-free (its self-containment is a stated design
        rule) by adding one in-repo file, `JsonConfig.cs`, with a minimal correct recursive-
        descent JSON parser + escaping serializer (~150-200 lines, string/number/bool/array/
        object only). Do NOT take a Newtonsoft dependency in the launcher — that adds a DLL to
        the panel-host deploy for one config file. (ContextMonitor/ControlPanel already use
        Newtonsoft; that stays as-is.)
      - Gate: round-trip test — a config whose DisplayName contains `"`, `\`, and `]` parses,
        saves, and re-parses identically; both example configs still parse.
- [x] **M2 — Thread-safety on shared dictionaries** (`WidgetInstance.cs`).
      `_portFailureCount` (`:604`, keys added at `:648-651`, written from click path at `:1048`)
      and `_activeRadioGroupButton` (`:53`, written at `:1211,1228`, read at `:570-572,1456`)
      are mutated from background exec threads while the ~30 FPS update thread reads them; a
      resize during read throws or corrupts. Guard both with a lock object (simplest, matches
      the existing `_drawingMutex` idiom) or switch to manual locking around all touch points.
- [x] **M1 — Dispose `Process` objects** (`WidgetInstance.cs:1040,1087,1162,1261`). The widget
      runs for days; every button click currently leaks a process handle. Wrap in `using`
      (the `GpuInfo.cs:75` pattern already does this correctly).
- [x] **L4 — Settings panel honors the configured router** (`SettingsUserControl.xaml.cs:24,34`).
      It hardcodes `127.0.0.1:8081`, ignoring the `buttons.json` `router` override from 9c120c6,
      so Online/Offline is wrong for non-default setups; and the blocking `TcpClient.Connect`
      has no timeout on the WPF UI thread. Read the configured host/port; use an async connect
      or a short `ConnectAsync`+`Wait(timeout)`.

Gate for the phase: launcher builds clean (`build.bat`), deploys, and a manual pass on the
panel — button click, radio-group switch, kill button, settings open — behaves identically.

---

## 4. Phase 2 — Safe network defaults

- [x] **H1 — Router binds `0.0.0.0` by default with no auth** (`scripts/start-router.sh:21`).
      The llama.cpp router API (model load/unload + inference) is LAN-open for anyone who
      copy-pastes the script. Flip the default to `127.0.0.1` and document
      `ROUTER_HOST=0.0.0.0` as the explicit LAN opt-in (the WigiDash panel path goes through
      WSL exec, not the network, so the default use case doesn't need LAN binding).
- [x] **M4 — `gpu-vram-server.py` binds `0.0.0.0` with `Access-Control-Allow-Origin: *`**
      (`:53,65`). Its whole purpose is remote VRAM readout, so LAN binding is the use case —
      but make it a conscious choice: default `--bind 127.0.0.1` and document the remote-use
      invocation in the script header + README.
- [x] **L1 — Document the buttons.json trust model.** `ScriptPath` is passed verbatim to
      `cmd.exe /c` (`WidgetInstance.cs:1034,1083,1158`). By design (it's the user's own
      config), but the README should carry one line: whoever can write buttons.json executes
      arbitrary commands as the panel host.
- [x] **Blast-radius note for `kill-all-llm.sh`** (`:22`): `pkill -9 -f "llama-server"`
      substring-matches any process command line. One header-comment line of awareness.

---

## 5. Phase 3 — Cleanup (small, mechanical)

- [x] **L2 — Delete dead `ProcessLauncher.cs`** (LLMLauncherWidget). No code calls it, but it
      IS listed in the `.csproj` — remove both the file and its `<Compile Include>` entry.
      It also references a `kill_switch.py` that doesn't exist in the repo.
- [x] **L3 — Gate debug logging.** `WslPaths.cs:98` and 5 ContextMonitor files append to
      `C:\temp\widget_debug.txt` unconditionally; `LLMLauncher.LogDetectionInfo` (`:327`)
      writes to the Desktop. Put file logging behind a single opt-in switch (env var or
      config flag) so released widgets don't write to disk continuously.
- [x] **L5 — Normalize csproj drift.** Add `<LangVersion>5</LangVersion>` to the 4 unpinned
      widgets (LLMBrainMonitor, LLMControlCenter, LLMModelSelector, LLMRouterStatus) —
      they're the older imports and the README already implies the constraint; pinning makes
      drift impossible. Optionally normalize the two nested `OutputPath`s.
- [x] **L6 — Neutralize hardcoded VRAM preview strings**
      (`LLMBrainMonitorWidget/Widget.cs:147`, `LLMControlCenterWidget/Widget.cs:183`) — static
      thumbnail renders bake in "16GB"; use a neutral placeholder like `--/-- GB`.
- [x] **L7 — Fix leftover SDK-template URL** (`ClipboardAgentWidget/WidgetBase.cs:15` points
      at elmorlabs.com; every other widget points at the project repo).
- [x] **L9 (optional) — Reuse `HttpClient`** in `GpuInfo.GetRemoteVramAsync` (`GpuInfo.cs:110`)
      via a static instance. Mitigated today by the 5 s cache; do it while in the file.

---

## 6. Phase 4 — Guardrails + release

- [x] **Lightweight CI (GitHub Actions).** Full widget builds aren't CI-able (proprietary
      `WigiDashWidgetFramework.dll` can't be committed), but the repo's invariants are:
      1. every `wigidash/examples/*.json` parses (`jq empty`);
      2. `shellcheck` on `scripts/*.sh`;
      3. icon-pairing check (every `icon_*_active.png` has `icon_*_off.png` and vice versa);
      4. `python -m py_compile scripts/gpu-vram-server.py`.
      ~40 lines of workflow; keeps the public repo's stated rules machine-enforced.
- [ ] **Decide the widget tiers explicitly.** 12 widgets, one daily-driver. The README already
      separates stable vs experimental — go one step further and mark each experimental widget
      as `maintained` / `frozen` in the README table, so contributors and future sessions know
      where effort goes. Candidates to freeze: LLMBrainMonitor, LLMControlCenter,
      LLMModelSelector, LLMRouterStatus (the 4 pre-Shared-era imports); ControlPanel still has
      its `TODO: Implement button actions` (`ControlPanelWidgetInstance.cs:156`) — either wire
      it or mark it frozen.
- [ ] **Release v2.2.0.** CHANGELOG entry covering Phases 1-3 (correctness fixes, safe
      defaults, cleanup), tag, GitHub release. Update `_pickup-handoff.md` §handoff.

---

## 7. Opportunities beyond completion (backlog, not blockers)

- **Panel-side feedback for slow operations** — model switches take ~30-90 s; the flash/debounce
  machinery exists, but a progress state fed from the router's `/v1/models` status field would
  make the panel feel alive during switches.
- **One shared HTTP/status layer** — LLMStats, LLMStatus, LLMRouterStatus, and the launcher each
  poll llama.cpp endpoints with their own plumbing. If more than one of them stays `maintained`,
  a `Shared/RouterClient.cs` would collapse the duplication (only worth it after the tier
  decision above).
- **Community surface** — the repo is public, README is strong, and it's a genuinely unusual
  project (hardware LLM control surface). If adoption is a goal: add screenshots/GIF of a model
  switch in action, a `CONTRIBUTING.md` stub, and issue templates. If it's a personal tool with
  the code shared as-is, skip all of this.

---

## 8. Working agreement for executing this plan

- One phase per session is a comfortable pace; Phases 0 and 2 together fit in one short session.
- Every code change: build via the widget's `build.bat`, deploy, and verify on the panel before
  commit. Gates in each phase are the commit criteria.
- Update the checkboxes here and `_pickup-handoff.md` §handoff at the end of each session.
