# D3: What do the app's tests use in place of Core?

## Decision (2026-11-25)

**Behaving in-memory fakes.** `FakeSystemSessions` and `FakeOpenSystem` in the app's unit test project keep a `SystemDto`, apply edits without Core's rules, raise `Changed`, record calls, and can be told to fail the next call.

## What this decision is solving

The app's tests must go only through Core.Api too, with fakes of the Api's interfaces in the app's
unit test project, reused by the headless UI tests (request, OQ6). Today they run the real Core with
Core's in-memory store and settings fakes, and two UI tests save and open real files in a temporary
folder. Many tests rely on Core's real behavior: a refused ID shows its reason, an added component's
box appears, a rename keeps its box's spot.

| Current state | Where |
|---|---|
| App unit tests build `SystemSessions` with Core's `FakeSystemFolderStore` / `FakeCodeLocationSettings` | `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs` (`NewOpenSystem`) |
| They apply Core change classes to set up state | `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs` |
| UI tests save and open real folders, using Core's `TempFolder` | `tests/Apps/VizArchitect.App.Desktop.UiTests/SaveTests.cs:22`, `OpenTests.cs:24` |
| App test projects reference `VizArchitect.Core`, `VizArchitect.Core.Tests`, `VizArchitect.Core.IntegrationTests` | `tests/Apps/*/*.csproj` |

## What's fixed

- Fakes of `ISystemSessions` and `IOpenSystem` (D1) live in
  `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/`, next to `ScriptedDialogService`.
- App test projects stop referencing Core and Core's test projects; they reference the app,
  Core.Api and Domain.Common.
- Core's rules, saving and loading stay tested where they are (Core unit and integration tests).
- No mocking library: the repo uses hand-written fakes (unit test suite docs).

## The question

> "Do the Api fakes behave like a simple in-memory system, or only record calls and hand back what
> the test set up?"

## Why it matters

The unit test suite docs prefer real implementations, then fakes, then stubs, and the TDD skill says
a command's outcome is what it sends to its port. The headless UI test docs want one main-path test
per user action that shows what the map does. The fake's shape decides how much of each test's setup
changes and whether UI tests still see boxes appear after an action.

## Options

| Option | File | Summary |
|---|---|---|
| Behaving in-memory fakes | [behaving-fakes.md](behaving-fakes.md) | `FakeOpenSystem` keeps a `SystemDto`, applies each edit without Core's rules (add, edit, remove, re-ID), raises `Changed` with the `IdChange`, records every call, and can be told to throw a `DomainRuleException` with a message on the next call. `FakeSystemSessions` hands out fake open systems and queued folder checks or open failures. |
| Recording fakes | [recording-fakes.md](recording-fakes.md) | Fakes only record calls and return what the test queued; a test that needs the screen to change sets `Current` and raises `Changed` itself. |

## Recommendation

**Behaving in-memory fakes.** Most existing tests keep their shape ("do the action, see the box"),
UI tests still exercise a full action, and rule failures are scripted where a test is about them.
Recording fakes would be the better choice if the fake's simple editing ever started to drift from
Core's real behavior and hide bugs.
