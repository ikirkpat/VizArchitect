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
    S --> S2["Removed: nested regions and connections go, nodes move to the region around it, what it surrounds stays"]
    S --> S3["Made solid: what it surrounds comes out, with the shared size and no saved center"]
  end
  S1 --> Done[Changed, with the ID change]
  S2 --> Done
  S3 --> Done
```

- Removing a middle layer of an onion makes the layer outside it surround the layer inside it, at the
  inner one's size.
- Removing an outermost layer leaves the inner one at the same center.
- A sub-region that's removed leaves free space; the others keep their shares.
