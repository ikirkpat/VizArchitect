# Flow: does the plan file name the open system? (request 4.2, 4.6)

```mermaid
flowchart LR
  subgraph Desktop
    VM[AppSessionViewModel.OpenPlanFile]
  end
  subgraph Api[Core.Api]
    I[IOpenSystem.IsSystemOf NEW]
  end
  subgraph Core
    O{FolderPath null?}
    C[PathsAreSame FolderPath, folder of SystemFilePath]
  end
  VM --> I --> O
  O -- yes --> F[false]
  O -- no --> C --> R[true / false]
  F --> VM
  R --> VM
```
