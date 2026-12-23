# Flow: connect regions and remove a connection (breakdown 6)

```mermaid
flowchart LR
  U1([Hover a region, drag or click an icon]) --> S
  U2([Remove in the line's menu, or Delete]) --> D
  subgraph ViewModels
    S[Level.StartLinking: LinkEndRef.ForRegion] --> F[FinishLinkingOn another region]
    D[RemoveIntegration]
  end
  subgraph Api[Core.Api]
    P[SourcePointsOn region]
    S --> T[LinkTargetsFor: allowed or a reason]
    F --> A[AddIntegration]
    D --> R[RemoveIntegration]
  end
  P --> S
  T --> Lk[Allowed or not-allowed look]
```

- This is today's linking. A level's `LinkEndOf(box)` returns a region end for a region box.
- Finishing on empty space cancels: a region isn't added from a half-made link.
- A rolled-up "depends on" line has no saved link, so it offers its breakdown but no Remove.
