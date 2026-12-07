# Flow: A line change starts or undoes a fold (request 5)

```mermaid
flowchart TB
  User([Architect]) --> Act{Hide All / Show All Connections, Show Connections To/From, hide or show a line's far end, link removed or added}
  subgraph VM[View models]
    RL[ReplaceLines / OnConnectionsChanged: Lines refilled]
  end
  subgraph Map[Map control]
    LC[OnLinesChanged CHANGED: placements stale, not only redraw]
    Sync[SyncPlacements → BoxFolding with the new line ends]
    Draw[redraw: folded or unfolded]
  end
  Act --> RL --> LC --> Sync --> Draw
```
