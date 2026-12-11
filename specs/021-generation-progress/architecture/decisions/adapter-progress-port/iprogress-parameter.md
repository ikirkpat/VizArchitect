# D1 option A: `IProgress<CodeReadProgress>` passed into `Read`

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `GenerationStage.cs` | [NEW] enum of the five stages |
| CodePort | `ICodeAdapter.cs` | [CHANGED] `Read(string projectFilePath, IProgress<CodeReadProgress> progress)` |
| CodePort | `CodeReadProgress.cs` | [NEW] record `(Stage, MemberName?, MemberNumber, MemberTotal)`, with `StageStarted(...)` and `MemberReached(...)` factories |
| CodePort.Net | `CSharpCodeAdapter.cs` | [CHANGED] reports LoadingProject before `loader.Load` |
| CodePort.Net | `ProjectReader.cs` | [CHANGED] passes `progress` to each stage |
| CodePort.Net | `SymbolReader`, `CallFinder`, `InheritanceFinder`, `FlowReader` | [CHANGED] report their start with a member total, then each member |
| CodePort.Net | `ReadProgress.cs` | [NEW] internal helper: counts a stage's members up front, makes `Type.Member` names |
| Core | `GenerationRun.cs` | [CHANGED] passes an `IProgress<CodeReadProgress>` that adds the build unit and run counts |
| Core tests | `FakeCodeAdapter.cs` | [CHANGED] can report scripted progress |

## Trade-offs

- ✅ Standard .NET type; no new interface.
- ✅ Easy to fake: a list-backed `IProgress<T>` collects reports in tests.
- ⚠️ `Progress<T>` (the built-in class) posts to a captured thread. Core must pass its own
  synchronous implementation so reports stay in order.

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter {
    <<interface>>
    Read(path, IProgress~CodeReadProgress~) [CHANGED]
  }
  class CodeReadProgress {
    <<record>> [NEW]
    Stage
    MemberName?
    MemberNumber
    MemberTotal
  }
  class GenerationStage {
    <<enum>> [NEW]
  }
  class CSharpCodeAdapter [CHANGED]
  class ReadProgress [NEW]
  ICodeAdapter <|.. CSharpCodeAdapter
  CSharpCodeAdapter --> ReadProgress
  ReadProgress --> CodeReadProgress
  CodeReadProgress --> GenerationStage
```

## Flow

```mermaid
flowchart LR
  subgraph Core
    Run[GenerationRun]
  end
  subgraph Adapter[CodePort.Net]
    A[CSharpCodeAdapter.Read] --> L[report LoadingProject] --> R[ProjectReader]
    R --> S[each stage: report start + total, then each member]
  end
  Run -- "Read(path, progress)" --> A
  S -- "progress.Report(...)" --> Run
```
