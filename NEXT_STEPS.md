# Next session checklist

Start here in the next session. Do not build the full app before the feasibility gates have been answered.

## 1. Prepare the machine

- Install or verify the .NET 8 SDK. The current machine has .NET runtimes but no .NET SDK.
- Open Ableton Live 12.
- In Live, review the accessibility options under `Options > Accessibility` and `Settings > Display & Input`.

## 2. Run the UI Automation survey

From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1
```

Collect at least 30 samples across:

- transport buttons and displays
- track headers
- clip slots and clips
- mixer sliders, knobs, meters, and buttons
- browser tree items
- device controls
- arrangement/session background surfaces

Save the results as `docs/uia-survey.md`. Use the procedure in [docs/uia-probe.md](docs/uia-probe.md).

## 3. Decide the feasibility gates

Proceed only if the survey shows:

- UI Automation reaches enough useful Live controls, not just the top-level window.
- Bounding rectangles are accurate enough for overlay painting.
- At least one stable identity strategy works across view changes and preferably across restarts.

If the gates fail, stop and reassess instead of building a large application around an invalid assumption.

## 4. Resolve the shortcut question

`Fn + right-click` cannot be guaranteed because most keyboards do not expose `Fn` to Windows.

Test the user's keyboard. If `Fn` is invisible, choose a fallback chord such as:

- `Alt + right-click`
- `Ctrl + Shift + right-click`
- a dedicated mouse button
- a global hotkey followed by one normal click

The shortcut must be configurable.

## 5. Scaffold the smallest prototype

Only after the gates pass:

- Create a .NET 8 WPF application.
- Add a passive global mouse hook.
- Resolve `AutomationElement.FromPoint` at the click position.
- Show a small color popup beside the pointer.
- Draw one temporary click-through overlay rectangle over the selected control.
- Persist one assignment to JSON.

The prototype proves the interaction loop. It does not need polished color editing, theme export, packaging, or a settings UI yet.

## 6. First questions to answer in code review

- Does the hook interfere with Live's normal right-click behavior? It must not.
- Does the overlay align under DPI scaling and multi-monitor setups?
- Does Live repaint over the overlay or does the overlay stay visually plausible?
- Can controls be tracked after scrolling, resizing, or switching views?

## Suggested first prompt for the next session

> Continue the Ableton-Painter repo. Read NEXT_STEPS.md and docs/roadmap.md first. Help me run and evaluate the UIA survey on Ableton Live 12, then decide whether we passed the feasibility gates before writing the prototype.
