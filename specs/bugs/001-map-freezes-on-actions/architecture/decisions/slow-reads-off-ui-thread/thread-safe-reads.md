# Option A: Thread-safe reads, desktop runs them in the background

## Changes

| Layer | File | Change |
|---|---|---|
| Core Api | `VizArchitect.Core.Api/IOpenSystem.cs` | Doc only. `Current`, `CodeMapFor`, `LinkTargetsFor` and `Find` are safe to call from any thread. They show the system as of the last `Changed`. |
| Core | `ApiAdapters/ReadSnapshot.cs` [NEW] | An unchanging copy of what reads need: the shown system (a `Copy()` when no plan is open), the planned view, the marked-new build units, the code location, and a lazy `CodeIndex` and `CodeSpotFinder`. |
| Core | `ApiAdapters/OpenSystemApi.cs` [CHANGED] | Reads take the current `ReadSnapshot`, swapped out whole on each `Changed`. The `codeIndex` and `spotFinder` fields go. |
| Desktop | `ViewModels/MapLevelViewModel.cs`, `ComponentLevelViewModel.cs`, `CodeLevelViewModel.cs` [CHANGED] | Build the request on the UI thread, call Core with `Task.Run`, and fill the boxes back on the UI thread. |

## Trade-offs

- ✅ No Api signature changes. The CLI, `FakeOpenSystem` and the Api tests stay as they are.
- ✅ Caches belong to one copy of the state, so they need no clearing and no locks.
- ✅ A folder reload in the middle of a read can't tear it.
- ⚠️ With no plan open, each change makes a shallow copy of the system's lists. That's cheap,
  since the items themselves are records that never change.
- ⚠️ The Api's signatures don't say which reads are slow. Only the docs do.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    CodeMapFor(request) CodeMapDto
    LinkTargetsFor(source, point) LinkTargetsDto
  }
  class OpenSystemApi {
    [CHANGED] -snapshot ReadSnapshot
  }
  class ReadSnapshot {
    [NEW]
    Shown SoftwareSystem
    Planned PlannedSystem?
    Index CodeIndex (lazy)
    Spots CodeSpotFinder (lazy)
  }
  class MapLevelViewModel {
    [CHANGED] Task.Run(CodeMapFor)
  }
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> ReadSnapshot
  MapLevelViewModel --> IOpenSystem
```

## Flow (start a call)

```mermaid
flowchart LR
  subgraph Desktop
    Click[Click source point] --> Run["MapActivity.Run"] --> TR["Task.Run"]
  end
  subgraph Core
    TR --> API["LinkTargetsFor"] --> Snap["ReadSnapshot (no lock)"] --> Verdicts["Verdicts (hash set)"]
  end
  Verdicts --> Fill["Fill Linking on UI thread"]
```
