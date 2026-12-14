# D3 option A: the tab bar runs the drag, with a live window

## Changes

| Layer | File | Change |
|---|---|---|
| Views | `Views/MapTabBar.cs` | [NEW] custom control: draws tabs (name, unsaved mark, ×), "+" button; press, drag, release; slide-aside animation; middle-click and context menu |
| Views | `Views/TabDragCoordinator.cs` | [NEW] one per app, built in startup: knows each window's bar and its screen bounds; finds the bar under a screen point; drives the drag once it leaves a bar |
| Views | `Map/TabDropSpot.cs`, `Map/TabDetachRule.cs` | [NEW] plain math, unit tested: insert index from x and tab bounds; detach once 5 mm off the bar |
| View models | `MapTabsViewModel` | [CHANGED] `Move(tab, index)`, `TakeOut(tab)`, `Insert(tab, index)` |
| View models | `AppSessionViewModel` | [CHANGED] `SplitToNewWindow(tab, from, screenPoint)` makes a window with that tab and copies of the window's View state |
| Views | `MainWindow.axaml.cs` | [CHANGED] registers its bar with the coordinator; moves itself while it's the dragged window |

## Trade-offs

- ✅ Looks and feels like Chrome: the window follows the pointer, gaps open live.
- ✅ No dependence on each platform's drag-and-drop support.
- ✅ The drop and detach math is plain and tested.
- ⚠️ Screen coordinates differ by platform (window frames, scaling), so it needs a check on
  Linux (X11 and Wayland, where a window can't place itself) and Windows. On Wayland the new
  window opens where the compositor puts it, and joining uses the pointer over the bar.
- ⚠️ More custom drawing code than a stock `TabControl`.

## Class diagram

```mermaid
classDiagram
  class MapTabBar { [NEW] Tabs; drag state }
  class TabDragCoordinator { [NEW] Register(bar, window); BarAt(screenPoint); Drag(tab) }
  class TabDropSpot { [NEW] IndexAt(x, tabBounds) }
  class TabDetachRule { [NEW] IsDetached(offset, scaling) }
  class MapTabsViewModel { Move(); TakeOut(); Insert() }
  class AppSessionViewModel { SplitToNewWindow(tab, from, point) }
  MapTabBar --> TabDragCoordinator
  MapTabBar --> TabDropSpot
  MapTabBar --> TabDetachRule
  MapTabBar --> MapTabsViewModel
  TabDragCoordinator --> AppSessionViewModel
```

## Flow: drag a tab

```mermaid
flowchart TB
  P["press on tab, capture pointer"] --> M["move"]
  M --> D{"TabDetachRule: 5 mm off bar?"}
  D -- no --> RO["TabDropSpot → slide tabs → Move(tab, index) on release"]
  D -- yes --> L{"only tab of a secondary window?"}
  L -- yes --> MV["move that window with the pointer"]
  L -- no, primary's last --> NO["stays in the bar"]
  L -- no --> SP["Session.SplitToNewWindow → window under the pointer"]
  MV --> O{"over another bar? (Coordinator.BarAt)"}
  SP --> O
  O -- yes --> J["gap opens; on release Insert(tab, index), close emptied window"]
  O -- no --> DR["on release the window stays where dropped"]
```
