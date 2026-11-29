# Flow: Expand and collapse a box in place (request 2.3, 2.3.1–2.3.3)

```mermaid
flowchart TB
  U((Architect)) -->|box menu Expand / Collapse,<br/>+/− toggle, or Ctrl+E / Cmd+E| X

  subgraph View["Map"]
    X[MapCanvas: toggle hit → Level.ExpandCommand box<br/>SystemMapView key binding → selected box]
    NL[NestedBoxLayout: children laid out inside the box<br/>with BoxLayout, box sized around them]
    DR[draw nested boxes; lines from inner boxes;<br/>rolled-up lines labeled pattern + count]
  end

  subgraph VM["Level view model"]
    E[toggle box key in Level.expanded<br/>CanExpand false → nothing]
    RL[Reload: CodeMapFor with expanded]
  end

  subgraph Api["Core.Api"]
    CM[IOpenSystem.CodeMapFor scope, expanded, …]
  end

  subgraph Core["Core: CodeMaps"]
    MB[CodeMapBuilder: expanded boxes get Children,<br/>recursively for expanded children]
    RU[each link → line between its nearest shown ends;<br/>same pair + pattern merged with Count]
    ED[end outside this level → IsAtEdge box]
  end

  X --> E --> RL --> CM --> MB --> RU --> ED
  RL --> NL --> DR
```

Several boxes can be expanded at once, inside each other too. Expanded boxes are screen state, kept
per level until the system closes, like box positions. Members can't be expanded (no `CanExpand`).
On the component level, expanding a build unit shows its top namespaces or folders the same way.
