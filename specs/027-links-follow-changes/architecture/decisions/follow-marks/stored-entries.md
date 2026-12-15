# D1 option B: Save tagged entries

When an edit is folded, `PlanEditor` saves an entry for each follower, tagged with the item whose
change caused it (like `FollowMoveLinks`). The change list and revert skip tagged entries.

## Changes

| Layer | File | Change |
|---|---|---|
| Core, Planning | `Planning/PlanEditor.cs` CHANGED | `Fold` of a removal adds a `Removed` `LinkEntry` for each link into the item (or anything inside it) and a `Removed` `FlowStepEntry` for each step using a removed member, tagged `follows…`. `Fold` of a member edit adds a "marked" entry per link ending at it, per caller and per step using it, and replaces them when the signature changes again; folding back to the code drops them. |
| Core, Planning | `Planning/PlanEntryChange.cs` CHANGED | Adds `Marked`: a link can't be changed today (`LinkEntry.Edit` throws), so a modified mark needs its own kind of entry. |
| Core, Planning | `Planning/Entries/*Entry.cs` CHANGED | Apply `Marked` (no-op on the shown system); `LinkEntry` accepts it. |
| Core, Planning | `Planning/PlannedSystem.cs` CHANGED | `Marked` → `Modified` status; marked entries kept out of `ChangedPlaces`. |
| Core, Planning | `Planning/PlanChangeTree.cs` CHANGED | Skips tagged entries. |
| Core, Editing | `Editing/Changes/RevertPlanItemChange.cs` CHANGED | Drops entries tagged with the reverted item; refuses reverting a tagged one. |
| Core, Storage | plan file reader/writer CHANGED | Reads and writes `marked`. |
| Core.Api, Desktop, CLI | — | Unchanged. |

## API contract change

None. The plan file format gains a `marked` change.

## Trade-offs

- ✅ The plan file says on its own what each change takes along.
- ⚠️ Goes stale: a caller a later code refresh finds, or a link added to the item after it was
  removed, isn't covered until the cause is edited again.
- ⚠️ Revert, fold-back and every edit to a cause need cleanup code, the same kind that bug 002
  (group revert leaving changes behind) came from.
- ⚠️ A new entry change, plus a plan file format change.

## Class diagram

```mermaid
classDiagram
  class PlanEditor {
    +Fold() CHANGED
    -FollowRemoval() NEW
    -FollowSignature() NEW
  }
  class PlanEntryChange {
    Added
    Removed
    Changed
    Marked NEW
  }
  class PlannedSystem {
    +StatusOf() CHANGED
  }
  class PlanChangeTree {
    +Build() CHANGED skips tagged
  }
  class RevertPlanItemChange {
    CHANGED drops tagged
  }
  PlanEditor --> PlanEntryChange
  PlannedSystem --> PlanEntryChange
  RevertPlanItemChange --> PlanEditor
```

## Flow chart (removing a node under a plan)

```mermaid
flowchart LR
  subgraph Apps
    U[Desktop / CLI remove]
  end
  subgraph Api
    A[OpenSystemApi]
  end
  subgraph Core
    E[PlanEditor.Fold CHANGED: removal + tagged follower entries]
    P[(plan file: entries incl. marked NEW)]
  end
  U --> A --> E --> P
```
