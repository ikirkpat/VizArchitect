# Option: Single file

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Storage/JsonSystemFolderStore.cs` | [NEW] reads and writes one file |
| Core | `Storage/SystemDocument.cs` | [NEW] the file's shape |
| Folder | `system.json` | `formatVersion`, `id`, `name`, `description`, `lastRefreshedAt`, `components[]` (later also plans) |

## API contract change

None.

## Trade-offs

- ✅ Simplest to write and read.
- ✅ One file can't get out of step with another.
- ⚠️ Every save rewrites everything, which gets slow once the actual state holds thousands of types.
- ⚠️ A refresh on one branch and a plan edit on another both change the same file, so more merge
  conflicts (G9).
- ⚠️ Adding plans later means changing this file's format.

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
  class SystemDocument
  ISystemFolderStore <|.. JsonSystemFolderStore
  JsonSystemFolderStore --> SystemDocument
```

## Flow (save)

```mermaid
flowchart LR
  subgraph Core
    S[JsonSystemFolderStore.Save]
  end
  subgraph Disk[System folder]
    I[system.json]
  end
  S -->|temp file, then move| I
```
