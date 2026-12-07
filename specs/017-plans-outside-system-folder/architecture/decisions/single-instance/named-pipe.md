# D3 option A: Named pipe

## Changes

| Layer | File | Change |
|---|---|---|
| Launching | `Launching/IRunningApp.cs` [NEW] | `Task<bool> HandOver(string filePath)`; `void Listen()`; `event FileHandedOver(string)` |
| Launching | `Launching/PipeRunningApp.cs` [NEW] | Pipe name `VizArchitect-<user>`. `HandOver` connects with a 1 s timeout and sends one line; the listener replies "ok" and raises the event on the UI thread |
| Startup | `Program.cs` [CHANGED] | With a `.vap` argument, try `HandOver` first; exit if it was taken |
| Startup | `App.axaml.cs` [CHANGED] | Start `Listen()`; pass `IRunningApp` to the view model |
| View models | `MainWindowViewModel.cs` [CHANGED] | On `FileHandedOver`: `ConfirmLeave`/`ConfirmSwitchPlan`, then open the plan file (system open: against it; none: ask which system) |
| Tests | `Fakes/ScriptedRunningApp.cs` [NEW] | Raises `FileHandedOver` on demand |

## Trade-offs

- ✅ The usual pattern. The launch knows right away whether the file was taken.
- ✅ Nothing to clean up after a crash: the pipe goes away with the app.
- ⚠️ A new kind of outside resource (a pipe), with a small integration test of its own.

## Class diagram

```mermaid
classDiagram
  class IRunningApp { <<interface>> HandOver(path); Listen(); FileHandedOver }
  class PipeRunningApp
  class MainWindowViewModel
  IRunningApp <|.. PipeRunningApp
  MainWindowViewModel ..> IRunningApp : FileHandedOver
```

## Flow

```mermaid
flowchart LR
  Launch[Second launch: Program.Main x.vap] --> HO{HandOver via pipe}
  HO -->|ok| Exit[exit]
  HO -->|no answer| New[start a new app as today]
  HO -. path .-> Listener[PipeRunningApp in running app]
  Listener --> VM[MainWindowViewModel: guard, then open plan file]
```
