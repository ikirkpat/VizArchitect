# Flow: The "references" pattern and its rules (request 2, 2.1–2.5)

```mermaid
flowchart TB
  U((Architect)) -->|right-click a build unit: draw a link| M
  G((Generate / Refresh code)) --> F

  subgraph VM["Level view model"]
    M[SourcePointsOf box]
  end

  subgraph Api["Core.Api"]
    IP[IOpenSystem.IntegrationPatterns<br/>+ references]
    SP[IOpenSystem.SourcePointsOn BuildUnit]
    AI[IOpenSystem.AddIntegration link]
  end

  subgraph Core["Core"]
    SPC[IntegrationCatalog.SourcePointsOn:<br/>automatic points on the kind<br/>used by an Explicit pattern<br/>→ package manager, source reference; never referrer]
    R[SoftwareSystem.RequireLinkIsAllowed]
    RO{pattern.Origin == RollUpOnly?}
    REF[throw DomainRuleException:<br/>RollUpOnlyReason]
    F[SoftwareSystem.SetBuildUnitCode → RequireCodeLinkFits]
    FO{pattern.Origin == RollUpOnly?}
    FX[throw DomainRuleException]
    OK[link kept]
  end

  M --> SP --> SPC
  O((Open the View menu)) -->|Line Labels: one toggle per pattern| IP
  U -->|finish the link| AI --> R --> RO
  RO -- yes --> REF
  RO -- no --> OK
  F --> FO
  FO -- yes --> FX
  FO -- no --> OK
```

"References" pairs "referrer" → "referenced", on every namespace, code folder, code file, type,
member, build unit and external package. "Calls" keeps "reference" → "target" on types and members
only, so it can't join build units. A "references" line is drawn with an open arrowhead, its label
and its count (2.5), like any labeled code line; see the rolled-up line flow.
