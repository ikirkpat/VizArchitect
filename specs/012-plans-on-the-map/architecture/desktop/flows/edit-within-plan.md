# Desktop flow: edit, rename, move, remove and link within a plan (request 3.2.3, 3.2.4)

```mermaid
flowchart LR
  Architect([Architect]) --> G
  subgraph Views
    G[today's menus, dialogs, Delete key, link drag]
    DP[PlanItemDetailsPanel: name, kind, details, parent]
  end
  subgraph ViewModels
    L[MapLevelViewModel / CodeLevelViewModel]
    BD[BuildUnitDialogViewModel: + component under a plan]
    DV[PlanItemDetailsViewModel: selected code item or package]
  end
  subgraph Api
    W1[Edit/Remove Component, BuildUnit, ExternalSystem, EditSystemDetails]
    W2[MoveBuildUnit]
    W3[EditCodeNode / MoveCodeNode / RemoveCodeNode / Edit/RemoveExternalPackage]
    W4[LinkTargetsFor + Add/RemoveIntegration, code ends too]
  end
  G --> L --> W1
  L --> BD -- component changed --> W2
  G -- select code box or package --> DV --> DP
  DP -- Apply --> W3
  L -- Remove on a code box --> W3
  G -- link drag from a type or member --> L --> W4
  W1 & W2 & W3 & W4 -- DomainRuleException --> E[shown in the dialog, panel or a message]
  W1 & W2 & W3 & W4 -- Changed --> R[map and panels re-read]
```

Under a plan, code boxes gain Remove on their menu and linking from their source points; with no
plan open, code levels keep their menus as today.
