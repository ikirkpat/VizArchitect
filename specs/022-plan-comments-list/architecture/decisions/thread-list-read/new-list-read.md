# Option: New list read

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | [NEW] `IReadOnlyList<ListedThreadDto> ThreadList()`; empty with no plan open; safe from any thread. |
| Core.Api | `ListedThreadDto.cs` | [NEW] `ListedThreadDto(ThreadDto Thread, IReadOnlyList<NamedTargetDto> Targets, string? InsideName, ThreadViewRef ShowsIn)` |
| Core.Api | `NamedTargetDto.cs` | [NEW] `NamedTargetDto(NoteTargetRef Target, string Name, string? ToName)`; `ToName` set for a line. |
| Core | `Planning/Feedback/ThreadShownPlace.cs` | [NEW] the view a thread shows in: first found target's parent, a line's ends' nearest shared parent, a step's member, the inside scope, or the world. |
| Core | `ApiAdapters/OpenSystemApi.cs` | [CHANGED] `ThreadList()`: resolved threads → names (`PlanItemNames`) + `ThreadShownPlace`. |
| Core | `ApiAdapters/ThreadMapper.cs` | [CHANGED] maps named targets and `ShowsIn`. |
| Desktop | see main artifacts | reads `ThreadList()` |

## API contract change

No endpoints. Core.Api adds one read: `ThreadList() → ListedThreadDto[]`.

## Trade-offs

- ✅ The map's per-level reads and the command-line app don't change and don't pay for naming.
- ✅ One clear read for one screen; easy to fake in desktop tests.
- ⚠️ One more method on an already large `IOpenSystem`.
- ⚠️ Two reads hand back thread data in slightly different shapes.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    +ThreadList() ListedThreadDto[]  [NEW]
    +Threads(filter)
    +ThreadsOn(view)
  }
  class ListedThreadDto { [NEW] Thread; Targets; InsideName; ShowsIn }
  class NamedTargetDto { [NEW] Target; Name; ToName }
  class ThreadShownPlace { [NEW] For(thread, system) }
  IOpenSystem ..> ListedThreadDto
  ListedThreadDto --> NamedTargetDto
  ListedThreadDto --> ThreadDto
  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi ..> ThreadShownPlace
  OpenSystemApi ..> PlanItemNames
```

## Flow

```mermaid
flowchart LR
  subgraph VM[View models]
    L[PlanCommentsViewModel.Reload]
  end
  subgraph API[Core.Api]
    T[IOpenSystem.ThreadList]
  end
  subgraph Core
    R[ReadSnapshot.ResolvedThreads] --> N[PlanItemNames] --> S[ThreadShownPlace]
  end
  L -->|RunAside| T --> R
  S -->|ListedThreadDto list| L
```
