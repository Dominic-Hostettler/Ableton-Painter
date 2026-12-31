# Proposed architecture

Status: the portable prototype in `src/AbletonPainter.Prototype` implements the first interaction loop. This document describes both that implementation and the possible production architecture.

## Platform decision

Prototype implementation target:

- Windows 10/11 x64
- Ableton Live 12
- .NET Framework 4.x
- WinForms
- no installer and no modern .NET SDK requirement for testers

Reasons for the prototype choice:

- Windows already includes a usable .NET Framework runtime on typical systems.
- A single small EXE is easier for the non-technical Ableton tester than a development setup.
- WinForms is sufficient for the diagnostic UI, color popup, transparent overlay forms, Win32 hooks, and UIA interop.

A production version can migrate to .NET 8/WPF if the prototype proves the interaction and hits WinForms limitations. Do not migrate before the Ableton feasibility gates pass.

macOS is explicitly out of scope for the first proof of concept.

## Component overview

```text
+---------------------+
| Global input hook   |  selective mouse chord detection
+----------+----------+
           |
           v
+---------------------+
| Live window filter  |  accepts events only over a Live 12 window
+----------+----------+
           |
           v
+---------------------+
| UIA element resolver|  AutomationElement.FromPoint + fingerprint
+----------+----------+
           |
           v
+---------------------+
| Color picker popup  |  small popup at pointer, keyboard accessible
+----------+----------+
           |
           v
+---------------------+       +----------------------+
| Paint assignment    |------>| JSON paint store     |
| model               |       | paintings.json       |
+----------+----------+       +----------------------+
           |
           v
+---------------------+
| Overlay renderer    |  click-through topmost visual patches
+---------------------+

Optional later branch:

+---------------------+
| Theme key mapper    |  clicked element -> candidate .ask key
+----------+----------+
           |
           v
+---------------------+
| .ask writer         |  exact-preserving Live 12 theme edit
+---------------------+
```

## Components

### Global input hook

Responsibilities:

- Observe the configured modifier plus right-click chord globally.
- Consume only the configured painting chord so Ableton does not also open its normal context menu; leave ordinary right-clicks untouched.
- Ignore repeated events and debounce accidental double activation.
- Allow the chord to be changed because `Fn` is hardware-dependent.

Implementation notes:

- Use `WH_MOUSE_LL` for mouse activation.
- Use keyboard state at the mouse event rather than maintaining a fragile global key log.
- Keep hook callbacks short and marshal work back to the UI thread.

### Live window filter

Responsibilities:

- Resolve the window under the pointer.
- Compare its process with running Ableton Live processes.
- Avoid activating in browsers, file choosers, plug-in windows owned by other processes, or Ableton Painter itself.

Open question: whether third-party plug-in windows should ever be included. Initial answer: no.

### UIA element resolver

Responsibilities:

- Call `AutomationElement.FromPoint` at the pointer coordinate.
- Capture name, automation id, control type, class name, bounding rectangle, process id, window handle, and a short ancestry chain.
- Produce a fingerprint used for persistence.

Fingerprint priority:

1. Stable automation id, if present.
2. Control type plus stable non-empty name plus meaningful ancestor path.
3. Relative rectangle inside the Live window plus view/layout fingerprint.
4. Session-only fallback with a visible reliability warning.

Do not persist UIA runtime ids; they are not stable across restarts.

### Color picker popup

Responsibilities:

- Open beside the pointer without stealing more focus than necessary.
- Provide a small palette, hex input, alpha/value controls where appropriate, keyboard navigation, and Escape cancellation.
- Preview the result before committing.

The first prototype can use a small fixed palette plus hex input. A full color wheel is not required for the proof of concept.

### Paint assignment model

One stored assignment should contain enough information to diagnose mismatches:

```json
{
  "schemaVersion": 1,
  "id": "uuid",
  "enabled": true,
  "mode": "overlay",
  "color": "#rrggbb",
  "alpha": 255,
  "createdAt": "iso-8601",
  "target": {
    "process": "Live",
    "automationId": "if-present",
    "name": "control-name",
    "controlType": "Button",
    "className": "if-present",
    "ancestorPath": ["..."],
    "relativeRect": { "x": 0, "y": 0, "width": 0, "height": 0 },
    "windowFingerprint": "layout-or-view-hash"
  }
}
```

### Overlay renderer

Responsibilities:

- Draw transparent, click-through, topmost colored patches over tracked UIA bounding rectangles.
- Re-resolve positions as the Live window moves, scrolls, resizes, or changes view.
- Hide patches when the target disappears or the Live window is minimized.
- Handle per-monitor DPI scaling.

Important limitation: overlaying a rectangle is visual patching, not native repainting. It may look poor for text, icons, rounded controls, gradients, and partially transparent surfaces. The prototype must measure whether the result is acceptable.

### Theme key mapper and `.ask` writer (optional fallback)

This branch exists only because native runtime recoloring may prove impossible.

Responsibilities:

- Inspect real Live 12 `.ask` files before implementing parsing.
- Detect whether files are plain XML or gzip-wrapped XML on the target installation.
- Preserve unknown entries, ordering, formatting, and container encoding.
- Map a clicked element to candidate theme keys only when there is evidence for the mapping.
- Never silently overwrite Ableton's default themes; write a copy and back up first.

## Security and privacy boundaries

- No telemetry.
- No keystroke logging. Input hooks observe only the configured activation chord and must discard everything else.
- No reading or writing of project content.
- No code injection into Live.
- No modification of the Live executable or bundled binary resources.
- Elevation must not be required for the normal overlay path.

## Reliability principles

- Passive observation beats input interception.
- Session-local correctness beats false persistence.
- A visible "low confidence" state is better than silently painting the wrong element.
- Users must be able to disable one assignment or all painting instantly.
