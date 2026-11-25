# Option: One map view model

## Changes

| Layer | Files | Change |
|---|---|---|
| View models | `ViewModels/SystemMapViewModel.cs` | [CHANGED] adds `ShownComponentId` (null = System level), `Breadcrumbs`, `OpenComponent`, `GoToSystemLevel`, and the Add / Edit / Rename / Edit Code / Remove build unit commands; `ReloadBoxes` fills component or build unit boxes depending on the level; `EmptyHint` picks its text by level |
| View models | `ViewModels/ComponentBoxViewModel.cs` → `MapBoxViewModel.cs` | [CHANGED] renamed; `ComponentId` becomes `Id` |
| View models | `ViewModels/BreadcrumbViewModel.cs` | [NEW] text, command, is current |
| Views | `Views/SystemMapView.axaml` | [CHANGED] four fixed menus (component map / box, build unit map / box), shown by `IsSystemLevel`; Delete and Backspace bound to a `RemoveSelectedCommand` that picks by level; breadcrumbs row; empty hint |
| Views | `Map/MapCanvas.cs` | [CHANGED] `BoxOpenCommand` on double-click |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ No new base class; menus stay as fixed XAML with `{x:Static}` text.
- ✅ Fewer files today.
- ⚠️ Every command checks or depends on the level; `SystemMapViewModel` roughly doubles and keeps
  growing with each new level.
- ⚠️ Menus are picked by visibility bindings, which gets awkward with a third level.
- ⚠️ Harder to test one level's rules without the other's.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel {
    ShownComponentId: ItemId?
    IsSystemLevel
    Boxes: MapBoxViewModel[]
    SelectedBox
    Breadcrumbs
    EmptyHint
    component commands
    build unit commands [NEW]
    OpenComponent(id) [NEW]
    GoToSystemLevel [NEW]
    RemoveSelected [NEW]
  }
  class MapBoxViewModel {
    Id, Key, Name, PreviousKey
  }
  class BreadcrumbViewModel {
    Text, Command, IsCurrent
  }
  SystemMapViewModel --> MapBoxViewModel
  SystemMapViewModel --> BreadcrumbViewModel
```

## Flow: drill into a component

```mermaid
flowchart TB
  U((Architect)) -->|double-click a box,<br/>or Open in its menu| C
  subgraph View
    C[MapCanvas: BoxOpenCommand box]
    V[SystemMapView: build unit menus visible]
  end
  subgraph VM["View models"]
    M[SystemMapViewModel.OpenComponent<br/>ShownComponentId = id, ReloadBoxes]
  end
  C --> M --> V
```
