# Architecture

How a test in the headless UI tests is structured and written, how the tests are named and
organized, and the infrastructure they share.

The suite has no tests yet. The rules below come from the suite's description and the planned
tests in `specs/001-initialize-system-components/tasks.md`. Snippets are illustrative: the
classes they use (`MainWindowViewModel`, `ScriptedDialogService`, `JsonSystemFolderStore`) are
planned but not written yet, so check their real names and constructors before copying.

## Test structure

Every test is split into Given / When / Then, each marked with a `// Given`, `// When`, `// Then`
comment, the same as [Unit Tests](../unit-tests/architecture.md). A test does three things in
order: set up the window and the scripted dialog answers (Setup below), do
one user action through the window (Execution), and check what the window shows (Assertion).

## Framework

xUnit v3 3.2.2 (`xunit.v3`), run through `xunit.runner.visualstudio` 3.1.5 and
`Microsoft.NET.Test.Sdk` 18.12.0, with `Avalonia.Headless.XUnit` 12.2.0 on top. Avalonia itself is
12.2.0. Tests use xUnit's own `Assert`; no assertion or mocking library is added. Versions are set
centrally in `Directory.Packages.props`; the project file is
`tests/Apps/VizArchitect.App.Desktop.UiTests/VizArchitect.App.Desktop.UiTests.csproj`.

`Avalonia.Headless.XUnit` 12.2 is built on xUnit v3 3.2.2, which is why the repo uses `xunit.v3`
rather than the older `xunit` package.

Mark tests with `[AvaloniaFact]` or `[AvaloniaTheory]`, never plain `[Fact]` or `[Theory]`. The
Avalonia attributes run the test on Avalonia's UI thread inside the headless app; a plain xUnit
test has no UI thread, and creating a window from it fails.

## Setup

The headless app is started once for the whole test assembly by `TestAppBuilder.cs`, through the
`[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]` attribute. It configures the real
`App` with `UseHeadless`. Don't start the app in a test.

Each test then builds what it needs itself:

- a `ScriptedDialogService` with the answers the action will need queued up (a folder to save
  to or open, a dialog result, a save/discard/cancel choice);
- a real Core JSON store, pointed at a new temporary folder, when the action saves or opens a
  system;
- the view model, given those services, and the real window built with that view model, then
  shown.

Tests build the view model by hand rather than reusing `App.axaml.cs`, so each test picks its own
store (a fake, or the real JSON store on a temporary folder) and dialog answers. For example
(from `SaveTests`):

```csharp
using TempFolder temp = new TempFolder();
ScriptedDialogService dialogs = new ScriptedDialogService();
dialogs.AnswerFolderToSave(temp.PathOf("shop"));

SystemSessions sessions = new SystemSessions(new JsonSystemFolderStore(), new FakeCodeLocationSettings());
MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs);
MainWindow window = new MainWindow(viewModel);
window.Show();
```

## Execution

A test does the user's action through the window, not by calling the view model directly. Find
the control (a menu item, a button) in the window and trigger it, then let Avalonia finish any
pending UI work before asserting. Illustrative:

```csharp
MenuItem newSystem = window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!;
newSystem.Command!.Execute(null);
Dispatcher.UIThread.RunJobs();
```

When the action reads or writes real files (saving or opening with the real JSON store), its
work finishes off the UI thread, and `RunJobs()` alone can check too early. Await the control's
own command instead, then run the UI jobs (from `OpenTests`):

```csharp
IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
await openSystem.ExecuteAsync(null);
Dispatcher.UIThread.RunJobs();
```

Calling the view model's command directly would skip the very binding the test exists to check.

## Assertion

Assert on what the window shows: the window's `Title`, a menu item's `IsEnabled`, the boxes on
the map, whether the window is still open. Where an action saves, also check the temporary
folder holds the saved system, through Core's real store.

Check what the user would see, not the view model's internal state: the view model's state is
the unit tests' job.

## Naming and organization

Planned in `specs/001-initialize-system-components/tasks.md`:

- Test files sit at the root of `tests/Apps/VizArchitect.App.Desktop.UiTests/`, one per window
  or user-facing feature.
- Test classes are named `<Feature>Tests` (e.g. `MainWindowTests`, `NewSystemTests`,
  `SaveTests`, `OpenTests`, `LeaveTests`).
- Test methods are named `<Action>_<WhatTheUserSees>` (e.g. `Startup_ShowsNoSystemAndAFileMenu`,
  `FileSave_AfterNewSystem_WritesTheFolderClearsTheStarAndGreysOutSave`,
  `ClosingWithUnsavedWork_AsksAndCancelKeepsTheWindowOpen`).

## Test infrastructure

- **`TestAppBuilder.cs`** (`tests/Apps/VizArchitect.App.Desktop.UiTests/TestAppBuilder.cs`) —
  builds the real `App` with `UseHeadless`, and is registered for the whole assembly with
  `AvaloniaTestApplication`.
- **`ScriptedDialogService`** (planned at
  `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedDialogService.cs`) — an
  `IDialogService` fake whose answers the test queues up, and which records every error shown.
  It lives in the unit test project and is shared with this suite through a project reference;
  don't write a second dialog fake here.
- **Core's JSON store** — the real store from `VizArchitect.Core`, used with a temporary folder
  wherever saving or opening is involved.

- **`TempFolder`** — shared from `tests/Core/VizArchitect.Core.IntegrationTests`, which this project
  references. Always put it in a `using`.

Before adding new shared infrastructure, check the unit test project for one that already does
the job.
