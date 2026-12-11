# D1 option B: our own listener port

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `GenerationStage.cs` | [NEW] enum of the five stages |
| CodePort | `ICodeAdapter.cs` | [CHANGED] `Read(string projectFilePath, ICodeReadListener listener)` |
| CodePort | `ICodeReadListener.cs` | [NEW] `StageStarted(GenerationStage stage, int memberTotal)`, `MemberReached(string name, int number)` |
| CodePort.Net | same files as option A | [CHANGED] call the listener instead of `Report` |
| Core | `GenerationRun.cs` | [CHANGED] passes a listener that adds the build unit and run counts |
| Core tests | `FakeCodeAdapter.cs`, `RecordingReadListener.cs` | [CHANGED]/[NEW] |

## Trade-offs

- ✅ Two named methods read clearly; no "member is null on a stage start" rule.
- ✅ Room to add other events later.
- ⚠️ A new interface every adapter and test fake must implement.
- ⚠️ Reinvents what `IProgress<T>` already gives (Code Style: DRY).

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter {
    <<interface>>
    Read(path, ICodeReadListener) [CHANGED]
  }
  class ICodeReadListener {
    <<interface>> [NEW]
    StageStarted(stage, memberTotal)
    MemberReached(name, number)
  }
  class CSharpCodeAdapter [CHANGED]
  ICodeAdapter <|.. CSharpCodeAdapter
  CSharpCodeAdapter --> ICodeReadListener
```

## Flow

```mermaid
flowchart LR
  subgraph Core
    Run[GenerationRun listener]
  end
  subgraph Adapter[CodePort.Net]
    A[CSharpCodeAdapter.Read] --> S[stages]
  end
  Run -- "Read(path, listener)" --> A
  S -- "StageStarted / MemberReached" --> Run
```
