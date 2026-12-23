# Flow: placements follow their nodes (breakdown 4.4, 4.8, 14.1)

```mermaid
flowchart LR
  R1([Rename or move a node]) --> RP
  R2([Remove a node]) --> DR
  R3([Generate or refresh code]) --> G
  subgraph Editing
    G[GenerateCodeChange]
  end
  subgraph Systems
    RP[RePointRegions: placements and level keys, beside RePointLinks]
    DR[Drop its placement, and arrangements for its level]
    PR[PruneRegionPlacements: before and after]
  end
  G --> PR
  PR --> Q{on this machine before, gone now?}
  Q -- yes --> Drop[Drop the placement, keep the region]
  Q -- "no: never seen here" --> Keep[Keep it, not shown]
  RP --> Done[Changed]
  DR --> Done
  Drop --> Done
  Keep --> Done
```

- Something added inside a placed node is implicitly in the region. Nothing is saved for it.
- If a refresh finds that a placed node now sits inside another placed node, the outer placement wins,
  since the inner one would break the "nothing inside a placed node" rule.
