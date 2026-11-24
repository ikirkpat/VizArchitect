# Option: Index file plus state file

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Storage/JsonSystemFolderStore.cs` | [NEW] reads and writes the two files |
| Core | `Storage/SystemIndexDocument.cs`, `Storage/ActualStateDocument.cs` | [NEW] the shape of each file |
| Folder | `system.json` | `formatVersion`, `id`, `name`, `description` |
| Folder | `actual-state.json` | `lastRefreshedAt` (empty until the first refresh), `components[]`: `id`, `name`, `description` |
| Folder (later) | `plans/<plan-id>.json` | One file per plan, from the planning request |

## API contract change

None.

## Trade-offs

- ✅ Matches the product's split: details, actual state, plans (Q18).
- ✅ A refresh and a plan edit touch different files, so fewer merge conflicts.
- ✅ Opening can read `system.json` alone to show the title fast, then the state.
- ⚠️ Two files to keep in step; written together on each save.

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
  class ActualStateDocument
  ISystemFolderStore <|.. JsonSystemFolderStore
  JsonSystemFolderStore --> SystemIndexDocument
  JsonSystemFolderStore --> ActualStateDocument
```

## Flow (save)

```mermaid
flowchart LR
  subgraph Core
    S[JsonSystemFolderStore.Save]
  end
  subgraph Disk[System folder]
    I[system.json]
    A[actual-state.json]
  end
  S -->|temp file, then move| I
  S -->|temp file, then move| A
```

Opening is the reverse: read `system.json`, then `actual-state.json`.
