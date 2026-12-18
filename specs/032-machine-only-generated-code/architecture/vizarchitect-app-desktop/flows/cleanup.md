# Flow: Code Artifacts on This Machine… (breakdown 6, 6.1, 6.2)

```mermaid
flowchart TB
  User([Architect]) --> Menu["Edit → Code Artifacts on This Machine… NEW (with or without a system open)"]
  subgraph VM[View models]
    D["CodeArtifactsDialogViewModel NEW"]
  end
  subgraph Views
    V["CodeArtifactsDialog NEW: system file, folder, size, missing"]
  end
  subgraph Dialogs
    C["IDialogService.Confirm"]
  end
  subgraph Api[Core.Api]
    L["IMachineSettings.CodeArtifactsFolders NEW"]
    Del["IMachineSettings.DeleteCodeArtifacts NEW"]
    DO["IOpenSystem.DeleteMachineCodeArtifacts NEW"]
  end
  Menu --> D --> L
  D --> V
  V -->|Delete| C
  C -->|other system| Del
  C -->|open system| DO
  Del --> D
  DO --> D
```

- A delete refused by the edit lock shows the holder's message and keeps the entry.
