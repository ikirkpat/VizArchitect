# Flow: clear code artifacts off this machine (breakdown 6, 6.2)

```mermaid
flowchart TB
  subgraph Api[Core.Api]
    LS["IMachineSettings.CodeArtifactsFolders NEW"]
    DL["IMachineSettings.DeleteCodeArtifacts(systemFile) NEW"]
    DO["IOpenSystem.DeleteMachineCodeArtifacts NEW"]
  end
  subgraph Core[Core: application]
    MS[MachineSettingsApi]
    OS["OpenSystem.DeleteMachineCodeArtifacts NEW: take lock, delete, reload (new default)"]
  end
  subgraph Data
    L[ICodeArtifactsFolders]
    LF[(code-artifacts-folders.json)]
    ST["ISystemFolderStore.CodeArtifactsSize / DeleteCodeArtifacts NEW"]
    EL["IEditLockStore (system file still there)"]
    AF[(Code artifacts folder)]
  end
  LS --> MS --> L --> LF
  MS -->|size, system file found| ST --> AF
  DL --> MS -->|TryTake| EL
  MS -->|delete folder| ST
  MS -->|Remove| L
  DO --> OS --> ST
  OS --> L
```

- A deleted folder is removed whole, then the entry; if the folder can't be deleted, the entry
  stays and the `IOException` names the folder.
