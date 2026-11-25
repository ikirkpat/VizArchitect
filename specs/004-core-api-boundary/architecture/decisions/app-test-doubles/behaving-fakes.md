# Option: Behaving in-memory fakes

## Changes

| Layer | Files | Change |
|---|---|---|
| App unit tests | `Fakes/FakeSystemSessions.cs` | [NEW] `ISystemSessions`: `CreateNew` returns a `FakeOpenSystem` (ID parsed with `ItemId.Parse`, so a bad ID still throws); `Open` returns a queued `FakeOpenSystem` or throws a queued error; `CheckFolder` returns queued answers (usable by default) |
| App unit tests | `Fakes/FakeOpenSystem.cs` | [NEW] `IOpenSystem`: holds a `SystemDto`; each edit replaces it (no uniqueness rules); marks unsaved; raises `Changed` with the `ItemIdChange`; records calls (`Calls`); `FailNextWith(message)` makes the next edit throw `DomainRuleException`; `Save` records the folder and clears unsaved, or throws a queued `IOException`; code location methods keep simple state |
| App unit tests | `ViewModels/*Tests.cs` | [CHANGED] build `FakeSystemSessions` / `FakeOpenSystem` instead of Core; set up with the fake's edit methods |
| App UI tests | `*.cs` | [CHANGED] same fakes; `SaveTests` / `OpenTests` assert on the fake's recorded save/open instead of real files |
| App test projects | `*.csproj` | [CHANGED] drop Core and Core test project references |

## API contract change

None.

## Trade-offs

- ✅ Most tests keep "act, then see the result" and only change their setup lines.
- ✅ UI tests still run a whole user action end to end through the app.
- ✅ Rule failures are explicit in the tests that are about them.
- ⚠️ The fake has a little editing logic of its own, which must stay simple (no rules) so it can't
  drift into a second Core.
- ⚠️ Tests that relied on a real rule (e.g. a taken ID) now script the failure.

## Class diagram

```mermaid
classDiagram
  class ISystemSessions {
    <<interface>>
  }
  class IOpenSystem {
    <<interface>>
  }
  class FakeSystemSessions {
    [NEW]
    AnswerFolderCheck(dto)
    AnswerOpen(fake or error)
    Created: FakeOpenSystem[]
  }
  class FakeOpenSystem {
    [NEW]
    Current: SystemDto
    Calls: string[]
    FailNextWith(message)
    FailSaveWith(exception)
    SavedTo: string?
  }
  ISystemSessions <|.. FakeSystemSessions
  IOpenSystem <|.. FakeOpenSystem
  FakeSystemSessions --> FakeOpenSystem
```

## Flow: a view model test of a taken ID

```mermaid
flowchart TB
  T[Test: FakeOpenSystem.FailNextWith message] --> D[RenameComponentDialogViewModel.Confirm]
  D --> F[FakeOpenSystem.EditComponent throws DomainRuleException]
  F --> E[dialog keeps ErrorMessage = message]
```
