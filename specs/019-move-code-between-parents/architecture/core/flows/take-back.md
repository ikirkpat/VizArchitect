# Flow: Take the move back (request 7)

```mermaid
flowchart LR
  subgraph App[Desktop Revert Change / command line code revert, or move it back]
    Rev[RevertPlanItem item]
    Back[MoveCodeNode node, old place]
  end
  subgraph Editing
    Rev --> RevChange[RevertPlanItemChange]
    RevChange --> DropEntry[drop the item's entry and entries inside it]
    RevChange --> DropTagged[drop link entries tagged with it or inside it]
  end
  subgraph Planning
    Back --> Fold[PlanEditor.Fold: fields match the actual state → entry dropped]
    Fold --> DropTagged2[drop link entries tagged with it]
  end
  DropTagged --> Merge[OverlayMerge.Build: item, connections and links as the actual state has them]
  DropTagged2 --> Merge
  Merge --> Save[(plan entries)]
```
