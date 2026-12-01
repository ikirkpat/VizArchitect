# Desktop flow: start, edit and delete a plan (request 1.1, 1.4, 2.7, 8)

## Start

```mermaid
flowchart LR
  Architect([Architect]) --> M[Plan → New Plan…]
  subgraph ViewModels
    W[MainWindowViewModel]
    G[UnsavedWorkGuard.ConfirmSwitchPlan]
    P[PlanDialogViewModel: id, title, description, links]
  end
  subgraph Views
    U[UnsavedChangesDialog]
    D[PlanDialog]
  end
  subgraph Api
    S[IOpenSystem.Save / DiscardUnsavedChanges]
    A1[IOpenSystem.StartPlan → opens it]
  end
  M --> W --> G
  G -- unsaved work --> U -- Save or Discard --> S --> D
  U -- Cancel --> STAY[nothing changes]
  G -- none --> D
  D --> P -- OK --> A1
  A1 -- DomainRuleException --> P
  A1 -- Changed --> R[title, panels, palette, map re-read]
```

The question comes first, so the new plan starts with no unsaved work but itself. It's unsaved
until File → Save, like any change.

## Edit

```mermaid
flowchart LR
  Architect([Architect]) --> M[Plan → Edit Plan…] --> P[PlanDialogViewModel, filled in] --> D[PlanDialog]
  D -- OK --> A2[IOpenSystem.EditPlan]
  A2 -- DomainRuleException --> P
  A2 -- Changed --> R[title, change list header re-read]
```

Editing stays on the same plan, so it doesn't ask about saving. Off with no plan open.

## Delete

```mermaid
flowchart LR
  Architect([Architect]) --> M[Plan → Delete Plan…, open plan only]
  subgraph ViewModels
    W[MainWindowViewModel]
  end
  subgraph Views
    C[ConfirmDialog: delete plan title?]
  end
  subgraph Api
    A3[IOpenSystem.DeletePlan → closes it]
    S[IOpenSystem.Save]
  end
  M --> W --> C
  C -- Cancel --> STAY[nothing changes]
  C -- Delete --> A3 --> S
  S -- Changed --> R[back to the actual state, title and panels re-read]
  S -- save fails --> E[message box; the delete stays as unsaved work]
```

- Deleting doesn't ask about the plan's unsaved changes: they go with it.
- The save right after it makes the delete reach the folder straight away. Because leaving the
  actual state asks to save first, the only other unsaved work there can be is a code generation run
  while the plan was open, which this save writes too.
- For a system never saved, the delete stays as unsaved work until the first File → Save.
