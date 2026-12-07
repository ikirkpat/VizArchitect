# Flow: open a plan with a system open: from the list, or Browse… (request 3.2, 3.3)

```mermaid
flowchart TB
  User([Reviewer]) --> Menu[Edit → Plan → Open Plan…]
  subgraph ViewModels
    Menu --> Dlg["OpenPlanDialogViewModel(openSystem.Plans): folder plans, then recent with path"]
    Dlg -->|pick a plan| Picked[Picked PlanRef]
    Dlg -->|Browse…| Browse[IDialogService.PickPlanFileToOpen]
    Browse -->|picked| File[PickedFile path]
    Picked --> Guard[UnsavedWorkGuard.ConfirmSwitchPlan]
    File --> Guard
  end
  subgraph CoreApi[Core.Api]
    Guard -->|list| Open["IOpenSystem.OpenPlan(PlanRef)"]
    Guard -->|file| OpenFile["IOpenSystem.OpenPlanFile(path): joins recent"]
  end
  Open --> Map[map reloads as planned]
  OpenFile --> Map
  OpenFile -->|SystemFolderException / IOException| Err[message box]
```

The plan opens against the open system without asking which system (request, "only" clarified).
