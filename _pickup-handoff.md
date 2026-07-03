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
- **Date:** 2026-06-16
- **Area touched:** repo root — ICM retrofit only (no source changed)
- **Files changed:** added `AGENTS.md`, `_pickup-handoff.md`; prepended redirect to `CLAUDE.md`
- **State:** verified — all AGENTS.md Inputs paths grep-confirmed present
- **Next step:** none pending; use the router for the next real task
