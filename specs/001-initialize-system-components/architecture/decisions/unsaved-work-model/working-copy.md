# Option: One working copy

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Systems/OpenSystem.cs` | [NEW] holds one `SoftwareSystem`, the folder path (empty until first save), and `HasUnsavedChanges`. Each change method changes the system, sets the flag, raises `Changed`. `Save` writes the system, then clears the flag |
| App | `ViewModels/MainWindowViewModel.cs` | Title mark and Save's enabled state read `HasUnsavedChanges` |

## API contract change

None.

## Trade-offs

- ✅ Least memory: only the open system, which the map needs anyway.
- ✅ Least code; easy to test.
- ✅ After a save there is nothing extra to free.
- ⚠️ Changing something and changing it back still counts as unsaved.
- ⚠️ Every save writes the whole system; fine now, worth revisiting when systems hold thousands of
  types.
- ⚠️ No undo (not asked for).

## Class diagram (components and save)

```mermaid
classDiagram
  class OpenSystem {
    System: SoftwareSystem
    FolderPath: string?
    HasUnsavedChanges: bool
    Changed: event
    AddComponent(name, description)
    RenameComponent(id, name)
    RemoveComponent(id)
    Save(folderPath?) Task
  }
  class SoftwareSystem
  class ISystemFolderStore {
    <<interface>>
  }
  OpenSystem --> SoftwareSystem
  OpenSystem --> ISystemFolderStore
```

## Flow (add a component, then save)

```mermaid
flowchart LR
  subgraph App
    VM[SystemMapViewModel]
  end
  subgraph Core
    OS[OpenSystem]
    SS[SoftwareSystem]
    ST[ISystemFolderStore]
  end
  VM -->|AddComponent| OS --> SS
  OS -->|flag set, Changed| VM
  VM -->|Save| OS -->|whole system| ST
  OS -->|flag cleared, Changed| VM
```
