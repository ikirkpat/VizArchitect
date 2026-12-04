# Flow: Show Connected Nodes (request 6, 6.1, 6.2, 7, 7.1, 7.2)

```mermaid
flowchart TB
  User([Architect]) --> RC[right-click a box]
  subgraph Views
    RC --> Menu[box menu]
  end
  subgraph VM[MapLevelViewModel]
    Can{a box joined to it by allLines is hidden by Hide or Diffs Only?}
    Item[ShowConnectedNodesMenuItem listed after Hide]
    Run[ShowConnectedNodes]
    N[neighbours = far ends of allLines touching the box or a box inside it]
    H[for each hidden neighbour: remove from Hide's list; add to shownByHand when IsOutsideDiffs]
    C{connections hidden?}
    B[add box–neighbour pairs to connectionsShownBetween]
    R[reload level]
  end
  Menu --> Can
  Can -- yes --> Item --> Run --> N --> H --> C
  Can -- no --> Skip[not listed]
  C -- yes --> B --> R
  C -- no --> R
```

- One step out only. Boxes left off by View toggles (external packages, platform libraries, other
  build units) aren't in `allLines`, because Core never returned them, so they stay off.
- It works with no plan open, for neighbors hidden by Hide. On the method flow, the item is
  offered only while Diffs Only is on, since that's the only way a flow node gets hidden.
- `connectionsShownBetween` is cleared by Show All Connections and Hide All Connections, as
  `connectionsShownTo` and `connectionsShownFrom` are.
