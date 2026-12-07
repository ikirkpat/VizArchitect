# D4 option C: Background planned view

## Changes

| Layer | File | Change |
|---|---|---|
| ApiAdapters | as option B | |
| Editing | `OpenSystem` | `RaiseChanged` starts the planned view's merge on a background thread and raises `Changed` on the owner thread when it's done; edits made meanwhile wait or queue |
| Editing | `SetPlanEntryChange` | Uses the last finished planned view as "before" instead of merging again |
| ApiAdapters | `OpenSystemApi` | `Current`, `PlanChanges` and other owner-thread reads use the last finished view; a new snapshot is taken when it's ready |
| Desktop / CLI | every plan edit | `Changed` arrives later than the call returns; screens already reload on `Changed` |
| Docs | Core and Core.Api module docs | The threading rules for writes and `Changed` change |

## Trade-offs

- ✅ The most work off the UI thread, for every plan edit, not just moves.
- ⚠️ Changes the timing of every plan edit: a second edit can arrive before the first one's view
  is ready, so edits must be queued or refused.
- ⚠️ Reaches well beyond moving code items, and every plan-edit test's timing.
- ⚠️ Changes documented threading rules in two module docs.

## Class diagram

```mermaid
classDiagram
  class OpenSystem { RaiseChanged(): background merge [CHANGED]; PlannedView: last finished [CHANGED] }
  class SetPlanEntryChange { before = last view [CHANGED] }
  class OpenSystemApi { snapshot when the view is ready [CHANGED] }
  OpenSystemApi --> OpenSystem
  OpenSystem --> SetPlanEntryChange
```

## Flow

```mermaid
flowchart LR
  subgraph Owner[owner thread]
    M[MoveCodeNode] --> A[Apply] --> Start[start planned view merge]
    Done[view ready] --> Ch[Changed]
  end
  subgraph BG[background]
    Start --> Merge[OverlayMerge.Build] --> Done
  end
```
