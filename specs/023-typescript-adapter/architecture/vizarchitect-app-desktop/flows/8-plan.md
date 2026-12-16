# Flow: 8. Plan a TypeScript item

```mermaid
flowchart LR
  subgraph UI[Desktop UI]
    P[plan palette / details panel]
  end
  subgraph Api[Core.Api]
    P --> H[IOpenSystem planning help for the build unit]
    P --> AC[IOpenSystem.AddCodeNode / EditCodeNode]
  end
  subgraph Core
    H --> F[PlanningHelpFinder.HelpFor typescript]
    AC --> F
    F --> TPH
  end
  subgraph Adapter[CodePort.TypeScript]
    TPH[TypeScriptPlanningHelp NEW] -->|kinds: module, class, abstract class, interface, enum, type alias, namespace + members| H
    TPH -->|KeyFor| K[TypeScriptCodeKeys: same keys the reader writes]
    TPH -->|NameFor| N[name, functions with parameter types]
  end
  subgraph Store
    AC --> PF[(plans/id.vap)]
  end
```

- Details per kind are the ones `CSharpPlanningHelp`'s matching kind takes, where TypeScript has
  them: members get `parameters` and `returnType` (both signature fields); a class gets its base
  and interfaces where C# does. Nothing TypeScript-only.
- No namespace-kind kinds are offered, so the mirrored folder copies (D6) can't be planned. Planned
  items are placed by folder.
