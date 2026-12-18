# Flow: open a system (breakdown 4, 4.2, 4.3)

```mermaid
flowchart LR
  subgraph Api[Core.Api]
    O["ISystemSessions.Open(systemFile)"]
    C["IOpenSystem.Current → SystemDto (CodeArtifacts, CodeArtifactsFolder, HasNoCodeArtifacts NEW)"]
  end
  subgraph Core[Core: application]
    SS["SystemSessions.Open CHANGED"]
    P["CodeArtifactsPlaces.PlacesFor (resolve-places)"]
    LS["LoadSteady(store, places) CHANGED"]
  end
  subgraph Data
    ST["JsonSystemFolderStore.Load(SystemPlaces) CHANGED"]
    SF[(System folder)]
    AF[(Code artifacts folder)]
  end
  O --> SS --> P --> LS --> ST
  ST -->|system, components, build units, external systems, plans| SF
  ST -->|code, flows, packages, groups, last refreshed| AF
  SS --> C
```

- The code is never read on open.
- For This machine only, leftover code artifacts in the system folder are ignored.
- Plans are checked against what was read, as today, so a machine with nothing generated flags
  their code-level changes (breakdown 4.2).
- A version 11 system file opens; anything newer is refused as today.
