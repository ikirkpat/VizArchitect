# Flow: divide a region into sub-regions (breakdown 5.3)

```mermaid
flowchart LR
  U1([Add sub-region]) --> D
  U2([Make Sub-region]) --> Mk
  U3([Share Equally]) --> Sh
  U4([Drag a sub-region]) --> Dr
  U5([Drag a border]) --> Bo
  subgraph ViewModels
    D[RegionDialogViewModel.ForAddSubRegion: ID, name, description, color]
    Mk[RegionMenu]
    Sh[RegionMenu]
    Mv[Level.MoveSubRegion]
    Ar[Level.ArrangeRegions]
    Tk[Level.DropInRegion]
  end
  subgraph Map
    Dr[RegionDrop.TargetOf] -->|inside the outer region| Mv
    Dr -->|outside| Tk
    Bo[RegionSlicer.ShareAt, never smaller than its needs] --> Ar
  end
  subgraph Api[Core.Api]
    D -->|OK| A[AddSubRegion]
    Mk --> M[MakeSubRegion]
    Sh --> E[ShareRegionEqually: the sub-regions shown]
    Mv --> V[MoveSubRegion: after which one]
    Ar --> R[ArrangeRegions: shares]
    Tk --> O[MoveToRegion]
  end
  A --> Ch[Changed: RegionSlicer fits them, the region grows if it has to]
  M --> Ch
  E --> Ch
  V --> Ch
  R --> Ch
  O --> Ch
```

- **Add sub-region** is on every region's menu, sub-regions included. **Make Sub-region** is on free nested
  regions. **Share Equally** shows when the region has at least two sub-regions on the level.
- While a sub-region is dragged inside its region, the others make room for it on screen. Core is asked once,
  on release.
- A border between two sub-regions writes both shares; a border with free space writes one.
- Growing to fit happens when the map is drawn. It's never written, so it's never unsaved work or a plan
  change.
