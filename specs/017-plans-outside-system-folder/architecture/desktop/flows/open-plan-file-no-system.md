# Flow: open a plan file with no system open (request 3.1)

Started with a `.vap` argument, or handed one while no system is open.

```mermaid
flowchart TB
  Start([Start with x.vap / handed x.vap]) --> VM[MainWindowViewModel.OpenPlanFile path]
  subgraph ViewModels
    VM --> Read
    Read --> Ask[PlanSystemDialogViewModel: plan title, system path, found?]
    Ask -->|Open with This System| Use[system = pointed-to file]
    Ask -->|Choose Another System…| Pick[IDialogService.PickSystemFileToOpen]
    Pick -->|backed out| Ask
    Ask -->|Cancel| Nothing[no system open]
    Use --> OpenSys[OpenSystemFile: Opening… overlay]
    Pick -->|picked| OpenSys
  end
  subgraph CoreApi[Core.Api]
    Read["ISystemSessions.PlanFileOf(path)"]
    OpenSys --> Open["ISystemSessions.Open(systemFile)"]
    Open --> OpenFile["IOpenSystem.OpenPlanFile(path)"]
  end
  Read -->|SystemFolderException / IOException| Err[message box; no system open]
  OpenFile --> Shown[map shows the system as planned]
```

- When the system file isn't found, the dialog says "not found at <path>", and only Choose Another
  System… is on (request OQ11).
