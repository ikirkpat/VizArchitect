# D1: How is the app-wide state split from each window's own state?

## Decision (2026-12-14)

Decided: A. Shared session, one window kind ([shared-session.md](shared-session.md)).

## What this decision is solving

Today there is one window, and one view model holds everything: the open system, the File and
Edit commands, the View commands, the title and the map. With several windows, some of that is
shared by every window (the open system, saving, plans, the unsaved mark), and some belongs to
one window (View choices, tabs, the map). Secondary windows also need Ctrl+S and the other
File/Edit shortcuts without the menus (request 14).

| Today | Where |
|---|---|
| One view model for the title, File, Edit and View commands and the map | `src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs:15` |
| View commands (Group by Folder, Show External Packages, Find, Layout, Diffs Only…) | `ViewModels/MainWindowViewModel.cs:505-618` |
| Startup builds exactly one window | `App.axaml.cs:39` |
| Dialogs are always owned by the main window | `App.axaml.cs:54`, `Dialogs/AvaloniaDialogService.cs:20` |
| Shortcuts are window key bindings tied to menu items | `Views/MainWindow.axaml.cs:157` |
| Closing the window asks about unsaved work, then closes the system | `Views/MainWindow.axaml.cs:236` |

## What's fixed whatever is picked

- One `IOpenSystem` is shared by every window. Core doesn't change for windows.
- Each window has its own map (`SystemMapViewModel`: View choices, level objects, panels) and
  its own tabs.
- The primary window's close asks about unsaved work and closes every window. A secondary
  window's close (X, Ctrl+Shift+W, last tab) closes only itself and never asks.
- Each window's dialogs are owned by that window.

## The question

> "Should every window be the same kind of window, with the app-wide state moved into a shared
> session object, or should the primary window keep today's view model and own lighter
> secondary windows?"

## Why it matters

The desktop conventions say one screen gets one view and one view model, view models never touch
windows, and app objects are built by hand in startup
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, "Organization" and
"Startup"). Both options follow that. Option A changes the most at the start, but every window
then has the same View menu, tab bar and shortcuts from one XAML file. Option B touches less
today, but it has two windows to keep in step and copies the View menu (DRY,
`docs/conventions/code-style.md`).

## Options

| Option | File | Summary |
|---|---|---|
| A. Shared session, one window kind | [shared-session.md](shared-session.md) | new `AppSessionViewModel` holds the open system, File/Edit commands, title and windows; `MainWindowViewModel` becomes one per window, `IsPrimary` hides File/Edit |
| B. Primary owns secondaries | [primary-owns.md](primary-owns.md) | `MainWindowViewModel` stays as is; new `SecondaryWindow` + `SecondaryWindowViewModel` with their own View menu, calling back into the primary |

## Recommendation

**A.** Every window gets the same View menu, tab bar, shortcuts and drag-and-drop from one view,
and "primary" is one flag that hides two menus and changes what closing means. B would be better
if secondary windows were meant to look or behave quite differently. The request says the only
difference is the File and Edit menus.
