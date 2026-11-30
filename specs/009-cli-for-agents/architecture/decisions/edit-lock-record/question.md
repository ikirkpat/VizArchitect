# D7: What does the edit lock file hold, and how is a stale one spotted?

## Decision (2026-11-30)

Decided: Heartbeat ([heartbeat.md](heartbeat.md)).

## What this decision is solving

The edit lock (request breakdown 5) lives in `.vizarchitect.lock` in the system folder (D3). It must
say which app holds it and since when (OQ15), let an agent's session lapse after 10 minutes with no
command (OQ17), let the desktop take over a session (OQ17), and never stay stuck when its holder
dies, such as a desktop that crashed with unsaved work.

| Today | Where |
|---|---|
| No lock exists; any app may write | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:234` (`Save`) |
| The desktop drops an open system by replacing it, with no close step | `src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs:359` |
| Discarding unsaved work is just leaving the system | `src/Apps/VizArchitect.App.Desktop/ViewModels/UnsavedWorkGuard.cs:41` |
| Files the module owns are written through `SafeFileWriter` | `docs/architecture/modules/VizArchitect.Core.md` ("Every file write goes through SafeFileWriter") |

## Fixed whatever is picked

- The file is JSON: `holder` (`desktop`, `cli-session`, `cli-command`), `holderId` (one per open
  desktop system, session or command), `machine`, `since`, `lastActivity`.
- Taking the lock creates the file with "create only if missing", so two apps can't both take it.
  Letting go deletes it, only if the `holderId` is still the taker's.
- A session's lock is stale 10 minutes after its `lastActivity`; each command in the session
  refreshes it. Taking over (desktop only, sessions only) deletes a session's file.
- Core owns all of it, behind a port (`IEditLockStore`), as the module doc asks for anything
  touching disk.

## The question

> "How does an app tell that a desktop's or a single command's lock was left behind by an app that
> died?"

## Why it matters

A stuck lock makes the system read-only everywhere with no way out but deleting a file by hand.
Sessions already expire by time (OQ17); the open question is the holders that live inside one
running process.

## Options

| Option | File | Summary |
|---|---|---|
| Heartbeat | [heartbeat.md](heartbeat.md) | The desktop rewrites `lastActivity` every 30 seconds while it holds the lock; any lock is stale once `lastActivity` is older than its limit (2 minutes for the desktop or a command, 10 for a session) |
| Open file handle | [open-handle.md](open-handle.md) | A desktop or command keeps the lock file open while it holds the lock; it's stale when nobody has it open. Sessions use their 10-minute limit |

## Recommendation

**Heartbeat.** One rule for every holder (a time since `lastActivity`), the same on every OS and
on network folders, and easy to test with a fake clock. The cost is one small write every 30
seconds while the desktop has unsaved work. The open handle is better if those writes matter
(for example, a folder that syncs to the cloud on every change).
