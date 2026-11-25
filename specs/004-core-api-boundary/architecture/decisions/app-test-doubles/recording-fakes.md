# Option: Recording fakes

## Changes

| Layer | Files | Change |
|---|---|---|
| App unit tests | `Fakes/FakeSystemSessions.cs` | [NEW] records calls; returns queued open systems, folder checks and errors |
| App unit tests | `Fakes/FakeOpenSystem.cs` | [NEW] records each call and its arguments; `Current` and `HasUnsavedChanges` are set by the test; `RaiseChanged(idChange)` lets the test fire the event; can throw a queued exception |
| App unit tests | `ViewModels/*Tests.cs` | [CHANGED] assert on recorded calls (the command's outcome); tests of a screen reloading set `Current` and call `RaiseChanged` |
| App UI tests | `*.cs` | [CHANGED] same fakes; after each action the test updates `Current` and raises `Changed` before checking the map |
| App test projects | `*.csproj` | [CHANGED] drop Core and Core test project references |

## API contract change

None.

## Trade-offs

- ✅ The fake has no logic, so it can't drift from Core.
- ✅ View model tests check exactly what was sent across the boundary.
- ⚠️ UI tests no longer run an action end to end: each one hand-feeds the new system state, so a
  test can pass while the screen would never have got that state.
- ⚠️ Many tests change shape, not just setup.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
  }
  class FakeOpenSystem {
    [NEW]
    Current (set by test)
    Calls
    RaiseChanged(idChange)
    ThrowNext(exception)
  }
  IOpenSystem <|.. FakeOpenSystem
```

## Flow: a UI test of adding a component

```mermaid
flowchart TB
  T[Test: right-click, Add component, answer dialog] --> V[SystemLevelViewModel → IOpenSystem.AddComponent]
  V --> F[FakeOpenSystem records the call]
  F --> S[Test: set Current with the component, RaiseChanged]
  S --> M[map reloads, test checks the box]
```
