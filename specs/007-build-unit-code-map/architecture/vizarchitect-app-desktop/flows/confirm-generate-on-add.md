# Flow: Offer to generate when a build unit is added or its code path is set (request 1.1.3)

```mermaid
flowchart TB
  U((Architect)) -->|Add build unit / Edit / Edit Code → OK| DLG

  subgraph VM["App view models"]
    DLG[BuildUnitDialogViewModel or CodePathDialogViewModel<br/>Accept → AddBuildUnit / EditBuildUnit]
    L[ComponentLevelViewModel after OK]
    NEED{has adapter and code path,<br/>and code path is new or changed?}
    ASK[dialogs.Confirm title, DialogText.GenerateNowQuestion, Generate]
    GEN[SystemMapViewModel.GenerateCode the build unit]
    NO[nothing else happens]
  end

  subgraph Api["Core.Api"]
    AB[IOpenSystem.AddBuildUnit / EditBuildUnit<br/>+ languageAdapterId]
    GC[IOpenSystem.GenerateCode]
  end

  DLG --> AB
  DLG --> L --> NEED
  NEED -->|no| NO
  NEED -->|yes| ASK
  ASK -->|Yes| GEN --> GC
  ASK -->|No| NO
```

Build units added by generation itself are never asked about (non-functional "no flood of
questions").
