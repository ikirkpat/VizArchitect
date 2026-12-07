# Flow: double-click a plan file while the app runs (request 3.2.2)

```mermaid
flowchart TB
  User([User double-clicks x.vap]) --> Launch[new launch: Program.Main x.vap]
  subgraph Launching
    Launch --> HandOver{"PipeRunningApp.HandOver(path), 1 s"}
    HandOver -->|ok| Exit[new launch exits]
    HandOver -->|no app / no answer| Normal[start the app as today, x.vap as startup file]
    HandOver -. one line on the per-user pipe .-> Listen[running app: PipeRunningApp.Listen]
    Listen --> Event[FileHandedOver path, on the UI thread]
  end
  subgraph ViewModels
    Event --> VM[MainWindowViewModel.OnFileHandedOver]
    VM --> HasSys{system open?}
    HasSys -->|yes| Guard[UnsavedWorkGuard.ConfirmSwitchPlan]
    Guard --> OpenFile["IOpenSystem.OpenPlanFile(path)"]
    HasSys -->|no| NoSys[open-plan-file-no-system flow]
  end
  Event --> Raise[MainWindow brings itself to the front]
```

- Only `.vap` arguments are handed over. A `.vas` argument, or none, starts a new app, as today.
- Busy (opening or generating): the request waits until the map is free (`MapActivity`), then
  runs.
