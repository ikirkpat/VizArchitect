# Flow: work out where a system's code artifacts are (breakdown 2, 2.1, 2.6)

Runs on open, before each save, and before each stamp.

```mermaid
flowchart TB
  subgraph Core[Core: application]
    O[SystemSessions.Open / OpenSystem.Save]
    P["CodeArtifactsPlaces.PlacesFor NEW"]
    Def["default: #lt;root#gt;/#lt;id#gt;, then #lt;id#gt;-2, … (not on disk, not in list)"]
  end
  subgraph Data
    ST["ISystemFolderStore.CodeArtifactsStorageIn NEW"]
    SF[(system file)]
    L["ICodeArtifactsFolders.Get / Set NEW"]
    LF[(code-artifacts-folders.json)]
  end
  O -->|storage?| ST --> SF
  O --> P
  P -->|SystemFiles| R1["SystemPlaces(folder, folder)"]
  P -->|Machine| L --> LF
  L -->|entry| R2["SystemPlaces(folder, entry)"]
  L -->|no entry| Def -->|Set right away| L
  Def --> R3["SystemPlaces(folder, default)"]
```

- Root is `VizArchitectCoreOptions.CodeArtifactsRoot` (D2: `LocalApplicationData/VizArchitect/code-artifacts`).
- A moved system folder has a new system file path, so it has no entry and gets a new default
  (breakdown 2.6); the user can point Edit System back at the old folder.
- A never-saved system has no system file yet: `ProposedFolderFor(id)` gives the default for the
  dialog, and the entry is written at the first save.
