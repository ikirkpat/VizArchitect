## Decision (2026-12-01)

**Launcher interface** ([launcher-interface.md](launcher-interface.md)).

# D3: Where in the desktop app does "open this file in the editor" live?

**What this decision is solving**

The desktop must start the picked editor at a file and line, or the computer's default app at the
file. That's an operating-system side effect, so view models must reach it through an interface
they can fake in tests.

| Today | Where |
|---|---|
| Everything outside the view models that needs a window goes through `IDialogService` | `src/Apps/VizArchitect.App.Desktop/Dialogs/IDialogService.cs:7` |
| "View models don't use Avalonia types. Anything that needs a real window goes behind `IDialogService`" | desktop `conventions.md`, Thematic Rules |
| "Files are grouped by technical kind, not by feature" | desktop `conventions.md`, Thematic Rules |

**Fixed either way:** opening the editor is the desktop app's job, not Core's. The known editors
and their start commands are a desktop class (`KnownCodeEditors`); starting uses .NET's `Process`
(the default app through the shell), not Avalonia; view models are tested with a fake.

**The question**

> "Should opening the editor be a new launcher interface in its own folder, or a new method on IDialogService?"

**Why it matters**

The desktop conventions call `IDialogService` "one interface for every separate window". Starting
another program isn't one of our windows, but a new folder adds a new kind to the app's layer list.

**Options**

| Option | File | Summary |
|---|---|---|
| Launcher interface | [launcher-interface.md](launcher-interface.md) | `Launching/ICodeEditorLauncher` + `ProcessCodeEditorLauncher`, built in `App.CreateMainWindow`. |
| Dialog service method | [dialog-service-method.md](dialog-service-method.md) | `IDialogService.OpenInEditor(...)`, implemented in `AvaloniaDialogService`. |

**Recommendation**

Launcher interface. It keeps `IDialogService` about our own windows, and the launcher is a small
piece tested on its own. Use the dialog service method only if you'd rather not add a folder for
one interface.
