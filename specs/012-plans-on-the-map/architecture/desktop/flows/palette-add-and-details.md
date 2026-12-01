# Desktop flow: add from the palette and fill in details (request 3.2.1, 3.2.2, OQ18)

```mermaid
flowchart LR
  Architect([Architect]) --> P
  subgraph Views
    P[PalettePanel: drag a kind]
    MC[MapCanvas: drop spot]
    DP[PlanItemDetailsPanel]
  end
  subgraph ViewModels
    PV[PaletteViewModel: kinds the level can hold]
    L[MapLevelViewModel.DropFromPalette kind, spot]
    DV[PlanItemDetailsViewModel: draft]
  end
  subgraph Api
    H[IOpenSystem.PlanningHelpFor owner]
    W1[AddComponent / AddBuildUnit / AddExternalSystem]
    W2[AddCodeNode / AddExternalPackage]
  end
  PV --> H
  P --> MC --> L --> DV --> DP
  DP -- Apply --> DV
  DV -- component, build unit, external system --> W1
  DV -- namespace, folder, file, type, member, package --> W2
  W1 & W2 -- DomainRuleException --> DV
  W1 & W2 -- Changed --> R[map, change list re-read, new box at the drop spot]
```

| Level shown | Palette kinds |
|---|---|
| World | external system |
| System | component |
| Component | build unit, external package |
| Build unit or code levels | the planning help's kinds for that build unit (namespace or folder by the grouping, file, type labels, member labels) |
| External package | type and member labels |

The palette shows only while a plan is open. The draft isn't sent to Core until Apply, so Escape
or selecting something else drops it.
