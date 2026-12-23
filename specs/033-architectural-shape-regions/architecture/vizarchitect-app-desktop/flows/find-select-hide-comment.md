# Flow: find, select, hide and comment on regions (breakdown 12)

```mermaid
flowchart LR
  U1([View → Find]) --> F
  U2([Ctrl+drag or Ctrl+click]) --> S
  U3([Hide]) --> H
  U4([Comment, plan open]) --> C
  subgraph ViewModels
    F[FindDialogViewModel: ShowsRegions from the window]
    S[MapSelection, by box key]
    H[LevelHiding, by box key]
    C[CommentMenu: PlanItemRef.ForRegion or a line]
  end
  subgraph Api[Core.Api]
    F --> Fi[Find]
    C --> T[StartThread, ThreadsOn]
  end
  Fi --> G[Go to the region's level and center it]
```

- Selecting and hiding work on box keys (`region:<id>`), so they need no change of their own.
- Ctrl+drag selects a region when its whole outline is in the rectangle.
- A hidden onion layer leaves a gap. A hidden sub-region's space is free until it's shown again.
- With the view off, Find leaves regions out, since the map has none to show.
