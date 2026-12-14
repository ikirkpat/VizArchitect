# D2 option B: a command per destination

## Changes

| Layer | File | Change |
|---|---|---|
| View models | each level | [CHANGED] `OpenInNewTabCommand`, `OpenInBackgroundTabCommand`, `SplitToNewWindowCommand` beside `OpenBoxCommand`, each raising its own event |
| View models | `SystemMapViewModel` | [CHANGED] `JumpToInNewTab`, `JumpToInNewWindow`, `ShowThreadInNewTab`, …; breadcrumbs' commands per destination |
| View models | lists | [CHANGED] three commands per row |
| View models | `MapTabsViewModel` | [NEW] subscribes to every level's events |
| Views | `Map/MapCanvas.cs` | [CHANGED] `BoxOpenInNewTabCommand`, `BoxSplitCommand` properties beside `BoxOpenCommand` |

## Trade-offs

- ✅ Each command is simple and shows up directly in a menu.
- ⚠️ About 20 new commands and events with the same shape.
- ⚠️ The "switch to the tab" rule must be called from each one.
- ⚠️ Adding another way later means another command everywhere.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel {
    OpenBoxCommand
    OpenInNewTabCommand [NEW]
    OpenInBackgroundTabCommand [NEW]
    SplitToNewWindowCommand [NEW]
    NewTabRequested [NEW]
    NewWindowRequested [NEW]
  }
  class MapTabsViewModel { [NEW] }
  MapTabsViewModel ..> MapLevelViewModel : listens to each
```

## Flow: open a box from the map

```mermaid
flowchart TB
  G["Ctrl+double-click"] --> C["Canvas.BoxOpenInNewTabCommand"] --> L["Level.OpenInNewTab → NewTabRequested"]
  L --> T["MapTabsViewModel: already open? switch : add tab"]
  G2["Ctrl+Shift+double-click"] --> C2["Canvas.BoxSplitCommand"] --> L2["Level.SplitToNewWindow → NewWindowRequested"] --> W["Session.OpenWindow"]
```
