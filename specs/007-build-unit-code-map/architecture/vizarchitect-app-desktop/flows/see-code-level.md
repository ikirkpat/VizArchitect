# Flow: Drill into a build unit's code (request 2, 2.1.1–2.1.4, 2.2, 2.4, 2.5, 4.1–4.4, 6.2, 6.3, 6.5)

```mermaid
flowchart TB
  U((Architect)) -->|double-click or Open on a box with contents| OB
  U -->|click a breadcrumb| BC

  subgraph View["Map"]
    CV[MapCanvas: boxes with «KindLabel» and shape,<br/>fill by Ownership, lines with counts]
    BCV[breadcrumbs: World › system › component › build unit › …]
  end

  subgraph VM["App view models"]
    OB[Level.OpenBoxCommand box]
    WH{whose box?}
    SAME[SystemMapViewModel.OpenCode scope<br/>cached CodeLevelViewModel per scope]
    OTHER[OpenCode scope of that build unit's node<br/>it becomes the viewed build unit]
    CL[CodeLevelViewModel.Reload:<br/>boxes, lines, path from CodeMapFor]
    BC[breadcrumb command → OpenCode crumb scope<br/>or component / system / world]
    NOOP[member: CanExpand false → no open]
  end

  subgraph Api["Core.Api"]
    CM[IOpenSystem.CodeMapFor scope, expanded, showsPlatform]
  end

  subgraph Core["Core: CodeMaps"]
    IX[CodeIndex: cached until Changed]
    MB[CodeMapBuilder.Build]
    CH[children of scope in system.CodeGrouping:<br/>namespace: namespaces, types; folder: folders, files, types;<br/>type: nested types + members]
    TN[other owned build units + packages:<br/>only nodes linked with the viewed one,<br/>inside their type, namespace and build unit boxes]
    RU[lines rolled up to nearest shown boxes;<br/>off-level ends → IsAtEdge boxes]
    PA[Path: build unit › parents in grouping › scope]
  end

  OB --> WH
  WH -->|member| NOOP
  WH -->|same build unit or package| SAME --> CL
  WH -->|other owned build unit| OTHER --> CL
  BC --> CL
  CL --> CM --> IX --> MB
  MB --> CH
  MB --> TN
  MB --> RU
  MB --> PA
  CL --> CV
  CL --> BCV
```

- The component level's build unit boxes open the same way (`ComponentLevelViewModel.OpenBox` now
  calls `OpenCode` for the build unit).
- Code levels have no Add, Rename or Remove menu items (1.9, OQ4). Their map menu is empty and shows
  a hint when a build unit has never been generated (`MapText.NeverGeneratedHint`).
- Code levels are laid out and dragged like other levels; positions aren't saved (2.4).
- An external package's box opens like an owned build unit's, but holds only touched nodes (6.3).
