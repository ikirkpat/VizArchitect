# Flow: Make a link to an existing build unit (request breakdown 5)

```mermaid
flowchart TB
  U((Architect)) -->|release drag / click again over box| GS

  subgraph View["Map"]
    GS[LinkGesture → Activate]
    CV[MapCanvas → Level.FinishLinkingOn box]
  end

  subgraph VM["App view models"]
    F{VerdictFor box}
    N[nothing; keep linking]
    X[CancelLinking]
    A[OpenSystem.AddIntegration IntegrationRef<br/>then Linking = null]
    E[dialogs.ShowError]
    RL[Reload: Lines from Current.Integrations]
  end

  subgraph Api["Core.Api"]
    AI[IOpenSystem.AddIntegration]
    CH[Changed]
  end

  subgraph Core
    O[OpenSystemApi → AddIntegrationChange → OpenSystem.Apply]
    S[SoftwareSystem.AddIntegration: every rule again]
    P[(pending: write source build unit file)]
  end

  GS --> CV --> F
  F -->|source box| N
  F -->|RefusedReason| X
  F -->|Pair| A --> AI --> O --> S --> P
  S -->|DomainRuleException| E
  O --> CH --> RL
```
