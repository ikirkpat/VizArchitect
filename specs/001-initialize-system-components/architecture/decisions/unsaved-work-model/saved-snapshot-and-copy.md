# Option: Saved copy and working copy

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Systems/OpenSystem.cs` | [NEW] holds the last-saved `SoftwareSystem` and a working copy. `HasUnsavedChanges` compares them. `Save` writes the working copy and replaces the saved copy with a fresh copy of it |
| Core | `Systems/SoftwareSystem.cs` | Needs deep copy and equality |

## API contract change

None.

## Trade-offs

- ✅ Changing something and changing it back clears the unsaved mark.
- ⚠️ Two full copies in memory at all times, against the design input.
- ⚠️ Comparing large systems on every change gets slow.
- ⚠️ Deep copy and equality to keep correct on every model class.

## Class diagram (components and save)

```mermaid
classDiagram
  class OpenSystem {
    Saved: SoftwareSystem
    Working: SoftwareSystem
    HasUnsavedChanges: bool
    AddComponent(name, description)
    Save(folderPath?) Task
  }
  class SoftwareSystem {
    Copy() SoftwareSystem
    Equals(other) bool
  }
  OpenSystem --> SoftwareSystem
```

## Flow (add a component, then save)

```mermaid
flowchart LR
  subgraph App
    VM[SystemMapViewModel]
  end
  subgraph Core
    OS[OpenSystem]
    W[Working copy]
    SV[Saved copy]
    ST[ISystemFolderStore]
  end
  VM -->|AddComponent| OS --> W
  OS -->|compare| SV
  VM -->|Save| OS -->|working| ST
  OS -->|copy working into saved| SV
```
