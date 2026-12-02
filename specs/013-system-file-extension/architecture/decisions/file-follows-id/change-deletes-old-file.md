# D2 option B: The ID change lists the old file to delete

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Storage/ItemRef.cs` | New `ForSystemFile(ItemId systemId)`: the system's file under a given ID, used only to delete it |
| Core | `Storage/JsonSystemFolderStore.cs` | `FilePathOf(TheSystem)` → `<system.Id>.vas`; `FilePathOf(ForSystemFile(id))` → `<id>.vas` |
| Core | `Editing/Changes/EditSystemDetailsChange.cs` | With a new ID, `FilesToDelete = [ForSystemFile(previousId)]` |

## API contract change

None.

## Trade-offs

- ✅ Follows the documented pattern exactly: the change names every file the save touches.
- ⚠️ A hand-named file (`my-system.vas`, allowed by OQ3) is never deleted: the first ID change
  writes `new-id.vas` beside it, and the folder can't be opened any more.
- ⚠️ A save deletes before it writes, so a failure between the two leaves no `.vas` file and the
  folder isn't a system folder any more, unless the store's order changes for this one file.
- ⚠️ A→B→A before one save deletes `a.vas` and writes it again; this works only because of the
  delete-then-write order.

## Class diagram

```mermaid
classDiagram
  class ItemRef {
    TheSystem
    ForSystemFile(systemId) NEW
  }
  class EditSystemDetailsChange {
    FilesToDelete CHANGED
  }
  class JsonSystemFolderStore {
    FilePathOf(folder, system, item) CHANGED
  }
  EditSystemDetailsChange ..> ItemRef
  JsonSystemFolderStore ..> ItemRef
```

## Flow: change the system's ID, then save (3)

```mermaid
flowchart LR
  subgraph App[App]
    E[Edit system ID] --> S[Save]
  end
  subgraph Core[Core]
    E --> C["EditSystemDetailsChange: write TheSystem, delete ForSystemFile(old)"]
    S --> OS[OpenSystem.Save]
    OS --> X["store: delete old-id.vas"]
    X --> W["store: write new-id.vas"]
  end
  subgraph Disk[System folder]
    X --> O[(old-id.vas deleted)]
    W --> N[(new-id.vas)]
  end
```
