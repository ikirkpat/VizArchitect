# D1 option B: Own port for code artifacts

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Data | `Storage/ICodeArtifactsStore.cs` [NEW] | `Load(folder) → CodeArtifacts`, `Save(system, folder, write, delete)`, `StampOf(folder)`, `Has`, `Move`, `Delete`. |
| Data | `Storage/JsonCodeArtifactsStore.cs` [NEW] | Moves the code, flow, external package, package group and refresh-time reading and writing out of `JsonSystemFolderStore`. |
| Data | `Storage/CodeArtifacts.cs` [NEW] | What was read: code per build unit, packages, groups, refresh time. |
| Data | `Storage/JsonSystemFolderStore.cs` [CHANGED] | Stops reading and writing artifacts; `Load` returns a system without them. |
| Domain | `Systems/SoftwareSystem.cs` [CHANGED] | A way to restore code artifacts onto a loaded system (`WithCodeArtifacts`). |
| Application | `Editing/OpenSystem.cs`, `Editing/SystemSessions.cs` [CHANGED] | Load both stores, merge them, split each save's item list between them, stamp both. |
| Startup | `ApiAdapters/ServiceCollectionExtensions.cs` [CHANGED] | Register `ICodeArtifactsStore`. |

## API contract change

None beyond the main design.

## Trade-offs

- ✅ Each store owns one place; names stay accurate.
- ✅ Artifacts could later move to another kind of storage without touching the system folder store.
- ⚠️ Load-time checks that span both (a code file whose build unit isn't in the system, a flows
  folder with no code file, package group homes) move into the merge step.
- ⚠️ Every save splits one item list across two stores, and a failure part-way spans two writers.
- ⚠️ Much more code moves (about half of `JsonSystemFolderStore`).

## Class diagram

```mermaid
classDiagram
  class ISystemFolderStore {
    <<interface>>
    Load(folder) [CHANGED: no artifacts]
    Save(system, folder, write, delete) [CHANGED]
    CodeArtifactsStorageIn(folder) [NEW]
  }
  class ICodeArtifactsStore {
    <<interface>>
    [NEW]
    Load(folder) CodeArtifacts
    Save(system, folder, write, delete)
    StampOf(folder)
    Has(folder)
    Move(from, to)
    Delete(folder)
  }
  class SoftwareSystem {
    WithCodeArtifacts(CodeArtifacts) [NEW]
  }
  class OpenSystem
  OpenSystem --> ISystemFolderStore
  OpenSystem --> ICodeArtifactsStore
  OpenSystem --> SoftwareSystem
```

## Flow: open a system

```mermaid
flowchart LR
  subgraph App
    S[SystemSessions.Open]
  end
  subgraph Data
    ST[ISystemFolderStore]
    AS[ICodeArtifactsStore]
    F[(System folder)]
    M[(Code artifacts folder)]
  end
  subgraph Domain
    SS[SoftwareSystem.WithCodeArtifacts]
  end
  S -->|Load| ST --> F
  S -->|Load| AS --> M
  S --> SS
```
