# Flow: Rolled-up "package reference" lines meet saved links (request 4, 4.1–4.3.1)

```mermaid
flowchart TB
  U((Architect)) -->|open a component's level| RL

  subgraph VM["ComponentLevelViewModel"]
    RL[Reload → CodeMapFor component]
    LS[lines = codeMap.Lines only<br/>LinesInThisComponent REMOVED]
  end

  subgraph Api["Core.Api"]
    CM[IOpenSystem.CodeMapFor]
  end

  subgraph Core["Core: CodeMaps"]
    BL[CodeMapBuilder.BuildComponentLevel]
    AL[AddLines: rolled-up code links → LineTally]
    AS[AddSavedLinks: each saved link starting at one of the<br/>component's build units → LineTally.AddSaved<br/>far build unit in another component → edge box]
    ALL[LineTally.All]
    Q{saved lines with the same from, to, pattern?}
    CP[copy the roll-up's count and breakdown<br/>onto each saved line; Link set]
    MR{both boxes build units and pattern is package reference?}
    W[rolled-up line, IsMissingReference = true]
    N[rolled-up line, no warning]
  end

  subgraph Canvas["Map"]
    DR[one line per saved link;<br/>warning marker on IsMissingReference]
  end

  RL --> CM --> BL --> AL --> AS --> ALL --> Q
  Q -- yes --> CP --> DR
  Q -- no --> MR
  MR -- yes --> W --> DR
  MR -- no --> N --> DR
  CM --> LS --> DR
```

With both a "package manager → package" and a "source reference → source code" link between two
build units, both lines get the same rolled-up counts (OQ2). Selecting a warned line shows the
warning bar with `MapText.MissingReferenceFormat`; the bar's Refresh button shows only for a
mismatch.
