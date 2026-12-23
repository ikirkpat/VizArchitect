# Flow: move, resize and rotate a region (breakdown 2.3, 5.2, 8, 9)

```mermaid
flowchart LR
  U([Drag the region, an edge or corner, or the rotation anchor]) --> H
  subgraph Map
    H[RegionHandles.HandleAt] --> K{what's dragged?}
    K -- region --> Mv[Move]
    K -- edge or corner --> Rs[ResizedBy, never smaller than the contents]
    K -- anchor --> Rt[TurnedTo the pointer]
    K -- inner edge or slice border --> Rs
    Mv --> Dw[Redraw on screen only: contents, nested regions and lines follow]
    Rs --> Dw
    Rt --> Dw
    Dw --> Rl[Release: RegionGeometry.OffsetFrom]
  end
  subgraph ViewModels
    Rl --> L[Level.ArrangeRegions]
  end
  subgraph Api[Core.Api]
    L --> A[ArrangeRegions: one write]
  end
  A -- locked or refused --> Bk[ShowError, region goes back]
  A --> Ch[Changed: every window redraws]
```

- An inner edge of a hollow region, or the outer edge of the one it surrounds, is the same edge: dragging
  it resizes both on screen, and writes one middle size.
- Dragging a layer moves it and everything in its middle. Dropping an inner layer elsewhere takes it out:
  see [surround-region.md](surround-region.md).
- A sub-region has no anchor and no outer handles, only its borders: see [divide-region.md](divide-region.md).
- Core is asked once, on release, so dragging stays as smooth as for any box.
- Turning a region turns the outline and the places of its contents around its center. Boxes, names
  and nested regions' text stay upright.
- Several selected regions move as one write. Handles and the anchor show on one selected region.
- While the app can't edit, the handles, anchor and region drags are off.
- Releasing a region over another region nests it: see [move-to-region.md](move-to-region.md).
