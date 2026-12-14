# Flow: get back what Primarily Nodes hid (request 3.1.2)

Show Connected Nodes, Show Hidden… and Show All Hidden are unchanged. They see the boxes hidden by
whichever mark is in force.

```mermaid
flowchart TB
  User([Architect]) --> Box[box menu → Show Connected Nodes]
  User --> Hidden[View → Show Hidden… / Show All Hidden]
  subgraph VM[MapLevelViewModel]
    H[hiddenByDiffsOnly: from the mark in force CHANGED]
    S[neighbors in allLines that are hidden → shownByHand]
    A[Show All Hidden: clear lists, TurnOffDiffsOnly]
    R[ReplaceBoxes / ReplaceLines]
  end
  Box --> H --> S --> R
  Hidden --> H
  Hidden --> A --> R
```

- A neighbor brought back this way stays shown while Show Only Diffs is on, whichever way
  Primarily Nodes is set.
