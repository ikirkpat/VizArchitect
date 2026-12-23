# Flow: collapse and expand a region (breakdown 10)

```mermaid
flowchart LR
  U([+/− toggle, or Collapse / Expand]) --> C
  subgraph ViewModels
    C[Level.CollapseCommand, ExpandCommand] --> S[Level's Collapsed and Expanded sets]
    S --> R[Reload]
  end
  subgraph Api[Core.Api]
    R --> M[CodeMapFor: ShowsRegions]
  end
  M --> L[Lines end at a collapsed region as depends on, with a breakdown]
```

A region is open unless it's in the level's `Collapsed` set. The sets belong to the window and are never
saved. A collapsed solid region is drawn at the usual box size in its own shape, at its center.

- A collapsed hollow region stays around its middle as a thin band with its name.
- Collapsing an inner layer pulls in the inner edge of the one around it, whose outer edge stays put.
- A collapsed sub-region stays a slice, only as big as its name needs. Its saved share isn't touched.
