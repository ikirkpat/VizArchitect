# D2 option A: The store clears the old file

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Storage/JsonSystemFolderStore.cs` | `FilePathOf(TheSystem)` → `<folder>/<system.Id>.vas`; after writing it, `ClearOtherSystemFiles` deletes every other `*.vas` at the folder's top |
| Core | `Storage/ISystemFolderStore.cs` | `Save`'s doc says writing the system's file leaves it the folder's only `.vas` file |
| Core | `Editing/Changes/*` | No change |

## API contract change

None.

## Trade-offs

- ✅ Renames a hand-named file too (OQ3), so the file always ends up named after the ID once the
  system's file is next written.
- ✅ Writes before it deletes: a failure part-way leaves two `.vas` files, which open refuses with
  a clear message; the system isn't lost.
- ✅ No change class changes; the naming rule stays a storage detail.
- ⚠️ A save deletes a file no change listed (only `.vas` files at the top, and only when the system's
  file is written).
- ⚠️ A second `.vas` file someone drops in while the system is open is deleted at the next save that
  writes the system's file.

## Class diagram

```mermaid
classDiagram
  class ISystemFolderStore {
    <<interface>>
    Save(system, folder, writes, deletes) CHANGED doc
  }
  class JsonSystemFolderStore {
    SystemFileExtension = SystemFileFormat.Extension
    FilePathOf(folder, system, item) CHANGED
    ClearOtherSystemFiles(folder, keptPath) NEW
  }
  ISystemFolderStore <|.. JsonSystemFolderStore
  OpenSystem --> ISystemFolderStore
  EditSystemDetailsChange ..> ItemRef : TheSystem
```

## Flow: change the system's ID, then save (3)

```mermaid
flowchart LR
  subgraph App[App]
    E[Edit system ID] --> S[Save]
  end
  subgraph Core[Core]
    E --> C[EditSystemDetailsChange: writes TheSystem]
    S --> OS[OpenSystem.Save]
    OS --> W["store: write new-id.vas"]
    W --> X["store: delete other .vas files"]
  end
  subgraph Disk[System folder]
    W --> N[(new-id.vas)]
    X --> O[(old-id.vas deleted)]
  end
```
