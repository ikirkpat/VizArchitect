# Option: Local file in the system folder

Breaks Q24 ("nothing machine-specific is saved in the folder") and the request's "shareable folder"
requirement.

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Settings/ICodeLocationSettings.cs` | [NEW] port: `Get(folderPath)`, `Set(folderPath, path)` |
| Core | `Settings/LocalFileCodeLocationSettings.cs` | [NEW] reads and writes `.local/code-location.json` |
| Folder | `.local/code-location.json`, `.gitignore` | The path, plus a git-ignore rule for `.local/` |

## API contract change

None.

## Trade-offs

- ✅ The setting travels with the folder on this machine; no app-data file.
- ⚠️ Breaks Q24. Shared by zip or file share, the folder carries one person's path to others.
- ⚠️ Relies on git ignoring it; other ways of sharing don't.

## Class diagram (set code location, open)

```mermaid
classDiagram
  class OpenSystem {
    FolderPath: string?
    SetCodeLocation(path) Task
  }
  class ICodeLocationSettings {
    <<interface>>
    Get(folderPath) string?
    Set(folderPath, path) Task
  }
  OpenSystem --> ICodeLocationSettings
```

## Flow (set code location)

```mermaid
flowchart LR
  subgraph App
    VM[SystemMapViewModel]
  end
  subgraph Core
    OS[OpenSystem]
    CS[ICodeLocationSettings]
  end
  subgraph Disk[System folder]
    F[.local/code-location.json]
  end
  VM --> OS --> CS --> F
```
