# Option A: Each level listens, and reloads only when shown

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop view models | `MapLevelViewModel.cs` [CHANGED] | `IsShown`: set to true, it reloads if the level is out of date. On `Changed`, it ends linking, then reloads if shown, or marks itself out of date if not. `Close()` unsubscribes. `Reload` becomes `Task ReloadAsync(idChange)`, run through `MapActivity`. Results from an earlier reload are dropped (a reload counter). |
| Desktop view models | `SystemMapViewModel.cs` [CHANGED] | The `Level` setter hides the old level and shows the new one. Closing a code level, a grouping change and closing the system call `Close()`. |
| Desktop view models | `ComponentLevelViewModel.cs`, `CodeLevelViewModel.cs`, `SystemLevelViewModel.cs`, `WorldLevelViewModel.cs` [CHANGED] | Override `ReloadAsync`. Component and code levels fetch their code map in the background (D1). The first load happens when the level is first shown, not in the constructor. |
| Docs | desktop `conventions.md` | Adds that a level reloads only while it's shown. |

## Trade-offs

- ✅ The smallest change, and the convention stays as written.
- ✅ A change costs one level's reload, whatever the planner opened before.
- ⚠️ Item ID changes (`IdChange`) seen while a level was hidden must be kept until it reloads, so
  boxes keep their spots. Each level keeps the ID changes it hasn't applied yet.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel {
    [NEW] IsShown bool
    [NEW] Close()
    [CHANGED] ReloadAsync(idChange) Task
    -isOutOfDate bool
    -pendingIdChanges
  }
  class SystemMapViewModel {
    [CHANGED] Level (shows and hides)
  }
  SystemMapViewModel --> MapLevelViewModel : IsShown, Close()
  MapLevelViewModel --> IOpenSystem : Changed
```

## Flow (a change with three levels opened)

```mermaid
flowchart LR
  Change[Changed] --> Shown["Level shown: reload"]
  Change --> Hidden["Hidden levels: mark out of date"]
  Back["Planner goes back"] --> Show["IsShown = true"] --> Reload["Reload through MapActivity"]
```
