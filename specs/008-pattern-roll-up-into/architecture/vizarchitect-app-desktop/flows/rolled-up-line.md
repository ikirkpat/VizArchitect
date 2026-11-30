# Flow: A hidden link picks the line it rolls up into (request 3, 3.1–3.4, 5)

```mermaid
flowchart TB
  U((Architect)) -->|open a level, expand / collapse| RL

  subgraph VM["Level view model"]
    RL[Reload → CodeMapFor scope, expanded]
    LF[LineFor CodeLineDto:<br/>label = PatternName ?? empty]
  end

  subgraph Api["Core.Api"]
    CM[IOpenSystem.CodeMapFor]
    MP[CodeMapMapper.ToDto: PatternName, IsRollUp, Parts]
  end

  subgraph Core["Core: CodeMaps"]
    AL[CodeMapBuilder.AddLines: each link → from, to boxes]
    OWN{from and to are the link's own nodes?}
    KP[line pattern = link's pattern]
    KD[KindOf from, KindOf to:<br/>owner box → BuildUnit / ExternalPackage<br/>node box → its node's kind]
    RU[IntegrationCatalog.RollUpFor pattern, fromKind, toKind:<br/>climb RollsUpInto; first pattern that CanJoin]
    PL[null → plain line]
    ST[StepBelow found, line pattern → breakdown step]
    T[LineTally.Add from, to, linePattern, isRollUp, step, found]
  end

  subgraph Canvas["Map"]
    DR[draw: label + count when Label not empty;<br/>plain arrow otherwise]
  end

  RL --> CM --> AL --> OWN
  OWN -- yes --> KP --> T
  OWN -- no --> KD --> RU
  RU -- a pattern --> ST --> T
  RU -- none --> PL --> T
  T --> MP --> LF --> DR
```

`CanJoin(pattern, from, to)`: a pair of the pattern has its source point on `from` and its target
point on `to`; with `NeedsCodeEnd`, one of them is also code-level. With the built-in patterns:
two code boxes → "references"; a code box and a build unit or package → "references"; two build
units, or a build unit and a package → "package reference". A rolled-up line needs no saved link
of its pattern (3.3).
