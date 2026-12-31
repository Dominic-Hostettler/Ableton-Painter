# Next steps

The first portable prototype now exists. Do not rebuild architecture or add broad features before the real Ableton Live 12 test results have been evaluated.

## Current artifact

The shareable test package is generated at:

```text
dist\AbletonPainter-Testpaket-v0.2.zip
```

It contains:

- `AbletonPainter.exe`
- `LIESMICH.txt`

The package is intentionally not committed as a binary build artifact. Rebuild it with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Build-Package.ps1
```

## 1. External Live 12 test

Share the GitHub release with testers. They do not need Git, PowerShell knowledge, or a .NET SDK. A GitHub account is only needed if they want to open an issue themselves.

Testers should:

1. Download and extract the ZIP.
2. Open Ableton Live 12.
3. Start `AbletonPainter.exe`.
4. Use `Alt + right-click` on Live controls.
5. Test transport, tracks, clips, mixer, browser, devices, and panels.
6. Report screenshots and `%LOCALAPPDATA%\AbletonPainter\ableton-painter-probe.jsonl` through a GitHub issue or send them to the person who shared the package.

The detailed instructions are in `packaging/LIESMICH.txt` and inside the ZIP.

## 2. Evaluate the diagnostic data

Create `docs/uia-survey.md` from the returned JSONL and screenshots.

Classify every sample as:

- **Good**: useful element and accurate rectangle
- **Coarse**: useful but inaccurate or too broad rectangle
- **Container only**: only panel/window exposed
- **None**: no useful target

Also record:

- exact Live version and edition
- Windows version
- display scaling and monitor setup
- whether overlay alignment survived scrolling/zooming/resizing
- whether the overlay covered text or icons badly
- whether patches disappeared unexpectedly

## 3. Decide the feasibility gates

Proceed only if the real test shows:

1. UI Automation reaches enough useful Live controls, not only the top-level window.
2. Bounding rectangles are accurate enough for overlay painting.
3. Patch tracking survives normal view interaction well enough to be useful.
4. The overlay does not make Live practically unusable.
5. There is a credible identity strategy for persistence.

If large surfaces fail but buttons/knobs work, reduce the first product scope honestly to controls. If even controls fail, stop the overlay direction.

## 4. Immediate technical improvements after a successful test

Prioritize in this order:

1. Improve target selection when UIA returns too-large containers.
2. Improve overlay z-order/foreground behavior.
3. Validate DPI and multi-monitor alignment.
4. Add stable target fingerprints.
5. Persist assignments across app restarts.
6. Add a small assignment manager.
7. Add optional frame-only or lower-impact painting modes for large surfaces.

Do not start `.ask` export unless the overlay path fails or users explicitly need persistent native theme colors.

## 5. Production technology decision

The portable prototype uses .NET Framework/WinForms because it can be compiled and run on Windows without a modern .NET SDK installation. A production version can either:

- keep this dependency-light WinForms implementation, or
- migrate to .NET 8/WPF after the interaction is proven.

Do not migrate merely for architecture purity; migrate only if the prototype shows real limitations.

## Suggested prompt for the next session

> Continue Ableton-Painter. Read NEXT_STEPS.md first. I have external tester screenshots and ableton-painter-probe.jsonl. Analyze them, create docs/uia-survey.md, decide the feasibility gates, and only then propose the smallest next implementation step.
