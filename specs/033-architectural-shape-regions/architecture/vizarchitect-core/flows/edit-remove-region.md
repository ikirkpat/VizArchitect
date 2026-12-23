# Flow: edit, rename, recolor and remove a region (breakdown 7, 11)

```mermaid
flowchart TB
  Caller([Desktop or CLI]) --> E[EditRegion]
  Caller --> C[SetRegionColor]
  Caller --> K[RegionRemovalCheckFor]
  K --> Q{nested regions?}
  Q -- "yes: desktop asks with a list, CLI reports" --> R[RemoveRegion, or RemoveItems for several]
  Q -- no --> R
  subgraph Core
    E --> P{plan open?}
    C --> P
    R --> P
    P -- no --> Ch[EditRegionChange or RemoveRegionChange]
    P -- yes --> En[RegionEntry; placements and links in the same step]
    Ch --> S
    En --> S[SoftwareSystem.Regions]
    S --> S1["New ID: placements, nested regions, levels and connections follow"]
    S --> S2["Removed: nested regions and connections go, nodes move to the region around it"]
  end
  S1 --> Done[Changed, with the ID change]
  S2 --> Done
```
