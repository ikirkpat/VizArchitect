# Architecture doc changes

No new services, modules or test suites, so no `/mich-docs-init-*` runs. The domain doc changes
(System File, System Folder, System) are in [request.md](../request.md#domain-changes). The
command-line reference docs (`docs/cli/`) change with the code, per the CLI's conventions; see the
[CLI contract](cli/api-contract.md).

## `docs/architecture/services.md`

**Shared Libraries**, `VizArchitect.Core.Api` row, Purpose:

> The contract front ends use to work with Core: `ISystemSessions`, `IOpenSystem`,
> `IMachineSettings` and their DTOs, and `SystemFileFormat` (the system file's `.vas` extension)

## `docs/architecture/service-level-diagram.md`

**Internal Services & Data Stores**, node `SystemFolder`:

```text
SystemFolder[("System folder\n<system-id>.vas + components/ + build-units/ + code/ + external-packages/ + external-systems/ + .vizarchitect.lock")]
```

**Relationship Reference**, rows:

| From | To | Mechanism | Notes |
|---|---|---|---|
| VizArchitect.App.Desktop | System folder | Local file I/O (JSON) + edit lock file + folder watcher | `JsonSystemFolderStore`, `JsonEditLockStore` and `FileSystemFolderWatcher` in `VizArchitect.Core`; opened by the system file the user picks (its folder is the system folder), watched while open |
| VizArchitect.App.Cli | System folder | Local file I/O (JSON) + edit lock file | `JsonSystemFolderStore` and `JsonEditLockStore` in `VizArchitect.Core`; system file from `--system`, or the one `.vas` file in the current folder |

## `docs/architecture/external-dependencies.md`

**System folder**, first sentence and the format version sentence:

> A folder the user picks, holding one system: one system file at the root, `<system-id>.vas`
> ("VizArchitect System"; any `.vas` name opens, but a folder with none or with more than one isn't
> a system folder; it's renamed to the system's ID whenever it's written), holding the format
> version, ID, name, description, … *(rest of the list unchanged)*

> The system file's format version is 5; folders written as version 1 to 4 still open, with no
> generated code. Folders with only `system.json` (from before the `.vas` file) aren't system
> folders.

## `docs/architecture/modules/VizArchitect.Core.Api.md`

**Project layout**: add `SystemFileFormat` (the system file's extension, `.vas`, a constant the
desktop's file picker filters by) after `EditLockHolder`.

**One method per user action; writes return nothing**: after "the two factories on
`ISystemSessions` (`CreateNew`, `Open`, which takes …)" change to:

> the two factories on `ISystemSessions` (`CreateNew`, and `Open`, which takes the system file's
> path and an optional editor ID: a session's token, or null for the desktop or a one-off command),
> `SystemFileIn`, which gives the one `.vas` file in a folder, and `StartEditSession`, which takes
> the system file's path and returns the session's token.

## `docs/architecture/modules/VizArchitect.Core.md`

**Project layout**, `Editing/`: "`SystemSessions` starts or opens a system and hands back an
`OpenSystem`" becomes:

> `SystemSessions` starts a system, or opens one by its system file (turning it into its folder
> with `ISystemFolderStore.FolderOf`), and hands back an `OpenSystem`, which is keyed by the folder
> from then on; `SystemFileIn` finds a folder's system file.

**Project layout**, `Storage/`: after "`FolderCheck` says whether a folder can take a new system",
add:

> `FolderOf` and `SystemFileIn` find and check the system file (`SystemFileFormat.Extension`, from
> `VizArchitect.Core.Api`).

**Every change goes through `OpenSystem.Apply`**: replace `system.json` with "the system file"
(the link-source sentence and "after a Refresh All it also writes the system file"), and add after
"`EditSystemDetailsChange` with a new ID also rewrites every external system file …":

> The system file's name follows the ID without the change listing anything: the store writes
> `ItemRef.TheSystem` as `<system ID>.vas`, then deletes every other `.vas` file at the folder's
> top, new file first so a failed save never leaves the folder without one
> ([decision D2](../../../specs/013-system-file-extension/architecture/decisions/file-follows-id/question.md)).

**The system folder: one JSON file per item, with its own file shapes**, first sentence and
constants:

> A system folder holds one system file at the root, `<system-id>.vas` (exactly one `.vas` file
> makes a folder a system folder; any `.vas` name opens), one `components/<component-id>.json` …
> *(rest unchanged)*

> `JsonSystemFolderStore` keeps the file names in constants (`SystemFileExtension`, from
> `SystemFileFormat.Extension`, `ComponentsFolderName`, …, `ItemFileExtension`), and its
> user-facing messages about the system file too. `CheckFolder` refuses a folder holding any `.vas`
> file as already holding a system.

In the bullets, `system.json` becomes "the system file" (outgoing links, `FormatVersion`).

**Bad files become `SystemFolderException`**: "a missing `system.json`" becomes:

> a file that isn't a `.vas` file, a system file that isn't there, a folder with no `.vas` file or
> with more than one,

## `docs/architecture/components/vizarchitect-app-desktop/component-diagram.md`

Node `SystemFolder`:

```text
SystemFolder[("System folder\n<system-id>.vas, components/*.json,\nbuild-units/*.json, code/*.json,\nexternal-packages/*.json")]
```

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

**Dialog service**, `IDialogService.cs`: "the three folder pickers" becomes:

> the two folder pickers (where a new system goes, where the code is), the system file picker
> (`PickSystemFileToOpen`, which shows `.vas` files),

**Core** (Inside Core, Editing): "opens one from a folder" becomes "opens one by its system file".

**Data stores**, System folder: `system.json` becomes `<system-id>.vas`, and "in a folder the user
picks" becomes "in a folder the user picks on the first save, and opened again by picking its
`.vas` file".

Also (request 5.5): **`MainWindowViewModel`** row: add "Takes an optional start-up system file
(the first argument the app was started with, from `App.CreateMainWindow`) and opens it with
`OpenStartupSystemFile`, which `MainWindow` calls when it opens; it shares File → Open system's
open and error handling." **`MainWindow`** row: add "calls `OpenStartupSystemFile` on `Opened`."

## `docs/architecture/services.md` (request 5.5)

`VizArchitect.App.Desktop` row, Purpose: after "…reloading what other apps save" add "; opens the
system file it's started with (its first argument), as an "open with" does".

Also (request 5.6): **`MainWindow.axaml(.cs)`** row: add "an opening overlay (`OpeningOverlay`)
over the whole window showing `OpeningText` while `IsOpening`." **`MainWindowViewModel`** row:
add "While a system opens (File → Open system or the start-up file), `IsOpening` is true and
`OpeningText` reads "Opening {system name}…", with the name from `ISystemSessions.SystemNameIn`."

`docs/architecture/modules/VizArchitect.Core.Api.md`, **One method per user action**: add
`SystemNameIn` (the system's name from its system file alone) to the reads that return values.

`docs/architecture/modules/VizArchitect.Core.md`, **Project layout**, `Storage/`: add
"`SystemNameIn` reads only the name from a folder's system file, for a front end to show while
the system opens."

## `docs/architecture/components/vizarchitect-app-cli/conventions.md`

**Interface Design**:

> - **Every command takes `--system` and `--text`.** `--system` names the system file (`.vas`); left
>   out, the command uses the one `.vas` file in the current folder, and fails with `folder` if
>   there's none or several. JSON is the default answer. Every command that changes the system also
>   takes `--session`, defaulting to the `VIZARCHITECT_SESSION` environment variable.

Exceptions: "`system create` takes the new folder as an argument instead of `--folder`" becomes
"`system create` takes the new folder as an argument instead of `--system`, and names the system
file after the system's ID".

## `docs/architecture/components/vizarchitect-app-cli/components.md`

- **`CommandTree`**: "adds the global `--folder` and `--text` options" → "adds the global `--system`
  and `--text` options".
- **Shared options**: "(`--folder`, `--text`, `--session`)" → "(`--system`, `--text`,
  `--session`)".
- **`SystemFolderRunner`**: add "`SystemFilePathOf` gives the command's system file: the one
  `--system` names, or the current folder's one `.vas` file from `ISystemSessions.SystemFileIn`.
  It's called inside `Run`, so a missing or doubled file is a `folder` failure."
- **Core.Api / Core**: "`ISystemSessions` (`Open(folder, editorId)`, `CreateNew`, `CheckFolder`,
  `StartEditSession`, `EndEditSession`)" → "`ISystemSessions` (`Open(systemFile, editorId)`,
  `SystemFileIn`, `CreateNew`, `CheckFolder`, `StartEditSession(systemFile)`,
  `EndEditSession(systemFile, …)`)".

## `docs/architecture/components/vizarchitect-app-cli/authorization.md`

Caller table, Scoped to: "Every system folder named with `--folder` (or the current folder)" →
"Every system folder whose system file is named with `--system` (or the current folder's)".

## `docs/architecture/test-suites/integration-tests/description.md`

Item 2: "A saved system folder has `system.json` at its root" → "A saved system folder has its
system file, `<system-id>.vas`, at its root".

## `docs/architecture/test-suites/integration-tests/architecture.md`

- "check that `system.json` is at the root" → "check that `<system-id>.vas` is at the root".
- Example: `Assert.True(File.Exists(Path.Combine(folder.Path, "orders-api.vas")));`
- "loading a folder with no `system.json`" → "loading a folder with no `.vas` file, or with two".
