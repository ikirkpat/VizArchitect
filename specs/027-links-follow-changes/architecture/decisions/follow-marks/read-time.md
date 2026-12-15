# D1 option A: Work it out when read

`PlannedSystem` works out, once per planned system, what follows the plan's changes, and folds it
into `StatusOf`. Nothing is added to the plan file.

## Changes

| Layer | File | Change |
|---|---|---|
| Core, Planning | `Planning/ChangeFollowers.cs` NEW | Built lazily from the shown system, the applied entries and the signature rule. Holds: links with no entry of their own whose **target**, or an item holding it, is removed; flow steps whose used member (or an item holding it) is removed; members whose change holds a signature field; the links ending at those members, their callers (the links' sources) and the flow steps using them. One pass over `Shown.AllLinks()` and every method flow, like `FollowedLinkPlaces`. |
| Core, Planning | `Planning/PlannedSystem.cs` CHANGED | `WholeStatusOf`: after the item's own chain, a link also checks its target's chain and a step its used member's chain → `Removed`. `FindStatusOf`: an item `ChangeFollowers` marks gets `Modified` (only when its whole status isn't new or removed). `FindPlacesHoldingChanges`: the parents of every follower ripple up too, as an explicit removal or change does. |
| Core, Planning | `Planning/PlanFields.cs` CHANGED | The signature rule (see D2). |
| Core, Planning | `PlanChangeTree`, `PlanEditor`, `RevertPlanItemChange`, `OverlayMerge` | Unchanged. The change list lists only `ChangedPlaces`, so followers stay off it; reverting drops the cause's entry, so its followers go with it. |
| Core.Api, Desktop, CLI | — | Unchanged. |

## API contract change

None.

## Trade-offs

- ✅ Same as today's rule for links out of a removed item, so one rule covers both directions.
- ✅ Can't go stale: a caller found in a later code refresh, or a link added after the removal, is
  covered on the next read.
- ✅ Revert and "edited back to the code" need no cleanup code: the cause's entry goes, so do its
  followers.
- ✅ No plan file change; old plans get the new behavior with nothing to migrate.
- ⚠️ One more pass over every link and flow step per planned system (once, cached). Same cost
  `FollowedLinkPlaces` already pays when a move is in the plan.
- ⚠️ Anything that reads the plan file without `PlannedSystem` won't see the followers. Nothing
  does today.

## Class diagram

```mermaid
classDiagram
  class PlannedSystem {
    +StatusOf(place) PlanStatusSet
    -WholeStatusOf(place) CHANGED
    -FindPlacesHoldingChanges() CHANGED
  }
  class ChangeFollowers {
    <<NEW>>
    +IsRemovedWithTarget(link) bool
    +IsRemovedWithUse(step) bool
    +IsMarked(place) bool
    +Places() places
  }
  class PlanFields {
    +IsSignatureField(name) bool NEW
  }
  class SoftwareSystem {
    +AllLinks()
    +IsRemoved(place)
  }
  PlannedSystem --> ChangeFollowers : builds lazily
  ChangeFollowers --> SoftwareSystem : shown
  ChangeFollowers --> PlanFields
```

## Flow chart (reading a status)

```mermaid
flowchart LR
  subgraph Readers
    R[CodeMapBuilder, LineTally, FlowMapper, DiffFocus, PlanChangeTree, SystemMapper]
  end
  subgraph Planning
    S[PlannedSystem.StatusOf]
    W[WholeStatusOf: own chain, then target / used member chain CHANGED]
    F[ChangeFollowers NEW: marked links, callers, steps]
  end
  R --> S --> W
  S --> F
  W --> Shown[(shown SoftwareSystem)]
  F --> Shown
```
