# Flow: divide a region into sub-regions (breakdown 5.3)

```mermaid
flowchart LR
  Caller([Desktop or CLI]) --> A[AddSubRegion]
  Caller --> K[MakeSubRegion]
  Caller --> V[MoveSubRegion]
  Caller --> Q[ShareRegionEqually]
  subgraph Core
    A --> P{plan open?}
    K --> P
    V --> P
    Q --> P
    P -- no --> Ch[The matching ISystemChange]
    P -- yes --> En[RegionEntry fields]
    Ch --> S[SoftwareSystem.Regions]
    En --> S
    S --> S1["Added or made: next SubRegionNumber, no shape"]
    S --> S2["Moved: RegionDivision.PlaceAfter, saved for the level"]
    S --> S3["Shared: RegionDivision.EqualShares, saved for the level"]
  end
  S1 --> Done[Changed]
  S2 --> Done
  S3 --> Done
```

- With no saved share, a sub-region takes what its contents need. Core doesn't know how much that is; the
  desktop works it out when it draws. So growing the outer region to fit writes nothing.
- Dragging a border uses `ArrangeRegions` with shares. Taking a sub-region out uses `MoveToRegion`.
- A sub-region is divided by the same writes, with the sub-region as the parent.
- Reordering is the only one of these a plan doesn't list as a change.
