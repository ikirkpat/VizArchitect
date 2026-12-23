# Flow: edit, rename and remove a region (breakdown 11)

```mermaid
flowchart LR
  U1([Edit… or Rename…]) --> D
  U2([Remove, Delete or Backspace]) --> R
  subgraph ViewModels
    D[RegionDialogViewModel.ForEdit or RenameRegionDialogViewModel]
    R[Level.RemoveSelected] --> Q{nested regions?}
    Q -- yes --> Cf[Confirm, listing them]
  end
  subgraph Api[Core.Api]
    D --> E[EditRegion]
    R --> K[RegionRemovalCheckFor]
    K --> Q
    Q -- no --> W[RemoveRegion, or RemoveItems for several]
    Cf -- continue --> W
  end
  E --> Ch[Changed: box keeps its spot under a new ID]
  W --> Ch
```

For a sub-region, the Edit dialog has no shape or Hollow choice. Its shape comes from the region around it.
