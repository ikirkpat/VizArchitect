# Flow: describe what a change did (request 9.1–9.6, D5)

```mermaid
flowchart LR
  Caller([Desktop write]) --> A
  subgraph Api[ApiAdapters]
    A[OpenSystemApi write] --> Ap[OpenSystem.Apply]
    Ap --> Ev[raise Changed: IdChange + ChangeSummaryDto with open plan ID and title]
    Sv[OpenSystemApi.Save] --> EvS[raise Changed: Saved summary]
  end
  subgraph Changes[Editing/Changes]
    Ap --> C[change.ApplyTo sets Summary from what it really did]
    C --> B[RemoveItemsChange: removed count, refused count]
    C --> P[SetPlanEntryChange: the inner edit's summary]
    C --> G[GenerateCodeChange: build units read, incl. added along the way]
  end
  Ev --> Caller
  EvS --> Caller
```

A refused change throws before `Changed`, so it raises no summary; a partly refused batch raises
its summary for what went, then throws.
