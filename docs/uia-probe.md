# UI Automation probe procedure

This survey decides whether Ableton Painter has a viable supported input source for element identification.

## What to prepare

1. Open Ableton Live 12.
2. Load or create a small Set with audio and MIDI tracks.
3. Open this repository in PowerShell.
4. Optionally install or locate Microsoft's Inspect/Accessibility Insights for a second opinion.

## Continuous probe

Run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1
```

Move the pointer slowly over Live. The script prints fresh element data when the automation element under the pointer changes.

Stop with `Ctrl+C`.

## Single JSON sample

Move the pointer over one control, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1 -Once
```

The output is JSON and can be copied into the survey document.

## Required sample matrix

Collect samples for at least these areas:

| Area | Minimum samples |
| --- | ---: |
| Transport buttons and time display | 4 |
| Track headers and track controls | 4 |
| Session clip slots/clips | 4 |
| Arrangement clips/lanes | 3 |
| Mixer sliders, knobs, buttons, meters | 5 |
| Browser tree/items | 3 |
| Device panel controls | 4 |
| Backgrounds/panels without obvious controls | 3 |

## Record for each sample

- visible element description
- pointer coordinate
- process name and process id
- automation name
- automation id
- control type
- class name
- bounding rectangle
- ancestry summary
- whether the rectangle visually matches the element

## Classification

Use these labels:

- **Good**: exact or nearly exact element rectangle, useful name/id.
- **Coarse**: correct region but too large or too small.
- **Container only**: only a panel/group/window is exposed.
- **None**: no useful element or wrong application/window.

## Minimum survey outcome

Create `docs/uia-survey.md` with:

```text
# UIA survey

- Live version/edition:
- Windows version:
- Display scale(s):
- Screen reader/accessibility state:
- Samples collected:

## Summary

- Good:
- Coarse:
- Container only:
- None:

## Identity observations

## Rectangle observations

## Gate decision

Proceed / fallback / stop because ...
```

## What not to conclude

A successful probe does **not** prove that repainting is possible. It only proves that element hit-testing and rectangle tracking may be possible. Overlay quality remains a separate prototype risk.
