# Flow: put nodes and regions in a region, or take them out (breakdown 4, 5)

```mermaid
flowchart TB
  U1([Move to Region… or Remove from Region]) --> Mn
  U2([Drag boxes]) --> Dg
  subgraph Map
    Dg[Drag past the threshold] --> Hv[RegionDrop.TargetOf: innermost region under the pointer]
    Hv --> Lk[Drop target look, or not allowed]
    Lk --> Rl[Release]
  end
  subgraph ViewModels
    Mn[RegionMenu] --> Pk[MoveToRegionDialogViewModel: pick a region]
    Dg --> SD[StartRegionDrag]
    Rl --> Dr[Level.DropInRegion]
    Pk --> RM
    Dr --> RM[RegionMoves.Move]
    RM --> Q{anything dropped?}
    Q -- yes --> Cf[IDialogService.Confirm with the list]
  end
  subgraph Api[Core.Api]
    SD --> Tg[RegionTargetsFor, in the background]
    Tg --> Lk
    RM --> Ck[MoveToRegionCheckFor]
    Ck --> Q
    Q -- no --> W[MoveToRegion]
    Cf -- continue --> W
  end
  Cf -- cancel --> Bk[Boxes go back, nothing changes]
  Ck -- refused --> Er[ShowError with the reason]
```

- A hollow region takes only what's dropped on its band. A region dropped on an empty middle goes in it
  ([surround-region.md](surround-region.md)); a node dropped there is in neither region.
- A sub-region dropped inside its own outer region is reordered ([divide-region.md](divide-region.md)).
- A drop is read in this order: a region under the pointer that isn't the item's own, then today's
  package group, code and component drops, then "left its region". Dropping a build unit on another
  component still moves it there.
- Placing a node adds nothing to the node itself. The level reloads on `Changed`.
- Move to Component…, code paste and package group drops first call `PlacementsDroppedByMove`, and ask
  the same way when it lists anything.
