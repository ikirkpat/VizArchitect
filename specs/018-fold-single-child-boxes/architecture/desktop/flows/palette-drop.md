# Flow: Drop a palette entry on a level of a folded box (request 3)

```mermaid
flowchart TB
  User([Planner]) --> Over[drags a palette entry over a folded box]
  subgraph Map[Map control]
    DO[OnDragOver: BoxAt → level under pointer; if in a chain, highlight its label line]
    DL[OnDragLeave: clear highlight]
    Drop[OnDrop → DropPaletteItem: into = BoxAt = that level]
  end
  subgraph VM[View models]
    PD[PaletteDropCommand → DropFromPalette → CodeLevelViewModel.DraftPlaceFor into]
    Draft[details panel draft → AddCodeNode]
  end
  subgraph Core[Core.Api, unchanged]
    Add[IOpenSystem.AddCodeNode → Changed]
  end
  Over --> DO
  DO -- leaves --> DL
  DO -- drops --> Drop --> PD --> Draft --> Add
  Add -- reload: new child → chain unfolds at that level --> Fold[fold-and-lay-out]
```

An existing box dragged over a label line moves as today (request 3.4): `StartDrag` moves the
chain top if the box is itself folded, and the release only checks `PackageDrop`.
