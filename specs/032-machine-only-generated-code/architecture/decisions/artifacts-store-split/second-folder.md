# D1 option A: Second folder on the store

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Data | `Storage/SystemPlaces.cs` [NEW] | `record SystemPlaces(string SystemFolder, string ArtifactsFolder)`; `ArtifactsFolder == SystemFolder` for This system's files. |
| Data | `Storage/ISystemFolderStore.cs` [CHANGED] | `Load(SystemPlaces)`, `Save(system, SystemPlaces, write, delete)`, `StampOf(SystemPlaces, planFiles)`; new `CodeArtifactsStorageIn(folderPath)` (reads only the system file), `HasCodeArtifacts(folder)`, `MoveCodeArtifacts(from, to)`, `DeleteCodeArtifacts(folder)`. |
| Data | `Storage/JsonSystemFolderStore.cs` [CHANGED] | `FilePathOf` sends code, flow, external package, package group and last-refresh items to `ArtifactsFolder`; `Load` reads those kinds from it only; `StampOf` stamps both folders. |
| Application | `Editing/OpenSystem.cs`, `Editing/SystemSessions.cs` [CHANGED] | Resolve `SystemPlaces` through `CodeArtifactsPlaces` before every load, save and stamp. |

## API contract change

None beyond the main design.

## Trade-offs

- ✅ One reader still sees the whole system, so every cross-file check stays as it is.
- ✅ Smallest change: one routing method and three signatures.
- ✅ Moving or deleting artifacts reuses the store's own folder names.
- ⚠️ `ISystemFolderStore` now knows about a folder that isn't the system folder; its name fits a bit
  less well.

## Class diagram

```mermaid
classDiagram
  class ISystemFolderStore {
    <<interface>>
    Load(SystemPlaces) [CHANGED]
    Save(system, SystemPlaces, write, delete) [CHANGED]
    StampOf(SystemPlaces, planFiles) [CHANGED]
    CodeArtifactsStorageIn(folder) [NEW]
    HasCodeArtifacts(folder) [NEW]
    MoveCodeArtifacts(from, to) [NEW]
    DeleteCodeArtifacts(folder) [NEW]
  }
  class SystemPlaces {
    <<record>>
    [NEW]
    SystemFolder
    ArtifactsFolder
  }
  class CodeArtifactsPlaces {
    [NEW]
    PlacesFor(systemFile, storage)
  }
  class OpenSystem
  OpenSystem --> CodeArtifactsPlaces
  OpenSystem --> ISystemFolderStore
  ISystemFolderStore ..> SystemPlaces
  CodeArtifactsPlaces ..> SystemPlaces
```

## Flow: open a system

```mermaid
flowchart LR
  subgraph App
    S[SystemSessions.Open]
  end
  subgraph Core
    P[CodeArtifactsPlaces.PlacesFor]
  end
  subgraph Data
    ST[ISystemFolderStore]
    F[(System folder)]
    M[(Code artifacts folder)]
  end
  S -->|CodeArtifactsStorageIn| ST --> F
  S --> P -->|SystemPlaces| S
  S -->|Load SystemPlaces| ST
  ST --> F
  ST -->|code, flows, packages, groups, refresh time| M
```
