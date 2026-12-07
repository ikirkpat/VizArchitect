# D1 option A: Tagged link entries

## Changes

| Layer | File | Change |
|---|---|---|
| Planning | `Planning/PlanFields.cs` | New `FollowsKind`, `FollowsComponentId`, `FollowsBuildUnitId`, `FollowsPackage`, `FollowsKey`: the moved item a link entry belongs to (the `Uses…` fields' pattern) |
| Planning | `Planning/PlanEditor.cs` | `FollowMoveLinks(entries, moved, added, removed)` writes the tagged link entries; folding a move that matches the actual state again drops its tagged entries too |
| Editing | `Editing/Changes/RevertPlanItemChange.cs` | Reverting a code item drops the link entries tagged with it or anything inside it |
| ApiAdapters | `OpenSystemApi.MoveCodeNode` | One `SetPlanEntryChange` with the move edit and the link edits |

No change to the plan file shape: entry fields are already a free map.

## Trade-offs

- ✅ Links stay plain `LinkEntry`s: statuses, the change list, Diffs Only and Revert Change on a
  single link need no change.
- ✅ Revert undoes exactly what the move did, never a hand-made link.
- ✅ Follows the multi-edit `SetPlanEntryChange` already used for one action writing several entries.
- ⚠️ A plan file grows a few fields on those link entries.
- ⚠️ Reverting only the link (not the move) leaves the move without the link; a later recheck
  doesn't add it back. That's the planner's choice, as with any link today.

## Class diagram

```mermaid
classDiagram
  class PlanEditor {
    +Fold(entries, edit, actual, planned)
    +FollowMoveLinks(entries, moved, added, removed) [NEW]
  }
  class LinkEntry { Fields: follows* [NEW] }
  class RevertPlanItemChange { drops entries tagged with the item [CHANGED] }
  class SetPlanEntryChange { edits: move + link edits }
  SetPlanEntryChange --> PlanEditor
  PlanEditor --> LinkEntry
  RevertPlanItemChange --> PlanEditor
```

## Flow: move with link changes

```mermaid
flowchart LR
  subgraph Api[OpenSystemApi]
    M[MoveCodeNode] --> Chk[BuildUnitDependencies.ChangedBy move]
    Chk --> Ch[SetPlanEntryChange: move edit + tagged link edits]
  end
  subgraph Planning
    Ch --> F[PlanEditor.Fold each edit]
    F --> O[OverlayMerge.Build: refuse all if flagged]
  end
  O --> Plan[(plan entries)]
```
