# D5 option A: each change records the items it touched

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Editing/ISystemChange.cs` | [CHANGED] `IReadOnlyList<PlanItemRef> Touched`, filled by `ApplyTo` |
| Core | `Editing/Changes/*.cs` (32) | [CHANGED] each adds the item(s) it changed, removed or added (a link: both ends) |
| Core | `Editing/PlanEditor.cs` | [CHANGED] a plan edit touches its entry's item |
| Core | `Editing/UnsavedPlaces.cs` | [NEW] the touched items since the last save; `IsTouchedIn(scope)` via `PlanItemRef.IsUnder`; cleared on save, discard and reload |
| Core | `Editing/OpenSystem.cs` | [CHANGED] adds each change's `Touched` |
| Core.Api | `IOpenSystem.cs` | [NEW] `bool HasUnsavedChangesIn(PlanItemRef? scope)` |
| Core tests | `UnsavedPlacesTests.cs`, a coverage test that every change fills `Touched` | [NEW] |

## API contract change

```
IOpenSystem.HasUnsavedChangesIn(PlanItemRef? scope) : bool    [NEW]
```

## Trade-offs

- ✅ Asking is a set lookup, cheap enough for every tab after every change.
- ✅ Exact: it names what was changed.
- ⚠️ 32 change classes each say what they touched; a coverage test guards new ones.
- ⚠️ Changing a thing back by hand keeps the mark until save (as the title does today).

## Class diagram

```mermaid
classDiagram
  class ISystemChange { Touched [NEW]; ApplyTo() }
  class UnsavedPlaces { [NEW] Add(items); IsTouchedIn(scope); Clear() }
  class OpenSystem { HasUnsavedChanges; Places }
  class IOpenSystem { HasUnsavedChangesIn(scope) [NEW] }
  OpenSystem --> ISystemChange
  OpenSystem *-- UnsavedPlaces
  IOpenSystem ..> OpenSystem : OpenSystemApi
```

## Flow: a tab's mark

```mermaid
flowchart LR
  C["Apply(change)"] --> T["change.Touched"] --> U["UnsavedPlaces.Add"]
  E["Changed"] --> Tab["MapTabViewModel asks HasUnsavedChangesIn(place item)"] --> U2["UnsavedPlaces.IsTouchedIn"] --> M["mark on/off"]
  S["Save / Discard / reload"] --> X["UnsavedPlaces.Clear"]
```
