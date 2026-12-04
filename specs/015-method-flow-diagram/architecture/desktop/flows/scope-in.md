# Flow: scope into a method and see its flow (request 1, 3, 4)

```mermaid
flowchart TB
  subgraph View[Views and Map]
    Dbl[double-click / Open on a box with HasFlow] --> Canvas[MapCanvas]
    Draw[FlowTreeLayout, then draw shapes, class frames, labels, arrows back]
  end
  subgraph VM[View models]
    Code[CodeLevelViewModel.Open] --> SMV[SystemMapViewModel.OpenFlowLevel: breadcrumb › member]
    SMV --> Level[MethodFlowLevelViewModel.Reload]
    Level --> Act[MapActivity.RunInBackground: bar after 250 ms]
    Apply[apply on UI thread if still newest: boxes, lines]
  end
  subgraph Api[Core.Api]
    Read[IOpenSystem.MethodFlowFor]
  end
  Canvas --> Code
  Act --> Read --> Apply --> Draw
  Fail[DomainRuleException] -.->|shown with IDialogService.ShowError| Level
```

Scoping in isn't offered on boxes whose `HasFlow` is false (Open stays for boxes with contents;
members without a flow have no Open).

The first read sends empty `Collapsed` and `Opened` lists, so the flow starts with only the scoped
member's own steps open (request 3.9, D5).
