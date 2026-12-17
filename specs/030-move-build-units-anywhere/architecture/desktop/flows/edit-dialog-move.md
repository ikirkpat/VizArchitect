# Flow: Move from the Edit dialog, with or without a plan (request 2.5)

```mermaid
flowchart LR
  User([Architect]) -->|Edit build unit| VM[BuildUnitDialogViewModel.ForEdit]
  subgraph ViewModels
    VM --> Shown[IsComponentShown = editing: picker always shown]
    Shown -->|OK| Accept[Accept]
    Accept --> EditCall[IOpenSystem.EditBuildUnit]
    EditCall --> Other{picked component differs?}
    Other -- yes --> Move[IOpenSystem.MoveBuildUnits one, picked]
    Accept -- DomainRuleException --> Err[ErrorMessage; dialog stays open]
  end
  Move --> Changed[Changed → reload, toast]
  Other -- no --> Changed
```
