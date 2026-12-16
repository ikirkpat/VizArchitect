# Flow: pick a link (request action 2)

```mermaid
flowchart TD
  subgraph View[Desktop map]
    C([User clicks a line or its label]) --> LA[MapCanvas.LineAt unchanged]
    LA --> DL[DrawnLines: pair lines now 14 apart CHANGED by see-links-both-ways]
    DL --> Near{IsNear: within 6 of this line?}
    Near -- yes --> Pick[that line's link is selected]
    Near -- no --> Next[next drawn line]
  end
```

Nothing in this flow changes itself; it reaches each line of the pair because the lines no longer
share a path.
