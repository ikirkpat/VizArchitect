# Option: A canvas per level

## Changes

| Layer | Files | Change |
|---|---|---|
| Views | `Views/SystemMapView.axaml(.cs)` | [CHANGED] a `Panel` holding one `MapCanvas` per level visited; the code-behind adds a canvas the first time a level is shown, shows only the current one, resets the new canvas's view when going deeper, and drops all canvases when the map's data context changes |
| Views | `Map/MapCanvas.cs` | [CHANGED] `BoxOpenCommand` only; keeps resetting on a new `Boxes` collection, which now only happens when its canvas is created |
| View models | `ViewModels/MapLevelViewModel.cs` | `Depth` (System 0, Component 1) |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ `MapCanvas` keeps almost its current shape.
- ⚠️ One live control per level visited; menus and key bindings are set on each one.
- ⚠️ Level switching and cleanup move into `SystemMapView`'s code-behind, beyond the "wiring only"
  the conventions allow for code-behind.
- ⚠️ UI tests have to find the visible canvas among several.

## Class diagram

```mermaid
classDiagram
  class SystemMapView {
    canvases by level [NEW]
    ShowLevel(level) [NEW]
  }
  class MapCanvas {
    Boxes
    SelectedBox
    BoxOpenCommand [NEW]
  }
  class MapLevelViewModel {
    Boxes
    SelectedBox
    Depth
  }
  SystemMapView --> MapCanvas : one per level
  MapCanvas --> MapLevelViewModel
```

## Flow: drill in, then back up

```mermaid
flowchart TB
  U((Architect)) -->|open a component| A
  subgraph View
    A[SystemMapView.ShowLevel component level]
    B{canvas exists?}
    C[create MapCanvas for it]
    D[hide others, show it,<br/>deeper: reset its view]
    E[SystemMapView.ShowLevel system level<br/>show its canvas as it was]
  end
  A --> B
  B -->|no| C --> D
  B -->|yes| D
  U -->|click system breadcrumb| E
```
