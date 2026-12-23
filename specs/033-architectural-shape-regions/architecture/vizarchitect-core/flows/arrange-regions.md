# Flow: move, resize, rotate and reset regions (breakdown 8, 8.2, 8.4, 9)

```mermaid
flowchart LR
  Caller([Desktop on release, or CLI]) --> A
  Reset([View → Reset Layout, or CLI --reset]) --> R
  subgraph Api[ApiAdapters]
    A[ArrangeRegions: level, places] --> P{plan open?}
    R[ResetRegions: level] --> P
  end
  subgraph Editing
    P -- no --> Ch[ArrangeRegionsChange: edit lock, unsaved work]
  end
  subgraph Planning
    P -- yes --> En[RegionEntry fields: arrangement.part.level]
  end
  subgraph Systems
    Ch --> S[SoftwareSystem: replace or clear each region's RegionArrangement for the level]
    En --> S
  end
  S --> Done[Changed: every window redraws the level]
```

- A center is measured from the surrounding region's center, before that region is turned (D3). A
  region with nothing around it is measured from the map's origin.
- Rotation is kept between 0 and 360 degrees. A width or height must be more than zero.
- Core saves the size as asked. "Never smaller than what's inside" depends on how big boxes are drawn,
  so the map grows the outline when it draws it.
- Only the moved regions are written. Regions nested in them follow without changing.
- In a field name the part comes before the level, since a level's text can hold dots. Numbers are
  written the same way in every language setting.
