# D3 option A: the rate limit lives in Core

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Generating/GenerationProgressGate.cs` | [NEW] wraps the app's `IProgress<GenerationProgressDto>`; passes stage starts, passes a member only 1 s after the last member passed (clock from `CodeGeneration`) |
| Core | `GenerationRun.cs` | [CHANGED] reports through the gate |
| Core tests | `GenerationProgressGateTests.cs` | [NEW] with a fake clock |

## Trade-offs

- ✅ One rule, one place, one set of tests.
- ✅ The desktop's UI thread gets a few hundred posts, not tens of thousands.
- ⚠️ An app that later wants every member would need the rate passed in.

## Class diagram

```mermaid
classDiagram
  class GenerationRun [CHANGED]
  class GenerationProgressGate {
    [NEW]
    Report(dto)
  }
  GenerationRun --> GenerationProgressGate
  GenerationProgressGate --> IProgress~GenerationProgressDto~ : app's
```

## Flow

```mermaid
flowchart LR
  Ad[Adapter reports] --> Run[GenerationRun adds counts] --> G{Gate: stage start, or 1 s since last member?}
  G -- yes --> App[App's IProgress]
  G -- no --> Drop[dropped]
```
