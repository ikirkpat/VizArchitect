# D2 option A: one open call that carries the way

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `ViewModels/OpenWay.cs` | [NEW] enum `InPlace`, `NewTabBehind`, `NewTabInFront`, `NewWindow` |
| View models | `ViewModels/MapPlace.cs` | [NEW] record: kind (World, System, Component, Code, Flow) + component ID / `CodeScopeRef` / member `CodeBoxRef`; `Above()` for the nearest place up |
| View models | `ViewModels/MapNavigator.cs` | [NEW] one per window: `Open(MapPlace, OpenWay, arrival)`; in place → active tab goes there; new tab → `MapTabsViewModel.OpenTab`; new window → `AppSessionViewModel.OpenWindow` |
| View models | `MapLevelViewModel` and each level | [CHANGED] the open delegates take `(target, OpenWay)`; `OpenBoxCommand` takes a `BoxOpenRequest(box, way)`; box menus get Open in New Tab and Split to New Window |
| View models | `SystemMapViewModel` | [CHANGED] `JumpTo`, `ShowThread`, `GoTo` take a way; breadcrumbs' menus; Back/Forward and the back list take a way |
| View models | `FindDialogViewModel`, `PlanChangesViewModel`, `PlanCommentsViewModel` | [CHANGED] hand back the way with the pick |
| Views | `Map/MapCanvas.cs` | [CHANGED] works out the way from button and modifiers (`Map/OpenGesture.cs` [NEW], unit tested) |
| Views | Find, change list, comments list, back/forward, breadcrumbs | [CHANGED] middle-click and Ctrl / Ctrl+Shift clicks; context menus |

## Trade-offs

- ✅ One place for the "switch to the tab" rule and its exceptions.
- ✅ Each opening place only learns to pass a way along.
- ✅ `OpenGesture` is plain logic and easy to test.
- ⚠️ Every open delegate's signature changes, so many constructor call sites change.

## Class diagram

```mermaid
classDiagram
  class OpenWay { <<enum>> InPlace NewTabBehind NewTabInFront NewWindow }
  class MapPlace { [NEW] Kind; ComponentId; Scope; Member; Above() }
  class MapNavigator { [NEW] Open(place, way, arrival) }
  class MapTabsViewModel { OpenTab(place, isInFront) ActivateOpen(place) }
  class AppSessionViewModel { OpenWindow(from, place) }
  class OpenGesture { [NEW] WayOf(button, modifiers, clickCount) }
  MapLevelViewModel --> MapNavigator : open(place, way)
  SystemMapViewModel --> MapNavigator
  MapNavigator --> MapTabsViewModel
  MapNavigator --> AppSessionViewModel
  MapCanvas --> OpenGesture
```

## Flow: open a box from the map

```mermaid
flowchart TB
  subgraph Views
    G["double / middle / Ctrl / Ctrl+Shift click"] --> OG["OpenGesture.WayOf → way"]
  end
  subgraph VM["View models"]
    L["Level.OpenBox(box, way) → MapPlace"]
    N{"MapNavigator: way"}
    T["active tab navigates (history.Visit)"]
    S{"already open in a tab here?"}
    SW["switch to that tab"]
    NT["MapTabsViewModel.OpenTab(place, isInFront)"]
    NW["Session.OpenWindow(copy of window, place)"]
  end
  OG --> L --> N
  N -- InPlace --> T
  N -- NewTab* --> S
  S -- yes --> SW
  S -- no --> NT
  N -- NewWindow --> NW
```
