# Flow: Link two systems with "calls out to" (request breakdown 6.1–6.5, 2 via empty space)

```mermaid
flowchart TB
  U((Architect)) -->|drag or click from a system's arrow icon| ST

  subgraph View["Map"]
    ST[MapCanvas → Level.StartLinking box, point]
    LK[arrow follows pointer; target / not-allowed border on hover]
    ACT{activate on}
  end

  subgraph VM["MapLevelViewModel, shared"]
    SL[StartLinking: LinkTargetsFor LinkEndOf box, point → LinkingViewModel]
    F{VerdictFor box}
    A[AddLink: IntegrationRef from LinkEndOf source and target]
    E[AddItemForLink: WorldLevelViewModel opens<br/>ExternalSystemDialogViewModel.ForAdd → AddedId]
    X[CancelLinking]
    ER[dialogs.ShowError]
  end

  subgraph Api["Core.Api"]
    LT[IOpenSystem.LinkTargetsFor LinkEndRef, pointId]
    AI[IOpenSystem.AddIntegration]
    AE[IOpenSystem.AddExternalSystem]
  end

  subgraph Core
    V[SoftwareSystem.LinkTargetsFor:<br/>verdict per other system: self, already linked]
    S[AddIntegrationChange → SoftwareSystem.AddIntegration:<br/>ends exist, differ, both systems, points allowed, one per pair]
    P[(pending: write source's file:<br/>system.json or external-systems/id.json)]
  end

  ST --> SL --> LT --> V
  SL --> LK --> ACT
  ACT -->|a system box| F
  F -->|Pair| A --> AI --> S --> P
  F -->|RefusedReason| X
  ACT -->|empty space| E --> AE
  E -->|added| A
  E -->|cancelled| X
  S -->|DomainRuleException| ER
```

Loops aren't checked for "calls out to": neither its pattern nor its source point blocks loops, so
A → B and B → A can both exist.
