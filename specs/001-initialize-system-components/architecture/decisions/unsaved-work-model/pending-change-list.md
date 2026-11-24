# Option: Pending change list

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Systems/OpenSystem.cs` | [NEW] holds the last-saved `SoftwareSystem` and a list of pending changes. Reads apply the list on top. `Save` writes the result, makes it the saved system, empties the list |
| Core | `Systems/Changes/ISystemChange.cs` and one class per change (`AddComponentChange`, `RenameComponentChange`, …) | [NEW] |
| App | `ViewModels/MainWindowViewModel.cs` | Title mark and Save read "list is not empty" |

## API contract change

None.

## Trade-offs

- ✅ Freeing memory after a save is literal: the list is emptied.
- ✅ Opens the door to undo and to writing only what changed.
- ⚠️ One class per kind of change, now and for every later feature.
- ⚠️ Every read has to apply pending changes, or keep a merged copy (which is two copies again).

## Class diagram (components and save)

```mermaid
classDiagram
  class OpenSystem {
    Saved: SoftwareSystem
    Pending: List~ISystemChange~
    HasUnsavedChanges: bool
    Apply(change)
    Save(folderPath?) Task
  }
  class ISystemChange {
    <<interface>>
    ApplyTo(system)
  }
  class AddComponentChange
  class RenameComponentChange
  class RemoveComponentChange
  ISystemChange <|.. AddComponentChange
  ISystemChange <|.. RenameComponentChange
  ISystemChange <|.. RemoveComponentChange
  OpenSystem --> ISystemChange
```

## Flow (add a component, then save)

```mermaid
flowchart LR
  subgraph App
    VM[SystemMapViewModel]
  end
  subgraph Core
    OS[OpenSystem]
    L[Pending list]
    ST[ISystemFolderStore]
  end
  VM -->|AddComponentChange| OS --> L
  VM -->|Save| OS -->|saved + pending| ST
  OS -->|empty list, Changed| VM
```
