# Option: Enrich ThreadDto

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `ThreadDto.cs` | [CHANGED] add `Targets` (`NamedTargetDto[]`), `InsideName`, `ShowsIn`. |
| Core.Api | `NamedTargetDto.cs` | [NEW] as in the other option. |
| Core | `Planning/Feedback/ThreadShownPlace.cs` | [NEW] same rule. |
| Core | `ApiAdapters/ThreadMapper.cs` | [CHANGED] `ThreadOf` names every target and works out `ShowsIn` for every read. |
| Desktop | `PlanCommentsViewModel` | reads `Threads(new ThreadFilter(null, false))`. |
| Desktop / CLI tests | fakes and builders of `ThreadDto` | [CHANGED] new fields everywhere a `ThreadDto` is built. |

## API contract change

No endpoints. `ThreadDto` gains `Targets`, `InsideName`, `ShowsIn`.

## Trade-offs

- ✅ No new `IOpenSystem` method; one thread shape everywhere.
- ✅ Names become available to the open thread and the command-line app for free.
- ⚠️ Every level's `ThreadsOn` read (after every reload) now names targets and works out places it
  doesn't need.
- ⚠️ Touches `ThreadDto` equality and every test that builds one, in both apps.

## Class diagram

```mermaid
classDiagram
  class ThreadDto { Id; Place; Comment; Replies; Targets [NEW]; InsideName [NEW]; ShowsIn [NEW] }
  class NamedTargetDto { [NEW] Target; Name; ToName }
  ThreadDto --> NamedTargetDto
  ThreadMapper ..> ThreadShownPlace
  ThreadMapper ..> PlanItemNames
```

## Flow

```mermaid
flowchart LR
  subgraph VM[View models]
    L[PlanCommentsViewModel.Reload]
  end
  subgraph API[Core.Api]
    T["IOpenSystem.Threads(no filter)"]
  end
  subgraph Core
    R[ResolvedThreads] --> M[ThreadMapper.ThreadOf + names + ShowsIn]
  end
  L -->|RunAside| T --> R
  M --> L
```
