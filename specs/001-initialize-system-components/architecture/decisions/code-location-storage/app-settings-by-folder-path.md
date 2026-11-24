# Option: App settings, keyed by folder path

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Settings/ICodeLocationSettings.cs` | [NEW] port: `Get(folderPath)`, `Set(folderPath, path)` |
| Core | `Settings/JsonCodeLocationSettings.cs` | [NEW] `code-locations.json` in the user's app-data folder |
| Disk | `<app-data>/VizArchitect/code-locations.json` | `{ "<system-folder-path>": "<code path>" }` |

## API contract change

None.

## Trade-offs

- ✅ No system ID needed.
- ⚠️ Moving, renaming or re-cloning the system folder loses the setting.
- ⚠️ Old entries pile up for folders that no longer exist.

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
  subgraph Disk[App-data folder]
    F[code-locations.json]
  end
  VM --> OS -->|has folder?| CS -->|"folder → path"| F
```
