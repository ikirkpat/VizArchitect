# Flow: Show what went into a rolled-up line (request 6, 6.1–6.2)

```mermaid
flowchart TB
  U((Architect)) -->|right-click a line with IsRollUp: Show Breakdown| SB

  subgraph VM["MapLevelViewModel"]
    SB[ShowBreakdown]
    H[heading: count, from box, to box]
    SL[if Link: BreakdownSavedLinkFormat<br/>source point → target point saved]
    BP[each Breakdown entry:<br/>no Parts → name: count<br/>Parts → name: count, parts in brackets]
  end

  subgraph Dlg["Dialog service"]
    SI[IDialogService.ShowInfo title, message]
  end

  SB --> H --> SL --> BP --> SI
```

Examples: a "references" line: "calls: 12, implements: 1". A "package reference" line holding a
saved link: "source reference → source code (saved)", then "references: 2007 (calls: 2004,
inherits: 3)". The counts come from Core (`CodeLineDto.Breakdown`, built by `LineTally`); the view
model only formats them with `MapText`. The saved link's point names come from
`IOpenSystem.Current.Integrations` by `Link`.
