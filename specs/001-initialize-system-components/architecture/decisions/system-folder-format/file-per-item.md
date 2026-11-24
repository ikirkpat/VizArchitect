# Option: One file per item

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Storage/JsonSystemFolderStore.cs` | [NEW] reads and writes the index plus one file per component; deletes files of removed components |
| Core | `Storage/SystemIndexDocument.cs`, `Storage/ComponentDocument.cs` | [NEW] |
| Folder | `system.json` | `formatVersion`, `id`, `name`, `description`, `lastRefreshedAt` |
| Folder | `components/<component-id>.json` | `id`, `name`, `description` |

## API contract change

None.

## Trade-offs

- ✅ Changes to different components never clash in git.
- ✅ Saving can write only what changed.
- ⚠️ Thousands of small files once code is read (one per type and member), slow to open and to
  commit.
- ⚠️ Saving has to delete files for removed items, and a failed save can leave some written and
  some not.

## Class diagram (save and open)

```mermaid
classDiagram
  class ISystemFolderStore {
    <<interface>>
    CheckFolder(path) FolderCheck
    Save(system, path) Task
    Load(path) SoftwareSystem
  }
  class JsonSystemFolderStore
  class SystemIndexDocument
  class ComponentDocument
  ISystemFolderStore <|.. JsonSystemFolderStore
  JsonSystemFolderStore --> SystemIndexDocument
  JsonSystemFolderStore --> ComponentDocument
```

## Flow (save)

```mermaid
flowchart LR
  subgraph Core
    S[JsonSystemFolderStore.Save]
  end
  subgraph Disk[System folder]
    I[system.json]
    C["components/*.json"]
  end
  S --> I
  S -->|write changed, delete removed| C
```
