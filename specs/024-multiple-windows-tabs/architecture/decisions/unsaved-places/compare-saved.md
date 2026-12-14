# D5 option B: compare with the state as last saved

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Editing/OpenSystem.cs` | [CHANGED] keeps a copy of the system (and open plan) as last read or saved |
| Core | `Editing/SavedStateDiff.cs` | [NEW] compares the current system with the copy under a scope, item by item |
| Core.Api | `IOpenSystem.cs` | [NEW] `bool HasUnsavedChangesIn(PlanItemRef? scope)` |

## API contract change

```
IOpenSystem.HasUnsavedChangesIn(PlanItemRef? scope) : bool    [NEW]
```

## Trade-offs

- ✅ No change class needs to say what it touched.
- ✅ Changing a thing back clears its mark.
- ⚠️ A second copy of the system in memory.
- ⚠️ Each ask diffs a subtree, which grows with the system; every tab asks after every change,
  so it has to run in the background.

## Class diagram

```mermaid
classDiagram
  class OpenSystem { SavedCopy [NEW] }
  class SavedStateDiff { [NEW] HasDifferenceUnder(scope) }
  OpenSystem --> SavedStateDiff
```

## Flow: a tab's mark

```mermaid
flowchart LR
  E["Changed"] --> Tab["tab asks in background"] --> D["SavedStateDiff(current, saved, scope)"] --> M["mark on/off"]
```
