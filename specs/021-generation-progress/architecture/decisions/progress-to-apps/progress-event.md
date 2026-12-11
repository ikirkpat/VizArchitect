# D2 option B: `GenerationProgressed` event on the open system

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | [CHANGED] `event EventHandler<GenerationProgressDto>? GenerationProgressed` |
| Core.Api | `GenerationProgressDto.cs` | [NEW] record |
| Core | `OpenSystem` / `OpenSystemApi.cs` | [CHANGED] raise the event, posted to the opening thread |
| App.Fakes | `FakeOpenSystem.cs` | [CHANGED] can raise it |
| Desktop | `SystemMapViewModel.cs` | [CHANGED] subscribes on open, unsubscribes on close |
| CLI | `SystemFolderRunner.cs` or `CodeCommands.cs` | [CHANGED] subscribes around the run |

## API contract change

```
event EventHandler<GenerationProgressDto>? GenerationProgressed   [NEW]
GenerationProgressDto(...)                                         [NEW] (same as option A)
```

## Trade-offs

- ✅ Same pattern as `Changed` and `NotesChanged`.
- ✅ Any screen can listen, even one that didn't start the run.
- ⚠️ Subscribe and unsubscribe to manage; easy to leak.
- ⚠️ With no `SynchronizationContext` (the CLI), events are raised on the writing thread, so it
  works, but the rule differs between the apps.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    GenerationProgressed [NEW]
  }
  class SystemMapViewModel [CHANGED]
  class CodeCommands [CHANGED]
  SystemMapViewModel ..> IOpenSystem : subscribes
  CodeCommands ..> IOpenSystem : subscribes
```

## Flow

```mermaid
flowchart LR
  App[App subscribes, then starts a run] --> Api[OpenSystemApi] --> Run[GenerationRun]
  Run -- "raise GenerationProgressed (posted)" --> App
```
