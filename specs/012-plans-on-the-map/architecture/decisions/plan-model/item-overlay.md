# Option B: Item overlay

A plan is a set of **overlay entries**, one per item it touches, keyed by the item's place in the
actual state (or a new key for added items): `added` (the item's fields), `removed`, or `changed`
(the fields that differ, including a new ID or a new parent). Core merges the entries into a copy
of the actual state to get the shown system. Statuses are read straight off the entries.

## Changes

| Layer | File | Change |
|---|---|---|
| Domain | `Systems/SoftwareSystem.cs` | `Plans` list; `AddPlan`, `EditPlan`, `RemovePlan`, `SetOverlayEntry`, `RevertPlanItem` |
| Domain | `Planning/Plan.cs` [NEW] | ID, title, description, links, created/updated, `Entries` keyed by item |
| Domain | `Planning/OverlayEntry.cs` [NEW] | `Added`, `Removed`, `Changed(fields)` per item kind |
| Domain | `Planning/OverlayMerge.cs` [NEW] | merges entries into a copy, in containment order (components before build units before code) |
| Domain | `Planning/OverlayRules.cs` [NEW] | checks the merged result: unique IDs and names, links that pair points, loops, parents that exist |
| Domain | `Planning/PlannedSystem.cs` [NEW] | the shown system, statuses per item, flags, change tree |
| Editing | `Editing/Changes/*PlanChange.cs` [NEW] | `AddPlanChange`, `EditPlanChange`, `RemovePlanChange`, `SetOverlayEntryChange`, `RevertPlanItemChange` |
| Storage | `Storage/PlanFileDocument.cs`, `OverlayEntryFileDocument.cs` [NEW] | `plans/<id>.json`: details plus entries |
| Storage | `Storage/JsonSystemFolderStore.cs` | read and write `plans/`; format version 6 |

## Trade-offs

- ✅ The plan file reads as the end result: one entry per touched item.
- ✅ Statuses are read directly from entries; no replay.
- ✅ Revert is "delete the entry", with no later steps to break.
- ⚠️ The merge can't call `SoftwareSystem`'s edit methods one by one (they'd reject in-between
  states), so the rules get checked a second time in `OverlayRules`. That breaks DRY and the Core
  rule that domain rules live in `Systems/`.
- ⚠️ Entries are keyed by the item's place in the actual state, so a rename of a parent has to
  re-key every entry under it.
- ⚠️ Flags only catch "the item is gone"; a change that breaks a rule in a subtler way (a name now
  clashing with a new actual-state item) needs its own check.

## Class diagram (planning in Core)

```mermaid
classDiagram
  class SoftwareSystem {
    Plans
    SetOverlayEntry()
    RevertPlanItem()
  }
  class Plan {
    Id
    Title
    Entries
  }
  class OverlayEntry {
    Item
    Kind
    Fields
  }
  class OverlayMerge {
    Build(actual, plan) PlannedSystem
  }
  class OverlayRules {
    Check(shown)
  }
  class PlannedSystem {
    Shown
    StatusOf(item)
    Flags
  }
  SoftwareSystem "1" o-- "*" Plan
  Plan "1" o-- "*" OverlayEntry
  OverlayMerge ..> OverlayEntry
  OverlayMerge ..> OverlayRules
  OverlayMerge --> PlannedSystem
```

## Flow: show the system under a plan

```mermaid
flowchart LR
  subgraph Api
    A[OpenSystemApi.Current / CodeMapFor]
  end
  subgraph Planning
    B[OverlayMerge.Build]
    C[OverlayRules.Check]
  end
  A --> B --> C
  B -- entry's item gone --> D[flag entry]
  C -- rule broken --> D
  B --> E[PlannedSystem] --> A
```
