# Ableton Painter

Windows-first experiment for recoloring individual Ableton Live 12 UI elements directly in place.

## Target interaction

1. Hold a configurable modifier and right-click a button, control, panel, or other UI surface in Ableton Live 12.
2. A compact color picker opens beside the pointer.
3. Choose a color.
4. The element is repainted immediately and the assignment is restored in later sessions.

This is **not** intended to become another theme builder. Editing `.ask` theme keys is only a possible fallback for elements that cleanly map to Ableton's theme schema.

## Important reality check

There is currently no documented Ableton API for recoloring arbitrary Live UI elements at runtime. The project must first prove what is technically possible on a real Live 12 installation:

- Live 12 exposes many controls through native accessibility APIs, but coverage and stable identity still need to be measured.
- UI Automation can identify elements and rectangles; it does not expose the theme key or paint semantics behind them.
- Immediate per-element painting will probably require a click-through overlay layer. That can recolor surfaces visually, but it is not the same as changing Live's internal drawing code.
- On most Windows keyboards, `Fn` never reaches the operating system. `Fn + right-click` is therefore hardware-dependent and cannot be the only supported shortcut.

The project must not use DLL injection, memory patching, or modification of the Ableton executable as its default design.

## Current status

Foundation and research plan only. No application implementation exists yet. The first deliverable is a UI Automation feasibility survey on a real installation of Ableton Live 12.

## First probe

Open Ableton Live 12, then run this in PowerShell from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1
```

Move the mouse over Live controls and inspect the printed automation data. For a single JSON sample:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1 -Once
```

See [docs/uia-probe.md](docs/uia-probe.md) for the exact survey procedure.

## Documents

- [Research and constraints](docs/research.md)
- [Proposed architecture](docs/architecture.md)
- [Roadmap](docs/roadmap.md)
- [UI Automation probe procedure](docs/uia-probe.md)
- [Next session checklist](NEXT_STEPS.md)

## Platform

Initial target: Windows 10/11, x64, Ableton Live 12. macOS can be reconsidered after the Windows proof of concept, but it is not part of the first milestone.
