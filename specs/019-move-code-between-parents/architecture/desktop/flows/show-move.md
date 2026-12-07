# Flow: Show the move on the map (request 6)

```mermaid
flowchart LR
  subgraph Core
    Changed[Changed] --> Map[CodeMapFor: PlanStatus on boxes and lines]
    Changed --> Tree[PlanChanges: moved from …, followed links under their new source]
  end
  subgraph ViewModels
    Map --> Level[CodeLevelViewModel reload]
    Tree --> Panel[PlanChangesViewModel]
  end
  subgraph Map[Map/]
    Level --> Canvas[MapCanvas: item and followed lines yellow; old and new owners modified]
  end
```

No new drawing for the result: moved boxes and lines already draw yellow, and modified ones keep
their usual look.
