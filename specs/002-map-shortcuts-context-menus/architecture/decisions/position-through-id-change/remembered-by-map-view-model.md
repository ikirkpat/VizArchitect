# Option: Remembered by the map view model

## Changes

| Layer | Files | Change |
|---|---|---|
| View models | `ViewModels/SystemMapViewModel.cs` | [CHANGED] `EditComponent` and `RenameComponent` set `editedBoxKey` before the dialog and clear it after; `ReloadBoxes` sets `PreviousKey` = the edited key on the one new box if the edited key is gone |
| View models | `ViewModels/ComponentBoxViewModel.cs` | [CHANGED] `PreviousKey: string?` |
| Views | `Map/MapCanvas.cs` | [CHANGED] a box with a `PreviousKey` takes that key's position |
| Core | none | — |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ App only; Core and its tests don't change.
- ✅ Follows "reload on `Changed`": the reload does the move, not the command.
- ⚠️ Only works for ID changes started from the map. A later feature that changes IDs elsewhere
  needs the other option.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel {
    editedBoxKey [NEW]
    EditComponent() [CHANGED]
    RenameComponent() [NEW]
    ReloadBoxes() [CHANGED]
  }
  class ComponentBoxViewModel {
    Key
    PreviousKey [NEW]
  }
  class MapCanvas {
    positions by key
  }
  SystemMapViewModel --> ComponentBoxViewModel
  MapCanvas --> ComponentBoxViewModel
```

## Flow: rename a component and change its ID

```mermaid
flowchart TB
  U((Architect)) -->|Rename| VM
  subgraph VM_[View models]
    VM[SystemMapViewModel.RenameComponent<br/>notes editedBoxKey]
    DLG[ComponentDialogViewModel.ForRename]
    R[ReloadBoxes: edited key gone,<br/>new box PreviousKey = edited key]
  end
  subgraph View
    MC[MapCanvas: spot moves<br/>PreviousKey → Key]
  end
  subgraph Core
    OS[OpenSystem.Apply EditComponentChange]
  end
  VM --> DLG -->|ok| OS -->|Changed| R --> MC
  DLG -->|done| CLR[editedBoxKey cleared]
```
