# Flow: 2.1 Pick the TypeScript adapter in the desktop app

No desktop code changes: the picker lists every registered adapter.

```mermaid
flowchart LR
  subgraph UI[Desktop UI]
    U[Add / Edit build unit dialog] --> VM[BuildUnitDialogViewModel.LanguageAdapters]
    U -->|Browse file or folder| CP[CodePathFieldViewModel]
  end
  subgraph Api[Core.Api]
    VM --> L[IOpenSystem.LanguageAdapters]
    U -->|OK| A[IOpenSystem.AddBuildUnit / EditBuildUnit: adapterId=typescript]
  end
  subgraph Core
    L --> R[registered ICodeAdapters: C#, TypeScript NEW]
    A --> S[(system folder: build unit JSON)]
  end
```
