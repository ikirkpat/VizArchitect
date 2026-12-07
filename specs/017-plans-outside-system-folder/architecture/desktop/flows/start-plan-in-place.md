# Flow: start a plan in a chosen place (request 1.1)

```mermaid
flowchart TB
  User([Planner]) --> Menu[Edit → Plan → New Plan…]
  subgraph ViewModels
    Menu --> Guard[UnsavedWorkGuard.ConfirmSwitchPlan]
    Guard --> Dlg[PlanDialogViewModel.ForNew: SaveToPath = plans folder]
    Dlg -->|Save to…| Pick[IDialogService.PickPlanFileToSave id.vap]
    Pick -->|picked| Path[SaveToPath = picked]
    Pick -->|backed out| Keep[SaveToPath unchanged]
    Dlg -->|OK| Accept[Accept]
  end
  subgraph CoreApi[Core.Api]
    Accept --> Start["IOpenSystem.StartPlan(id, title, desc, links, filePath or null)"]
    Start -->|DomainRuleException| Err[ErrorMessage under the fields; dialog stays open]
  end
  Start -->|ok, unsaved| Title[title shows * until File → Save]
```

The file is written at the next File → Save (Core's write flow). It joins the recent plans then,
if it's outside the plans folder.
