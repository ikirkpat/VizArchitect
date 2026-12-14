# D3 option B: Avalonia drag-and-drop

## Changes

| Layer | File | Change |
|---|---|---|
| Views | `Views/MapTabBar.axaml(.cs)` | [NEW] a `TabStrip`-like bar; starts `DragDrop.DoDragDrop` with a data object holding the tab's ID once the drag passes the threshold |
| Views | each bar | [NEW] `DragOver` / `Drop` handlers: work out the index, ask `MapTabsViewModel.Insert` |
| Views | `MainWindow.axaml.cs` | [CHANGED] a drop that lands nowhere (`DragDropEffects.None`) asks the session for a new window at the pointer |
| Views | `Map/TabDropSpot.cs` | [NEW] as in A |

## Trade-offs

- ✅ Less custom pointer code; the platform draws the drag.
- ⚠️ No window follows the pointer: the OS shows a small drag image, not Chrome's feel.
- ⚠️ Drag-and-drop support differs on Linux (X11 vs Wayland) and drops outside every window
  aren't always reported, so detaching can be unreliable.
- ⚠️ Moving the only tab of a secondary window can't move that window.

## Class diagram

```mermaid
classDiagram
  class MapTabBar { [NEW] DragOver(); Drop() }
  class TabDropSpot { [NEW] IndexAt() }
  MapTabBar --> TabDropSpot
  MapTabBar --> MapTabsViewModel
  MainWindow --> AppSessionViewModel : drop outside → new window
```

## Flow: drag a tab

```mermaid
flowchart TB
  P["press + move past threshold"] --> DD["DragDrop.DoDragDrop(tab id)"]
  DD --> O{"over a bar?"}
  O -- yes --> I["Drop → Insert(tab, index)"]
  O -- no --> N["effects None → Session.SplitToNewWindow at pointer"]
```
