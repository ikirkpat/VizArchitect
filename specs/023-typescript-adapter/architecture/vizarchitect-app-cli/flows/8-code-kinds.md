# Flow: 8. List and plan TypeScript kinds from the CLI

```mermaid
flowchart LR
  subgraph Cli
    K[code kinds] --> CC[CodeCommands]
    A[code add / edit --kind ...] --> CC
  end
  subgraph Api[Core.Api]
    CC --> H[IOpenSystem planning help / AddCodeNode / EditCodeNode]
  end
  subgraph Core
    H --> F[PlanningHelpFinder.HelpFor typescript]
  end
  subgraph Adapter
    F --> T[TypeScriptPlanningHelp NEW]
  end
  subgraph Store
    H --> P[(plans/id.vap)]
  end
```
