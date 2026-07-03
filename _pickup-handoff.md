# Wigi-LLM — Pickup / Handoff continuity contract

Read by the `pickup` / `handoff` verbs in `AGENTS.md`. This is the session-to-session baton.

## §pickup
1. Read `AGENTS.md` (the map) first, then route to the area for the task.
2. Confirm the build target: C# widgets are .NET Framework 4.7.2 and need
   `WigiDashWidgetFramework.dll` dropped next to the widget's `.csproj` before building.
3. If touching the daily-driver, remember **LLMLauncherWidget is self-contained** — it does
   NOT link `Shared/GpuInfo.cs`. The experimental widgets do.
4. If touching `buttons.json` config, edit the examples under `wigidash/examples/` — the real
   per-user `buttons.json` is gitignored; keep all examples valid JSON.
5. Check `git status` / `git log --oneline -5` for in-flight work before starting.

## §handoff
When pausing or finishing, capture below so the next session can resume cold:
- **Area touched:** (which row of the Areas table)
- **Files changed:** (exact paths)
- **State:** (building / broken / verified)
- **Build note:** (did the DLL-next-to-csproj step pass? icons paired?)
- **Next step:** (the single next action)

### Latest handoff
- **Date:** 2026-07-03 (overnight autonomous crew run)
- **Area touched:** all — executed Phases 0-4 of `docs/plans/wigi-llm-completion-plan.md`
- **Files changed:** LLMLauncherWidget (JsonConfig.cs parser, thread safety, Process disposal,
  settings fix, ProcessLauncher.cs deleted); scripts (loopback defaults); 9 widgets'
  cleanup (WIGI_DEBUG log gating, csproj hygiene, ClipboardAgent build fix);
  .github/workflows/ci.yml; CHANGELOG v2.2.0 entry; README (ROUTER_HOST, WIGI_DEBUG,
  trust model). Commits 8b01fdc..HEAD.
- **State:** verified — all 9 affected widgets build Release exit 0 via msbuild;
  11/11 JSON round-trip harness checks; haiku adversarial passes clean; NOT yet
  deployed to the panel.
- **Build note:** DLL-next-to-csproj holds for all (ClipboardAgent HintPath fixed to
  conform); icons all paired (CI now enforces).
- **Next step:** DONE 2026-07-03: smoke test passed (5/5), pushed, v2.2.0 tagged+released,
  first CI run green. Remaining: decide widget tiers (maintained/frozen); decide whether
  to track scripts/voice-agent-toggle.sh (live config — the panel's Voice Agent button
  calls it). Note:
  untracked `scripts/voice-agent-toggle.sh` was found in the tree — not mine, decide
  whether to track it. Plan checkboxes in docs/plans/wigi-llm-completion-plan.md
  need ticking; "widget tier decision" (Phase 4, maintained/frozen) is still open.
