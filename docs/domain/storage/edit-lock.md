# Edit Lock

The edit lock says which app may change a system right now. One app at a time holds it, and while
one does, every other app can only read the system. The desktop app holds it from its first
unsaved change until the user saves or discards; the command-line app holds it for a session an
agent starts and ends, or, outside a session, while one change command runs. It's kept with the
system in its system folder, naming the app holding it and since when.

**Also known as:** "session" for the command-line app's hold on it (`lock` starts one, `unlock`
ends it); `EditLock`, `EditLockRecord` and `.vizarchitect.lock` in the code.

**Rules:**
- At most one app holds a system's edit lock, and only that app can change the system. Notes on a
  plan are the exception: either app can add, edit or delete them while another app holds the
  lock.
- While another app holds it, the command-line app refuses changes at once with a "locked" error
  naming which app holds it and since when (its `comment` commands, which only write notes, aren't
  refused), and the desktop app is read only, with a banner saying the same.
- The command-line app can't take the lock from the desktop: the desktop user must save or
  discard first. The desktop can take over an agent's session, after asking; the agent's next
  command in that session is refused.
- A holder that shows no sign of working for longer than its limit has a stale lock, which the
  next app to take the lock replaces: 2 minutes for the desktop or one change command, 10 minutes
  (with no command) for a session. The desktop keeps its lock fresh every 30 seconds while it has
  unsaved work.
- Reading never needs the lock.
- The lock is kept in the system folder as one file, the one machine-specific thing the folder may
  hold. It's ignored when checking that a folder is empty, and should be kept out of version
  control.

**Watch out:** the edit lock isn't permission: it doesn't say *who* may change a system, only
*which app*, and anyone running either app can take a free lock.

**In code:**

- **Domain** — `EditLock` (`src/Core/VizArchitect.Core/Editing/EditLock.cs`) takes, refreshes,
  lets go of and takes over the lock for one `Editor` (`src/Core/VizArchitect.Core/Editing/Editor.cs`);
  `OpenSystem` (`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`) takes it before every change
  and lets go on save or close; `SystemSessions`
  (`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`) starts and ends sessions.
  A refused change throws `EditLockedException`
  (`src/Core/VizArchitect.Domain.Common/EditLockedException.cs`).
- **Data** — `.vizarchitect.lock` in the system folder: `EditLockRecord`
  (`src/Core/VizArchitect.Core/Storage/EditLockRecord.cs`), read and written by
  `JsonEditLockStore` (`src/Core/VizArchitect.Core/Storage/JsonEditLockStore.cs`) behind
  `IEditLockStore`.
- **UI** — the desktop's read-only banner, "Read only: the command-line app is editing this system
  (since 10:42).", with its Take Over button (`src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml`,
  wording in `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`).
- **API** — `IOpenSystem.EditLock`, `CanEdit` and `TakeOverEditLock`, and
  `ISystemSessions.StartEditSession` / `EndEditSession` (`src/Core/VizArchitect.Core.Api/`); on
  the command line, `lock`, `unlock`, `--session` and the `locked` error kind
  (`src/Apps/VizArchitect.App.Cli/Commands/LockCommands.cs`).

**Related:**

- **belongs to** [System Folder](system-folder.md) — kept in it as one file
- **controls who may change** [System](../map/system.md)
- **controls who may change** [Plan](../planning/plan.md) — starting, editing, reverting and
  deleting one; copying a plan doesn't need it

**Sources:** [Request 009](../../../specs/009-cli-for-agents/request.md),
[Request 009 design](../../../specs/009-cli-for-agents/architecture/system-architecture.md),
`src/Core/VizArchitect.Core/Editing/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`,
`src/Apps/VizArchitect.App.Cli/Commands/LockCommands.cs`
