# Option B: Async reads in the Api

## Changes

| Layer | File | Change |
|---|---|---|
| Core Api | `IOpenSystem.cs` [CHANGED] | `Task<CodeMapDto> CodeMapFor(request)` and `Task<LinkTargetsDto> LinkTargetsFor(source, point)`. |
| Core | `ApiAdapters/ReadSnapshot.cs` [NEW], `OpenSystemApi.cs` [CHANGED] | As in option A, and Core runs the work with `Task.Run` itself. |
| Desktop | the four level view models [CHANGED] | `await` the reads. |
| CLI | `Commands/CodeBoxes.cs`, `MapCommands.cs`, `LinkCommands.cs` [CHANGED] | `await` the reads. |
| Fakes and tests | `FakeOpenSystem.cs`, `OpenSystemApiTests.cs`, `OpenSystemApiPlanTests.cs` [CHANGED] | Return and `await` tasks. |

## API contract change

```text
IOpenSystem.CodeMapFor(CodeMapRequest)                 -> Task<CodeMapDto>      [CHANGED: was CodeMapDto]
IOpenSystem.LinkTargetsFor(LinkEndRef, ItemId)         -> Task<LinkTargetsDto>  [CHANGED: was LinkTargetsDto]
```

## Trade-offs

- ✅ The Api says plainly that these reads take a while. No front end can block by mistake.
- ✅ Same thread safety as option A.
- ⚠️ About 35 call sites change, across two apps, the fakes and the tests.
- ⚠️ The CLI gains `await` for no benefit, since it has no screen to keep drawing.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    [CHANGED] CodeMapFor(request) Task~CodeMapDto~
    [CHANGED] LinkTargetsFor(source, point) Task~LinkTargetsDto~
  }
  class OpenSystemApi { -snapshot ReadSnapshot }
  class ReadSnapshot { [NEW] }
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> ReadSnapshot
```

## Flow (start a call)

```mermaid
flowchart LR
  subgraph Desktop
    Click[Click source point] --> Run["MapActivity.Run"] --> Await["await LinkTargetsFor"]
  end
  subgraph Core
    Await --> TR["Task.Run inside Core"] --> Snap[ReadSnapshot] --> Verdicts
  end
  Verdicts --> Fill["Fill Linking on UI thread"]
```
