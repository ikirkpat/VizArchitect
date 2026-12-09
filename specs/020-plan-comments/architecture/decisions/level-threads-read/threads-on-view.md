# D3 option A: One read per view

`IOpenSystem.ThreadsOn(ThreadViewRef view)` gives every thread that belongs on the view, each with
its place and the targets that can still be found. The level matches targets to its drawn boxes and
lines (through `PlanItemRefs` and the new `NoteLineRefs`), and `CommentMarkers` picks each marker's
spot.

## Changes

| Layer | File | Change |
|---|---|---|
| Core Api | `IOpenSystem` | `ThreadsOn(ThreadViewRef)` read; `NotesChanged` event |
| Core Api | `ThreadViewRef` [NEW] | The world, or a scope (`PlanItemRef`) |
| Core Planning/Feedback | `ThreadsOnView` [NEW] | Picks the view's threads from the resolved ones |
| Desktop ViewModels | `MapLevelViewModel` | Re-reads threads on `NotesChanged` and after each reload; `CommentMarkers` |
| Desktop ViewModels | `CommentMarkers` [NEW] | Matches targets to drawn items; one marker per thread group, counted per item |

## Trade-offs

- ✅ A note from the other app updates the markers without reloading the map.
- ✅ One shape for the world, System, component, code and flow levels.
- ⚠️ The level matches refs to boxes; that logic is screen logic (what's drawn), kept in one class.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    +ThreadsOn(view) IReadOnlyList~ThreadDto~
    +NotesChanged event
  }
  class ThreadsOnView {
    +For(view, resolved) IReadOnlyList
  }
  class MapLevelViewModel {
    +Markers
  }
  class CommentMarkers {
    +Place(threads, drawnBoxes, drawnLines)
  }
  IOpenSystem <.. MapLevelViewModel
  MapLevelViewModel --> CommentMarkers
```

## Flow: the agent replies while the desktop shows a level

```mermaid
flowchart LR
  subgraph Core
    A[watcher: plan file touched] --> B[PlanNotes rereads threads]
    B -. NotesChanged .-> C
  end
  subgraph Desktop
    C[MapLevelViewModel] --> D[IOpenSystem.ThreadsOn]
    D --> E[CommentMarkers.Place]
    E --> F[MapCanvas draws markers]
  end
```
