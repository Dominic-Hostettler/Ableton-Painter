# Research and constraints

Last updated: 2026-12-30

This file records the assumptions that must shape Ableton Painter. It is intentionally conservative: the first milestone is to validate these points on a real Ableton Live 12 installation, not to assume them.

## Product goal

Ableton Painter should let a user point at an individual Live 12 control or surface, open a small color picker at the pointer, and recolor that element without manually editing a theme file.

This goal is different from a theme editor:

- A theme editor edits named global color keys.
- Ableton Painter starts from a clicked visual element and must solve identity, tracking, and immediate visual feedback.

## Evidence

### Live 12 accessibility is a useful signal, not a solution

Ableton's Live 12 manual says that Live 12 supports assistive technologies through the native accessibility protocols on Windows and macOS, and that most views, controls, and devices work with screen readers. It also lists exceptions, including parts of Wavetable, Operator, browser tagging/filtering, automation editing, Max for Live, and third-party plug-ins.

Source: [Ableton Live 12 Manual — Accessibility Options in Live](https://www.ableton.com/en/live-manual/12/accessibility-options-in-live/)

Implication:

- Microsoft UI Automation may expose names, control types, bounding rectangles, and hierarchy for many Live controls.
- Coverage is not guaranteed for every visual surface.
- Accessibility data does not include the internal Ableton theme key used to paint an element.

### UI Automation can hit-test elements

Microsoft UI Automation supports retrieving an element at a screen coordinate and inspecting properties such as bounding rectangle, control type, name, class name, automation id, process id, and ancestry. Microsoft's Inspect tool is built around the same accessibility tree.

Sources:

- [Microsoft UI Automation overview](https://learn.microsoft.com/en-us/windows/win32/winauto/entry-uiauto-win32)
- [Microsoft Inspect accessibility tool](https://learn.microsoft.com/en-us/windows/win32/winauto/inspect-objects)

Implication:

- `AutomationElement.FromPoint` is the correct first probe.
- If Live returns only the top-level window for most coordinates, the core interaction is not feasible through supported accessibility APIs.

### `Fn` is not a reliable Windows modifier

On many keyboards `Fn` is handled inside the keyboard controller and never reaches Windows. Microsoft PowerToys maintainers discuss this limitation in the Keyboard Manager issue tracker. Some keyboard families expose a manufacturer-specific code, but there is no portable virtual key for `Fn`.

Source: [microsoft/PowerToys issue #3219](https://github.com/microsoft/PowerToys/issues/3219)

Implication:

- `Fn + right-click` cannot be promised as the default shortcut on Windows.
- The chord must be configurable.
- A practical default might be `Alt + right-click` or `Ctrl + Shift + right-click`, after checking conflicts with Live.

### Max for Live can read theme colors, not repaint Live

Cycling '74 documents `live.colors`, which lets Max for Live read colors from the active Ableton theme so Max devices can match the theme. This is a read-oriented integration. The documented Live Object Model does not provide arbitrary UI repainting.

Source: [Cycling '74 — live.colors](https://docs.cycling74.com/reference/live.colors)

Implication:

- Max for Live is not a solution for recoloring native Live UI elements.
- It may still be useful later as a reference for theme color names.

### Live 12 `.ask` differs from Live 10

Public Live 12 theme examples use XML shaped approximately like this:

```xml
<Ableton MajorVersion="5" MinorVersion="12.0_12049" SchemaChangeCount="3" Creator="Ableton Live 12" Revision="">
  <Theme>
    <ControlForeground Value="#6b6b6b" />
    <SurfaceArea Value="#141414" />
  </Theme>
</Ableton>
```

Community sources describe Live 12 `.ask` files as XML color tables and mention roughly 276 color entries plus nested meter palettes. Some file-format writing also claims that Ableton documents can be gzip-wrapped XML. These points conflict or may depend on source/version, so the real files on the target machine are authoritative.

Sources:

- [Live 12 theme example discussion](https://talk.dawheadz.com/t/3-methods-for-creating-modifying-themes-in-live-12-mac/22)
- [Live 12 theme editor project](https://github.com/SeatrrrSaturn/AbletonLiveThemeEditor)
- [Ableton file-format anatomy notes](https://hed0rah.github.io/audio_files_anatomy/ableton-anatomy.html)

Implication:

- Live 10 nested `<R Value="...">` knowledge must not be reused blindly.
- Any `.ask` integration must first inspect real Live 12 theme files and preserve their exact container format.
- Theme writing is optional fallback infrastructure, not the core product.

## Hard constraints

1. There is no documented supported API for recoloring arbitrary native Live UI controls at runtime.
2. UI Automation identifies controls; it does not expose their internal color-role mapping.
3. Overlay painting can visually cover a rectangle, but cannot truly change how Live draws text, icons, anti-aliased edges, or partial transparency.
4. DLL injection, memory patching, and executable modification may be unstable, brittle across updates, and unacceptable to users. They are outside the default design.
5. Accessibility coverage may depend on Live settings, screen reader state, view mode, device type, and plug-in windows.
6. Control identity across restarts is uncertain. Runtime ids are not stable persistent identifiers.

## Feasibility gates

Proceed to a prototype only if a real survey shows all of the following:

1. `AutomationElement.FromPoint` returns useful child elements rather than only the Live top-level window for a meaningful portion of the UI.
2. Bounding rectangles align closely with visible controls.
3. Enough target elements expose stable or reconstructable identity data.
4. Live's normal click behavior is not disturbed by the passive global hook.
5. A test overlay can track a control through scrolling, resizing, DPI scaling, and view changes well enough to be useful.

## Failure modes and fallback

| Failure | Fallback |
| --- | --- |
| UIA exposes only large surfaces | Surface-level painting only, or stop the project |
| Rectangles are accurate but identity is unstable | Session-local painting plus manual repair/relinking |
| Overlay alignment fails | No immediate painting; investigate theme-key writing instead |
| Only theme keys are practical | Build a click-assisted key mapper, but explicitly call it a fallback rather than the original goal |
| No stable approach exists | Stop and document the negative result |

## Open legal and support questions

- Whether overlaying another application's window is acceptable for the intended distribution context.
- Whether writing into Live's installation `Resources\Themes` directory requires elevation and survives updates.
- Whether user-library themes or installation-resource themes are the correct writable location on the target Live 12 edition.

These questions must be answered before packaging anything for other users.
