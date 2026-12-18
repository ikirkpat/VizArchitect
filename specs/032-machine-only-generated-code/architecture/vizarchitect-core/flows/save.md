# Flow: save, with code artifacts on this machine and a carry-over (breakdown 2.4, 2.5, 3, 3.1, 3.2, 5)

```mermaid
flowchart TB
  subgraph Api[Core.Api]
    S["IOpenSystem.Save(folderPath, carryOver) CHANGED"]
  end
  subgraph Core[Core: application]
    L[EditLock.Take]
    N["new places: CodeArtifactsPlaces.PlacesFor (pending folder if set)"]
    Q{places changed?}
    CO["carry over: Move = DeleteCodeArtifacts(to) + MoveCodeArtifacts(from, to); Delete = DeleteCodeArtifacts(from); Leave = nothing"]
    Rem["CodeArtifactsPlaces.Remember(systemFile, folder)"]
    W["store.Save(system, places, write, delete)"]
    Ren{system file renamed?}
    FR["CodeArtifactsPlaces.FollowRename(old, new)"]
    RL["reload from disk (LoadSteady with places) if carried over"]
    St["stamp both folders; watch both; release lock"]
  end
  subgraph Data
    ST[ISystemFolderStore]
    SF[(System folder)]
    AF[(Code artifacts folder)]
    LF[(code-artifacts-folders.json)]
  end
  S --> L --> N --> Q
  Q -->|yes| CO --> ST
  Q -->|yes| Rem --> LF
  Q -->|no| W
  CO --> W --> ST
  ST -->|system file, components, build units, external systems, plans| SF
  ST -->|code, flows, packages, groups, code-artifacts.json| AF
  W --> Ren -->|yes| FR --> LF
  Ren --> RL --> St
```

- `GenerateCodeChange` writes `ItemRef.TheLastRefresh` (not `TheSystem`); for This system's files
  the store writes it into the system file, for This machine only into `code-artifacts.json` (D3).
- A failed write leaves both folders as `SafeFileWriter` leaves them today; nothing is half
  written. A failure during the carry-over stops the save before any pending file is written.
- The first save of a This machine only system has no old place: no carry-over, entry recorded.
- `Leave` with an empty new place shows nothing generated after the reload.
