# Option: App settings, keyed by system ID

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Settings/ICodeLocationSettings.cs` | [NEW] port: `Get(systemId)`, `Set(systemId, path)` |
| Core | `Settings/JsonCodeLocationSettings.cs` | [NEW] reads and writes `code-locations.json` in the user's app-data folder (`VizArchitect/`) |
| Core | `Systems/SystemId.cs` | [NEW] a GUID made at File → New system, saved in `system.json` |
| Disk | `<app-data>/VizArchitect/code-locations.json` | `{ "<system-id>": "<path>" }` |

## API contract change

None.

## Trade-offs

- ✅ Nothing machine-specific in the system folder (Q24).
- ✅ Survives moving or re-cloning the folder.
- ⚠️ Copying a system folder to start a new system keeps the same ID, so both share a code
  location until one gets a new ID (no feature for that yet).

## Class diagram (set code location, open)

```mermaid
classDiagram
  class OpenSystem {
    CodeLocation: string?
    SetCodeLocation(path) Task
  }
  class ICodeLocationSettings {
    <<interface>>
    Get(systemId) string?
    Set(systemId, path) Task
  }
  class JsonCodeLocationSettings
  ICodeLocationSettings <|.. JsonCodeLocationSettings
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
  VM -->|SetCodeLocation| OS
  OS -->|saved before?| CS -->|"id → path"| F
```
