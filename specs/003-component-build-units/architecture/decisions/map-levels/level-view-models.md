# Option: A view model per level

## Changes

| Layer | Files | Change |
|---|---|---|
| View models | `ViewModels/MapLevelViewModel.cs` | [NEW] abstract base: `Boxes`, `SelectedBox`, `MapMenuItems`, `BoxMenuItems`, `EmptyHint`, `IsEmpty`, `Depth`, `OpenBoxCommand`, `RemoveSelectedCommand`, `Reload(change)` |
| View models | `ViewModels/SystemLevelViewModel.cs` | [NEW] component boxes and the Add / Open / Edit / Rename / Remove component commands, moved from `SystemMapViewModel` |
| View models | `ViewModels/ComponentLevelViewModel.cs` | [NEW] build unit boxes for one component and the Add / Edit / Rename / Edit Code / Remove build unit commands |
| View models | `ViewModels/SystemMapViewModel.cs` | [CHANGED] keeps status bar and system buttons; adds `Level`, `Breadcrumbs`, `OpenComponent(id)`, `GoToSystemLevel`; caches one `ComponentLevelViewModel` per component |
| View models | `ViewModels/MapMenuItemViewModel.cs`, `BreadcrumbViewModel.cs` | [NEW] a menu entry (header, command) and a breadcrumb (text, command, is current) |
| View models | `ViewModels/ComponentBoxViewModel.cs` → `MapBoxViewModel.cs` | [CHANGED] renamed; `ComponentId` becomes `Id` |
| Views | `Views/SystemMapView.axaml` | [CHANGED] breadcrumbs row; menus bound to `Level.MapMenuItems` / `Level.BoxMenuItems`; keys bound to `Level.RemoveSelectedCommand`; empty hint over the canvas |
| Views | `Map/MapCanvas.cs` | [CHANGED] `BoxOpenCommand` on double-click |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ Each level's commands are in their own class; later levels add a class, not branches.
- ✅ `SystemMapViewModel` gets smaller: it keeps only what's on every level.
- ✅ Each level view model is unit tested on its own with `ScriptedDialogService`.
- ⚠️ Menus become data (`MapMenuItemViewModel`), so their text comes from `MapText` in the view
  model instead of `{x:Static}` in XAML.
- ⚠️ A base class and two new small view models to learn.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel {
    Level: MapLevelViewModel
    Breadcrumbs
    StatusText, CodeLocationText
    EditSystemDetailsCommand, SetCodeLocationCommand
    OpenComponent(id)
    GoToSystemLevelCommand
  }
  class MapLevelViewModel {
    <<abstract>>
    Boxes: MapBoxViewModel[]
    SelectedBox
    MapMenuItems, BoxMenuItems
    EmptyHint, IsEmpty
    Depth
    OpenBoxCommand
    RemoveSelectedCommand
    Reload(change)
  }
  class SystemLevelViewModel {
    Add / Open / Edit / Rename / Remove component
  }
  class ComponentLevelViewModel {
    ComponentId
    Add / Edit / Rename / Edit Code / Remove build unit
  }
  class MapBoxViewModel {
    Id, Key, Name, PreviousKey
  }
  class MapMenuItemViewModel {
    Header, Command
  }
  class BreadcrumbViewModel {
    Text, Command, IsCurrent
  }
  SystemMapViewModel --> MapLevelViewModel
  SystemMapViewModel --> BreadcrumbViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> MapMenuItemViewModel
```

## Flow: drill into a component

```mermaid
flowchart TB
  U((Architect)) -->|double-click a box,<br/>or Open in its menu| C
  subgraph View
    C[MapCanvas: BoxOpenCommand box]
    V[SystemMapView: Level changes<br/>canvas, menus, hint follow]
  end
  subgraph VM["View models"]
    O[SystemLevelViewModel.OpenBox]
    M[SystemMapViewModel.OpenComponent id<br/>cached or new ComponentLevelViewModel]
    B[Breadcrumbs: system, component]
  end
  C --> O --> M --> B
  M --> V
```
