# Option B: The system map listens for the level shown

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop view models | `MapLevelViewModel.cs` [CHANGED] | No subscription. Adds `Task OnSystemChanged(idChange)` and `MarkOutOfDate(idChange)`, called by the system map. |
| Desktop view models | `SystemMapViewModel.cs` [CHANGED] | Subscribes once. On `Changed`, it reloads `Level` and marks every other kept level out of date. On a level switch, it reloads the new level if it's out of date. |
| Docs | desktop `conventions.md` | "Each level subscribes" changes to "the system map tells the levels". |

## Trade-offs

- ✅ One place decides what reloads, so it's easy to see.
- ✅ No need for `Close()`, since levels hold no subscription.
- ⚠️ Changes a stated convention, and moves "any change ends linking" out of the level.
- ⚠️ The level's own tests can't raise `Changed` directly any more. They go through the system map.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel {
    [CHANGED] OnChanged() reloads Level, marks others
  }
  class MapLevelViewModel {
    [REMOVED] Changed subscription
    [NEW] OnSystemChanged(idChange) Task
    [NEW] MarkOutOfDate(idChange)
  }
  SystemMapViewModel --> IOpenSystem : Changed
  SystemMapViewModel --> MapLevelViewModel
```

## Flow (a change with three levels opened)

```mermaid
flowchart LR
  Change[Changed] --> SM[SystemMapViewModel]
  SM --> Shown["Level: reload"]
  SM --> Others["Others: mark out of date"]
```
