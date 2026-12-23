# Flow: put a region in another's middle, or take it out (breakdown 1.2.2, 2.3.2, 8)

```mermaid
flowchart TB
  Caller([Desktop drop, or CLI --middle-of]) --> Chk
  subgraph Api[ApiAdapters]
    Chk[SurroundCheckFor] --> D[Refusal, connections dropped]
    W[SurroundRegion: outer, or none] --> P{plan open?}
  end
  subgraph Systems
    Why["RegionSurrounding.WhyRefused: not hollow, middle taken, a circle, or one is inside the other"]
    N[RegionNesting: the outer one's parent is now the inner one's]
    M[SoftwareSystem.SurroundRegion]
  end
  Chk --> Why --> N
  D -->|refused| Stop([Show why])
  D -->|drops something: desktop asks, CLI reports| W
  D -->|drops nothing| W
  subgraph Editing
    P -- no --> Ch[SurroundRegionChange]
  end
  subgraph Planning
    P -- yes --> En[RegionEntry of the outer region: middle]
  end
  Ch --> M
  En --> M
  M --> In["In: the outer one names it and takes its size; its own center, size, parent and sub-region number go"]
  M --> Out["Out: it takes the shared size on every level; the outer middle keeps its size"]
  In --> Done[Changed]
  Out --> Done
```

- Connections only drop when the inner region moves into a region it's connected to, which is the outer
  one's parent. The layers of an onion can always be connected to each other.
- Taking a region out takes what it surrounds with it, since that link is on the region itself.
- After it's taken out, the inner region gets the outer one's parent as its own, unless the caller moves
  it elsewhere.
