# D3: How does a second launch hand a plan file to the desktop app that's already running?

## Decision (2026-12-07)

Decided: A. Named pipe.

## What this decision is solving

Double-clicking a plan file while the desktop app runs should open it in the running app, after
asking to save unsaved work (request OQ23). Today each launch starts a new, separate app.

| Today | Where |
|---|---|
| `Main` starts Avalonia straight away with the launch's arguments | `src/Apps/VizArchitect.App.Desktop/Program.cs:14` |
| The first argument becomes the startup file, opened when the window shows | `src/Apps/VizArchitect.App.Desktop/App.axaml.cs:69`, `Views/MainWindow.axaml.cs:183`, `ViewModels/MainWindowViewModel.cs:293-343` |
| Nothing exists for one-app-only or for apps talking to each other | (searched `src`) |
| Outside programs are reached behind small interfaces in `Launching/` so view models can be tested with a fake | `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, Layers 6 |

## Fixed whatever is picked

- It's desktop only. Core and the command-line app don't change.
- A new interface in `Launching/`, `IRunningApp`. Launch code asks it to hand over a file. The
  running app gets `FileHandedOver(path)`, raised on the UI thread. The main window view model
  opens the file the way a startup file opens, after the unsaved-work guard.
- It's per user. A launch with no file, or a `.vas` file, still starts a new app, as today.
  Only `.vap` files are handed over.
- If handing over fails (no app is running, or it doesn't answer quickly), the launch starts a
  new app, as today.

## The question

> "Does a new launch reach the running app through a named pipe, or by dropping a note in a
> folder that the running app watches?"

## Why it matters

The desktop conventions keep outside mechanisms behind interfaces, with failures turned into
errors the user can act on (Launching). Both options fit that. They differ in how fast the
handover is, how reliable it is, and how much new code it needs.

## Options

| Option | File | Summary |
|---|---|---|
| A. Named pipe | [named-pipe.md](named-pipe.md) | The first app listens on a per-user named pipe (`System.IO.Pipes`, a Unix socket on Linux and macOS). A new launch connects, sends the path, waits for an "ok", and exits. |
| B. Drop folder | [drop-folder.md](drop-folder.md) | The first app holds a lock file and watches `<AppData>/VizArchitect/handover/`. A new launch writes the path into a file there and exits. |

## Recommendation

**A.** It's the usual way to make an app run only once. The new launch knows straight away
whether the running app took the file, and it needs no cleanup of stale lock or note files after
a crash. B reuses the folder watcher, but it has to guess whether a running app is still alive.
B would be better only if pipes were blocked on the machines this runs on.
