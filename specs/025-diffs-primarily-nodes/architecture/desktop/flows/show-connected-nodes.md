# Flow: get back what Primarily Nodes or Show Removed hid (request 3.1.2, 5.5, 5.6)

Show Connected Nodes, Show Hidden… and Show All Hidden see every box hidden by Show Only Diffs
(with the answer in force) and by Show Removed.

```mermaid
flowchart TB
  User([Architect]) --> Box[box menu → Show Connected Nodes]
  User --> Hidden[View → Show Hidden…]
  User --> All[View → Show All Hidden]
  subgraph VM[MapLevelViewModel]
    H[hiddenByView: Show Only Diffs and Show Removed CHANGED]
    S[hidden neighbors in allLines → shownByHand and / or shownRemovedByHand CHANGED]
    P[picked boxes → shownByHand and / or shownRemovedByHand CHANGED]
    A[clear lists; TurnOffDiffsOnly; TurnOnShowRemoved NEW]
    R[ReplaceBoxes / ReplaceLines: a brought-back removed box brings its removed lines]
  end
  Box --> H --> S --> R
  Hidden --> H --> P --> R
  All --> A --> R
```

- A box brought back stays shown while Show Only Diffs stays on, whichever way Primarily Nodes is
  set, and while Show Removed stays off (Q11).
- Turning Show Removed on clears only `shownRemovedByHand`; turning Show Only Diffs off clears only
  `shownByHand`.
- Show All Hidden turns Show Only Diffs off and Show Removed on, on every level (Q14).
