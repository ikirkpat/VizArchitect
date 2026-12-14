# D3: How does a tab drag between windows, Chrome style?

## Decision (2026-12-14)

Decided: A. Pointer drag with a live window ([pointer-drag.md](pointer-drag.md)).

## What this decision is solving

Tabs are reordered by dragging along the tab bar, and they come off it once dragged a few
millimeters away, become their own window that follows the pointer, and join another window's
tab bar when dropped on it (request 8, 9, 10). It should look like Chrome's tab bar (non-functional
requirements).

| Today | Where |
|---|---|
| No tabs and no second window | `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml:18` |
| The map tells a drag from a click with a small threshold class | `Map/LinkGesture.cs` |
| Animations that must stay smooth go through the compositor | `Views/LoadingStrip.cs`; desktop conventions, "Animations…" |

## What's fixed whatever is picked

- The tab bar is a custom control in `Views/` (`MapTabBar`), bound to `MapTabsViewModel`.
- Reordering inside one bar slides the other tabs aside with a short animation.
- Where a drop lands (before or after the tab under the pointer, from its halves) and when a drag
  becomes a detach (about 5 mm off the bar, at 96 device-independent pixels per inch) are worked
  out in plain, unit-tested classes in `Map/` (`TabDropSpot`, `TabDetachRule`).
- The moved tab keeps its history and view, and takes on the receiving window's View choices.
- The primary window's last tab can't come off.

## The question

> "Should the tab bar run the whole drag itself with the pointer, moving a real new window under
> it as Chrome does, or should it use Avalonia's drag-and-drop?"

## Why it matters

The request asks for Chrome's feel: the detached tab turns into a window that moves with the
pointer, and other bars open a gap as it hovers. The desktop conventions put pointer handling in
custom-drawn controls and the math in plain classes in `Map/` (`conventions.md`, "Views"). Both
options fit them. They differ in how close they get to Chrome and how much they depend on each
platform's drag-and-drop.

## Options

| Option | File | Summary |
|---|---|---|
| A. Pointer drag with a live window | [pointer-drag.md](pointer-drag.md) | the bar keeps the pointer captured; off the bar, the tab becomes a real window moved with the pointer; an app-wide `TabDragCoordinator` finds the bar under it |
| B. Avalonia drag-and-drop | [platform-drag-drop.md](platform-drag-drop.md) | `DragDrop.DoDragDrop` with the tab's ID; bars are drop targets; a drop outside makes the window |

## Recommendation

**A.** It's the only one that gives Chrome's look: a window under the pointer while you drag, and
gaps that open live in the bar it's over. B would be better if dragging tabs to other apps (or
other app instances) mattered. The request only moves tabs between this app's windows.
