# Option: Changed event says what changed

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Editing/SystemChangedEventArgs.cs` | [NEW] `Change: ISystemChange?` (null for save and code location) |
| Core | `Editing/OpenSystem.cs` | [CHANGED] `Changed` becomes `EventHandler<SystemChangedEventArgs>`; `Apply` passes the change |
| Core | `Editing/Changes/EditComponentChange.cs` | [CHANGED] exposes `CurrentId` and `Id` |
| View models | `ViewModels/SystemMapViewModel.cs`, `MainWindowViewModel.cs` | [CHANGED] handler signatures; on an `EditComponentChange` the map sets the new box's `PreviousKey` = `CurrentId` |
| View models | `ViewModels/ComponentBoxViewModel.cs` | [CHANGED] `PreviousKey: string?` |
| Views | `Map/MapCanvas.cs` | [CHANGED] a box with a `PreviousKey` takes that key's position |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ Works no matter where the ID change comes from.
- ✅ No guessing from which keys appeared.
- ⚠️ Changes Core's public event, its tests and the Core module doc for a screen-only need.
- ⚠️ The map has to know about one specific change type.

## Class diagram

```mermaid
classDiagram
  class OpenSystem {
    Changed: EventHandler~SystemChangedEventArgs~ [CHANGED]
    Apply(change)
  }
  class SystemChangedEventArgs {
    [NEW]
    Change: ISystemChange?
  }
  class EditComponentChange {
    CurrentId [NEW]
    Id [NEW]
  }
  class SystemMapViewModel {
    ReloadBoxes(args) [CHANGED]
  }
  OpenSystem --> SystemChangedEventArgs
  SystemMapViewModel --> OpenSystem
  SystemMapViewModel ..> EditComponentChange
```

## Flow: rename a component and change its ID

```mermaid
flowchart TB
  U((Architect)) -->|Rename| VM
  subgraph VM_[View models]
    VM[SystemMapViewModel.RenameComponent]
    DLG[ComponentDialogViewModel.ForRename]
    R[ReloadBoxes: change is EditComponentChange<br/>→ new box PreviousKey = CurrentId]
  end
  subgraph View
    MC[MapCanvas: spot moves<br/>PreviousKey → Key]
  end
  subgraph Core
    OS[OpenSystem.Apply<br/>Changed with the change]
  end
  VM --> DLG -->|ok| OS -->|Changed args| R --> MC
```
