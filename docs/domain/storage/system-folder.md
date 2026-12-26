# System Folder

A system folder is the folder of files that holds one system: its details, its actual state, and
the plans saved in its plans folder. It holds the system's code artifacts (what's read from its
code, and its package groups) only when the system is set to This system's files. It points to where the system's code lives but doesn't contain the code. The app makes
it at the system's first **File → Save**, in a place the user picks, and the user comes back to the
system later by opening its system file from the File menu. Sharing the folder is how people give
someone the system: the team shares it however it likes, for example by committing it to the
repository, and VizArchitect just opens it. Both the desktop app and the command-line app work on
it, and can do so at the same time.

**Rules:**
- A system folder holds exactly one system, and each system has its own folder.
- The folder can go anywhere on the user's machine, including inside the repository, as long as
  it's empty or doesn't exist yet when the system is first saved. A folder that already holds files
  or a system is refused, and the user is told why.
- The folder comes into being at the system's first save. If the user backs out of picking a
  folder, nothing is saved and the work stays in the app as unsaved work.
- A folder is recognized as a system folder by its system file: exactly one `.vas` file, named
  after the system's ID. A folder with none, or with more than one, can't be opened as a system.
- Nothing specific to one machine is saved in the folder, so it works on any team member's machine.
  A code location is only kept in it as a path relative to the folder. The one exception is the
  lock file the apps use to take turns editing (the [Edit Lock](edit-lock.md)): it's ignored when
  checking a folder is empty, and should be kept out of version control.
- In the desktop app, work reaches the folder only when the user chooses File → Save, and a save
  writes all unsaved work at once. In the command-line app, each change reaches the folder as soon
  as the command runs. Either way, a save that fails leaves the folder as it was and says why.
- One app at a time holds the system's edit lock, and only that app can change the system. The
  desktop app holds it from its first unsaved change until it saves or discards. The command-line
  app holds it for a session an agent starts and ends, or, outside a session, while one change
  command runs. A session lapses after 10 minutes with no command.
- While another app holds the lock, the command-line app refuses changes at once, naming which app
  holds it and since when, and the desktop app is read-only, with a banner saying the same. The
  desktop can take over an agent's session, after asking; the command-line app can't take the lock
  from the desktop.
- When the folder changes and the desktop has no unsaved work, the desktop reloads the system,
  keeping the user's place.
- In the command-line app, a system can be created straight into a folder that's empty or doesn't
  exist yet.
- System folders never refer to each other.
- Plans can be kept outside the folder, in plan files anywhere a planner saves them. Sharing the
  folder shares only the plans in its plans folder. The list of recent plans is kept on each
  machine, never in the folder.
- Opening the system file doesn't read the code, so it stays fast. The app never reopens the last
  system on its own; it starts with no system open.
- When a system is set to This machine only, the folder holds none of its code artifacts: no build
  unit's generated contents, method flows, external packages, package groups, or the time the
  system's code was last read.
- A system's code artifacts folder on a machine is never recorded in the folder.
- Its files should be readable by people, except the files the product writes from reading code
  (each build unit's code, each member's method flow, each external package), when they're kept in
  the folder, which are minified
  so they stay small enough to share.
- Each member's method flow is kept in a file of its own, so no one file grows with the size of a
  build unit's code.
- Merge conflicts in a shared folder are the team's to resolve; VizArchitect doesn't handle them.

**Watch out:** the system folder is not the folder with the code. The code is wherever the
system's Code Location points; the system folder may sit inside it, but only points to it.

**In code:**

- **Domain** — no class of its own: the open system knows its folder's path (`OpenSystem.FolderPath`,
  `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`), which is empty until the first save.
  `SystemSessions` (`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`) checks a folder can
  hold a new system and opens one by its system file.
- **Data** — `ISystemFolderStore` (`src/Core/VizArchitect.Core/Storage/ISystemFolderStore.cs`),
  kept as JSON by `JsonSystemFolderStore`
  (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`): the system file, `<system-id>.vas`, at the root
  (`SystemFileDocument`), one `components/<id>.json` per component (`ComponentFileDocument`), and,
  per generated build unit, `code/<component-id>.<build-unit-id>.json` and a
  `flows/<component-id>.<build-unit-id>/` folder of one file per member's method flow
  (`FlowFileDocument`, named by `FlowFileNames`, `src/Core/VizArchitect.Core/Storage/FlowFileNames.cs`).
  `FolderCheck` (`src/Core/VizArchitect.Core/Storage/FolderCheck.cs`) says whether a folder can be
  used and why not, `SafeFileWriter` (`src/Core/VizArchitect.Core/Storage/SafeFileWriter.cs`)
  makes sure a failed save never leaves a file half written, and `SystemFolderException`
  (`src/Core/VizArchitect.Core/Storage/SystemFolderException.cs`) reports a folder that can't be
  read.
- **UI** — picked with "Choose an empty folder for the system" at a first save, and reopened by
  picking its system file with "Open a system or plan file" from File → Open… (`AvaloniaDialogService`,
  `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`, with wording in
  `DialogText`, `src/Apps/VizArchitect.App.Desktop/Views/DialogText.cs`).

**Related:**

- **holds one** [System File](system-file.md) — named after the system's ID
- **holds one** [System](../map/system.md) — its details, in the system file
- **holds one** [Actual State](../map/actual-state.md) — all but its code artifacts when the system
  is set to This machine only
- **holds the choice of** [Code Artifacts Storage](code-artifacts-storage.md)
- **holds many** [External System](../map/external-system.md) — one `external-systems/<id>.json`
  file each
- **holds one** [Edit Lock](edit-lock.md) — which app may change the system right now
- **holds many** [Plan File](plan-file.md) — the plans saved in its plans folder
- **points to** [Code Location](code-location.md) — where the code lives; a shared code location is kept in the
  folder as a path relative to it
- **holds many** [Region](../map/region.md) — with the nodes placed in them and their connections

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 032](../../../specs/032-machine-only-generated-code/request.md), [Request 001](../../../specs/001-initialize-system-components/request.md),
[Request 013](../../../specs/013-system-file-extension/request.md),
[Request 017](../../../specs/017-plans-outside-system-folder/request.md),
[Request 020](../../../specs/020-split-method-flow-files/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`,
`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`,
`src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`,
`src/Apps/VizArchitect.App.Desktop/Views/DialogText.cs`
