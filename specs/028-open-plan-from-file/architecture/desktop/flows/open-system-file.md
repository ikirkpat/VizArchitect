# Flow 3: Open a picked system file (request 3)

```mermaid
flowchart LR
  subgraph ViewModels
    G[UnsavedWorkGuard.ConfirmLeave]
    O[AppSessionViewModel.OpenSystemFile]
  end
  subgraph Api[Core.Api]
    N[ISystemSessions.SystemNameIn]
    Op[ISystemSessions.Open]
  end
  subgraph Core
    St[(system folder)]
  end
  In([.vas picked]) --> G
  G -- cancel --> X([stays as is])
  G -- ok --> O --> N --> Op --> St
  St --> O --> Sh([system shown, no plan open])
```

Unchanged except that the unsaved-work question now comes after the picker.
