# Flow: Load a system's code and flows

Request actions 3.1–3.4 (and BC3). Opening the system file alone still reads no code (3.1).

```mermaid
flowchart TB
  subgraph Front[Desktop or CLI]
    O[Open system]
  end
  subgraph Editing[Core Editing]
    L[OpenSystem / SystemSessions: LoadSteady]
  end
  subgraph Storage[Core Storage]
    V{"FormatVersion > 10?"}
    E[SystemFolderException: update the app]
    A["AddCode [CHANGED]: each code/*.json"]
    H{"hasFlowFiles?"}
    Old["HasFlows = false; inline flow skipped (old folder, BC3)"]
    R["read flows/c.b/*.json"]
    K{"name = FlowFileNames.NameOf(member) and member in nodes?"}
    Bad[SystemFolderException naming the file]
    Map["CodeFiles.FromDocument(code, flows) → BuildUnitCode"]
    Orphan{"flows/ folder with no code file?"}
  end
  subgraph Disk[System folder]
    D2[(code/)]
    D1[(flows/)]
  end
  O --> L --> V
  V -- yes --> E
  V -- no --> A
  A --> D2
  A --> H
  H -- no --> Old --> Map
  H -- yes --> R --> D1
  R --> K
  K -- no --> Bad
  K -- yes --> Map
  A --> Orphan
  Orphan -- yes --> Bad
```

- A member with no flow file has no flow, as a member with `flow: null` does today.
- Scoping into a method of an old-layout build unit gives today's "Refresh this build unit to see
  its method flows." (3.3, 3.4).
