# Flow: Make a link to a new build unit (request breakdown 6)

```mermaid
flowchart TB
  U((Architect)) -->|activate over empty space| GS

  subgraph View["Map"]
    GS[LinkGesture → Activate on empty]
    PL[BoxPlacements.PlaceNextNewAt point]
    CV[Level.FinishLinkingInEmptySpace]
  end

  subgraph VM["App view models"]
    D[BuildUnitDialogViewModel.ForAdd<br/>dialogs.ShowDialog]
    OK{OK?}
    X[CancelLinking: nothing made]
    A[OpenSystem.AddIntegration<br/>source → AddedId through Pairs first pair]
    ERR[ErrorMessage, dialog stays open]
    RL[Reload]
  end

  subgraph Api["Core.Api"]
    AB[IOpenSystem.AddBuildUnit]
    AI[IOpenSystem.AddIntegration]
  end

  subgraph Core
    S[SoftwareSystem.AddBuildUnit / AddIntegration]
  end

  GS --> PL --> CV --> D
  D -->|Accept| AB --> S
  S -->|DomainRuleException| ERR --> D
  D --> OK
  OK -->|Cancel| X
  OK -->|OK| A --> AI --> S --> RL
```

A source point with several pairs links a new build unit through the first pair. Every built-in
source point has one pair, so the choice is never needed yet.
