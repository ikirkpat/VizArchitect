# Desktop flow: open and close a plan (request 2.1, 2.2, 2.5, 2.7)

```mermaid
flowchart LR
  Architect([Architect]) --> M
  subgraph Views
    M[Plan → Open Plan… / Close Plan]
    U[UnsavedChangesDialog: Save / Discard / Cancel]
    D[OpenPlanDialog]
    MW[MainWindow: palette, change list, details panels]
  end
  subgraph ViewModels
    W[MainWindowViewModel]
    G[UnsavedWorkGuard.ConfirmSwitchPlan]
    O[OpenPlanDialogViewModel: Plans]
    C[PlanChangesViewModel.Reload]
    PA[PaletteViewModel.Reload]
    SM[SystemMapViewModel: levels re-read]
  end
  subgraph Api
    L[IOpenSystem.Plans]
    S[IOpenSystem.Save]
    X[IOpenSystem.DiscardUnsavedChanges]
    A1[IOpenSystem.OpenPlan]
    A2[IOpenSystem.ClosePlan]
  end
  M --> W
  W -- open --> L --> O --> D
  D -- picked --> G
  W -- close --> G
  G -- no unsaved work --> GO[go on]
  G -- unsaved work --> U
  U -- Save --> S --> GO
  U -- Discard --> X --> GO
  U -- Cancel --> STAY[stay on the plan or actual state shown]
  S -- save failed or folder pick cancelled --> STAY
  GO -- open --> A1
  GO -- close --> A2
  A1 & A2 -- Changed --> W
  W --> C & PA & SM
  W --> T[title: System — plan title]
  C & PA --> MW
```

- The question comes up whenever the plan on screen is about to change, including opening a plan
  while looking at the actual state.
- For a system never saved, there's nothing to go back to, so the question offers Save and Cancel
  only.
- The Open Plan dialog is shown first, so Cancel in the plan list never asks about saving.
