# Roadmap

## Phase 0 — Feasibility validation

Goal: prove whether the core interaction is possible before building the product.

Tasks:

- [ ] Verify that Ableton Live 12 is installed and note exact version/edition.
- [ ] Run `scripts/Probe-AbletonUi.ps1` against real Live windows.
- [ ] Collect at least 30 representative samples.
- [ ] Record whether accessibility settings or screen reader state change the result.
- [ ] Test with Microsoft Inspect or Accessibility Insights as a second opinion.
- [ ] Inspect real Live 12 `.ask` files and record whether they are plain XML or gzip-wrapped XML.
- [ ] Test whether the user's keyboard exposes `Fn` to Windows.
- [ ] Write the outcome to `docs/uia-survey.md`.

Exit criteria:

- Useful child elements are visible through UI Automation.
- Bounding rectangles are plausible.
- A credible identity strategy exists.
- The shortcut fallback is chosen.

If these fail, stop or downgrade to a clearly documented fallback instead of writing the full app.

## Phase 1 — Interaction prototype

Goal: prove the click-to-picker loop.

Tasks:

- [ ] Create a .NET 8 WPF project.
- [ ] Add a passive global mouse hook.
- [ ] Add configurable activation chord.
- [ ] Filter events to Live process windows.
- [ ] Resolve the UIA element at the click point.
- [ ] Open a small color popup near the pointer.
- [ ] Store one assignment in memory.
- [ ] Draw a temporary overlay rectangle over the target rectangle.

Explicitly out of scope here:

- polished color wheel
- persistent assignment restoration
- theme export
- settings UI
- packaging

Acceptance test:

- The normal Live right-click behavior still works.
- The popup appears at the pointer.
- A selected color appears over the intended control without blocking mouse input.

## Phase 2 — Persistent overlay painter

Goal: make painted elements usable in real sessions.

Tasks:

- [ ] Persist assignments as JSON.
- [ ] Re-resolve targets after startup and view changes.
- [ ] Track resize, scrolling, minimization, and monitor/DPI changes.
- [ ] Add enable/disable per assignment.
- [ ] Add a small management list of painted elements.
- [ ] Add emergency hide-all hotkey.

Acceptance test:

- A painted transport button remains aligned while moving/resizing Live.
- Assignments survive restarting Ableton Painter when identity data is sufficient.
- Low-confidence assignments are visibly marked instead of silently wrong.

## Phase 3 — Theme-key fallback

Build only if users need native persistent colors or overlay quality is insufficient.

Tasks:

- [ ] Implement a Live 12 `.ask` reader matching the real container format.
- [ ] Create a copy-on-write theme workflow with backups.
- [ ] Build a controlled experiment for mapping visual elements to theme keys.
- [ ] Let users confirm or correct candidate mappings manually.
- [ ] Export a new `.ask` without touching default Ableton themes.

## Phase 4 — Product hardening

Tasks:

- [ ] Accessible popup keyboard navigation.
- [ ] Undo recent color assignment.
- [ ] Import/export assignment profiles.
- [ ] Signed executable or clear unsigned-build instructions.
- [ ] Crash logging without sensitive data.
- [ ] Installer/portable packaging decision.
- [ ] Compatibility notes for Live updates.

## Questions that should stay visible

- Is overlay visual quality good enough for real use?
- Which Live UI regions cannot be automated even with accessibility enabled?
- How often do control identities change between Live versions?
- Is the utility still useful if only buttons and controls work, but not background surfaces?
