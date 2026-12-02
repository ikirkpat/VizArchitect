# System architecture: a `.vas` system file, and open a system by its file

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DOpen[File → Open system: .vas file picker CHANGED]
    DSave[File → Save: folder picker, as today]
    DStart[Started with a .vas file: opens it NEW]
    DOpening["Opening {name}… overlay NEW"]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    COpt[--system file, default: the one .vas in the current folder CHANGED]
    CCreate[system create folder, as today]
    CDocs[docs/cli: --system, folder failure CHANGED]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    ISess[ISystemSessions: Open / StartEditSession / EndEditSession take the file; SystemFileIn, SystemNameIn NEW]
    Fmt[SystemFileFormat.Extension NEW]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Sess[Editing/SystemSessions: file → folder CHANGED]
    Store[Storage/JsonSystemFolderStore: id.vas, FolderOf, SystemFileIn, clears old .vas CHANGED]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Store --> Folder[(System folder: id.vas CHANGED + item files, as today)]
```

No new services, projects or test projects.

**Nuances**

- **The Api speaks files; Core keeps folders (D1).** `ISystemSessions.Open`, `StartEditSession` and
  `EndEditSession` take the system file's path. Core turns it into its folder with
  `ISystemFolderStore.FolderOf`, which checks the extension, that the file is there, and that it's
  the folder's only `.vas` file. From then on everything is keyed by the folder as today: the
  `OpenSystem`, the edit lock, the watcher, stamps and this machine's code location settings.
- **The command-line default is a read in Core (D1).** With no `--system`, the app asks
  `ISystemSessions.SystemFileIn(workingFolder)` for the folder's one `.vas` file. None or several
  throws `SystemFolderException`, reported as `folder`.
- **The store owns the file's name (D2).** `ItemRef.TheSystem` is written as `<system ID>.vas`.
  After writing it, the store deletes every other `.vas` file at the folder's top. So an ID change
  (which already writes the system's file) renames it at the next save, and a hand-named file gets
  the ID's name the next time the system's file is written. New file first, old one second: a save
  that stops part-way leaves two files, which open refuses with a clear message, never none.
- **What the file holds is unchanged.** Same `SystemFileDocument`, same format version (5). No
  migration: a folder with only `system.json` is "no `.vas` file" (OQ1).
- **Every failure is a `SystemFolderException`** with a message naming what's wrong, so the
  desktop's error box and the command-line app's `folder` failure need no new kinds.
- **Noticing other apps' saves needs no change.** The watcher and `StampOf` already cover every
  file in the folder, so a rename shows as a changed stamp (request 8).
- **Request 012 (plans).** Plans' files keep their names (request 4). The two requests touch
  different members of `SystemSessions` and the store, so either can be built first.

**Which flow covers which action**

| Action | Flows |
|---|---|
| 1.1 Name a new system's file (desktop) | [desktop/flows/first-save](desktop/flows/first-save.md) → [core/flows/save-system-file](core/flows/save-system-file.md) |
| 1.2 Name a new system's file (CLI) | [cli/flows/system-create](cli/flows/system-create.md) → [core/flows/save-system-file](core/flows/save-system-file.md) |
| 2 What the file holds | [core/flows/save-system-file](core/flows/save-system-file.md) |
| 3 Rename when the ID changes | [core/flows/save-system-file](core/flows/save-system-file.md), [cli/flows/system-edit-id](cli/flows/system-edit-id.md), [desktop/flows/first-save](desktop/flows/first-save.md) (any later save) |
| 4 Other files keep their names | [core/flows/save-system-file](core/flows/save-system-file.md) |
| 5.1 Open (desktop) | [desktop/flows/open-system-file](desktop/flows/open-system-file.md) → [core/flows/open-by-system-file](core/flows/open-by-system-file.md) |
| 5.2 Open (CLI) | [cli/flows/run-against-system-file](cli/flows/run-against-system-file.md) → [core/flows/open-by-system-file](core/flows/open-by-system-file.md) |
| 5.3 What makes a system folder | [core/flows/open-by-system-file](core/flows/open-by-system-file.md) |
| 5.5 Open the file the desktop is started with | [desktop/flows/open-at-start](desktop/flows/open-at-start.md) → [core/flows/open-by-system-file](core/flows/open-by-system-file.md) |
| 5.6 "Opening {name}…" while a system opens | [desktop/flows/opening-state](desktop/flows/opening-state.md) → [core/flows/open-by-system-file](core/flows/open-by-system-file.md) |
| 5.4 Folders with `system.json` | [core/flows/open-by-system-file](core/flows/open-by-system-file.md) (the "no `.vas` file" path) |
| 6 Telling the user why | [core/flows/open-by-system-file](core/flows/open-by-system-file.md), [desktop/flows/open-system-file](desktop/flows/open-system-file.md), [cli/flows/run-against-system-file](cli/flows/run-against-system-file.md) |
| 7 Checking a folder before a new save | [core/flows/check-folder](core/flows/check-folder.md) |
| 8 Noticing other apps' saves | [core/flows/notice-saves](core/flows/notice-saves.md) |

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How do the apps tell Core which system to open: by its file, or by its folder? | [question](decisions/system-file-in-api/question.md) | Decided: A. The Api takes the file |
| D2 | When the system's ID changes, what renames its file at the next save? | [question](decisions/file-follows-id/question.md) | Decided: A. The store clears the old file |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Added after the first build (request 5.5, OQ7):** the desktop opens the system file given as its
first argument. It's an app-only change (no Core or Api change), with its own flow, class diagram
entries and doc changes; all six checks still pass with it.

**Added after the first build (request 5.6, OQ8):** the desktop shows "Opening {name}…" while a
system opens, with the name read by a new `ISystemSessions.SystemNameIn` (through
`ISystemFolderStore.SystemNameIn`). It has its own flow, contract entry, class diagram entries and
doc changes; all six checks still pass with it.

**Fixed while checking:**

- C1: actions 2, 4 and 8 (already in the product) had no flow; added them to
  `core/flows/save-system-file.md` and a small `core/flows/notice-saves.md`.
- C2: System File had no class; it's now shown as `SystemFileFormat` plus the store members that
  name, find and clear it, and System Folder as the folder those members take.
- C3: `ISystemSessions.CheckFolder` and `CreateNew` appear in flows but aren't changed, so they're
  listed in the Core contract's "unchanged" line; `lock` / `unlock` added to the CLI contract,
  since they now take `--system`.
- C4: the integration test suite docs name `system.json`; added them to the doc changes.
- C5: `LockCommands` read the folder outside `runner.Run`, so a `SystemFileIn` failure would escape
  as a crash, not a `folder` failure; the CLI design moves that read inside `Run`.
