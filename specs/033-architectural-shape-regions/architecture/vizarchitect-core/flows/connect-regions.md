# Flow: connect and disconnect regions (breakdown 6, 6.1, 6.2, 6.3)

```mermaid
flowchart LR
  Caller([Desktop icons or CLI link]) --> T
  subgraph Api[ApiAdapters]
    T[SourcePointsOn, LinkTargetsFor: region end] --> V[A pair or a reason for every region]
    A[AddIntegration] 
    D[RemoveIntegration]
  end
  V --> A
  subgraph Systems
    W["WhyRefused: itself, one inside the other NEW, already linked, This would make a loop."]
    A --> W
    W -- refused --> X[DomainRuleException]
    W -- ok --> S[Link saved with its source region]
    D --> S2[Link removed]
  end
  S --> Done[Changed]
  S2 --> Done
```

Under a plan these go through the link entries every link uses. Lines rolled up to "depends on" are
never saved, so they never meet the loop rule.
