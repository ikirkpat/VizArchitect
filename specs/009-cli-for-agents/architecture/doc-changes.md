# Architecture doc changes

## New

- **Service:** `/mich-docs-init-component-architecture "VizArchitect.App.Cli" src/Apps/VizArchitect.App.Cli`
- **Test suite:** none. The CLI's tests are unit tests (D6), so the unit suite's docs change below.
  The two new test projects (`tests/Apps/VizArchitect.App.Fakes`, `tests/Apps/VizArchitect.App.Cli.Tests`)
  are listed in `services.md`.

## `services.md`

- **Deployed Services**, new row:
  `| **VizArchitect.App.Cli** | Command-line app for AI agents (or people) to look at and change a system in a system folder, one command per run, answering in JSON or text; takes turns editing with the desktop app through the system's edit lock, holding it for a session an agent starts and ends | .NET 10, System.CommandLine, Roslyn (through VizArchitect.CodePort.Net) | src/Apps/VizArchitect.App.Cli | Run on the user's own machine from source with dotnet run; no packaging or CI yet |`
- **Deployed Services**, `VizArchitect.App.Desktop` purpose: add ", read-only (with a banner) while another app holds the system's edit lock, reloading what other apps save".
- **Dev/CI-Only Tooling**, new rows:
  - `| VizArchitect.App.Fakes | The Core.Api fakes (FakeSystemSessions, FakeOpenSystem) shared by the app test projects; no CI pipeline yet | tests/Apps/VizArchitect.App.Fakes |`
  - `| VizArchitect.App.Cli.Tests | Unit tests for the command-line app's commands and output, against the Core.Api fakes; no CI pipeline yet | tests/Apps/VizArchitect.App.Cli.Tests |`
- **Dev/CI-Only Tooling**, `VizArchitect.App.Desktop.Tests` purpose: "…plus the fakes of the Core.Api interfaces" becomes "…using the Core.Api fakes from VizArchitect.App.Fakes".
- **Shared Libraries:**
  - `VizArchitect.Core` purpose: add "the system's edit lock (with a heartbeat and edit sessions), and watching the system folder". Referenced By: add "VizArchitect.App.Cli (for `AddVizArchitectCore` only)".
  - `VizArchitect.Core.Api` Referenced By: add `VizArchitect.App.Cli`, `VizArchitect.App.Fakes`, `VizArchitect.App.Cli.Tests`.
  - `VizArchitect.CodePort.Net` Referenced By: add "VizArchitect.App.Cli (for `AddCSharpCodeAdapter` only)".
  - `VizArchitect.Domain.Common` purpose: add `EditLockedException` to its list.

## `service-level-diagram.md`

- **Internal Services & Data Stores** diagram:
  - In `Clients`, new node: `CliApp["VizArchitect.App.Cli\n(command-line app)"]`.
  - New arrows:
    - `CliApp -->|"local file I/O: read per command, write after each change while holding the edit lock"| SystemFolder`
    - `CliApp -->|"local file I/O: read, write right away"| CodeLocations`
    - `CliApp -->|"local file I/O: read only, on code generate / refresh-all"| UserCode`
    - `CliApp -.->|"MSBuild evaluates projects"| DotNetSdk`
  - Changed arrow: `DesktopApp -->|"local file I/O: read on Open and when it changes, write on Save while holding the edit lock"| SystemFolder`.
  - `SystemFolder` label: add `+ .vizarchitect.lock`.
- **Caveats:**
  - "Everything runs in one process" becomes "Each app runs in its own process on the user's machine; the two share only the files".
  - New caveat: "Both apps may have one system folder open at once, but only the holder of the system's edit lock (`.vizarchitect.lock`) may change it. The desktop holds it while it has unsaved work; the command-line app holds it for an agent's session or one change command. The other app can only read; the desktop shows a read-only banner. A lock whose holder has gone quiet past its limit (2 minutes, or 10 for a session) is stale and is replaced by the next app to take it."
  - New caveat: both apps share the machine code location settings file.
- **Relationship Reference**, new rows:
  - `| VizArchitect.App.Cli | System folder | Local file I/O (JSON) + edit lock file | JsonSystemFolderStore and JsonEditLockStore in VizArchitect.Core; folder from --folder or the current folder |`
  - `| VizArchitect.App.Cli | Machine code location settings | Local file I/O (JSON) | Same file as the desktop, from VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath |`
  - `| VizArchitect.App.Cli | The user's code | Local file I/O (read only) | CSharpCodeAdapter, as for the desktop |`
  - `| VizArchitect.App.Cli | .NET SDK | MSBuild build host | As for the desktop |`
  - Changed: `| VizArchitect.App.Desktop | System folder | Local file I/O (JSON) + edit lock file + folder watcher | … also watched by Core while open |`.

## `external-dependencies.md`

- **System folder:**
  - "Written … only on File → Save" becomes "Written by the desktop on File → Save and by the command-line app after each change command, and only by the holder of the edit lock".
  - Add: "Also holds `.vizarchitect.lock` while an app holds the system's edit lock: a JSON record of the holder (`desktop`, `cli-session` or `cli-command`), its ID, machine, since and last activity, written by `JsonEditLockStore` (`src/Core/VizArchitect.Core/Storage/`). It's created only if missing, refreshed every 30 seconds by the desktop and on each command in a session, and deleted when let go. It's ignored when checking a folder is empty and when stamping, and teams should keep it out of version control."
  - Add: "While a system is open, Core watches the folder and its subfolders for changes."
  - "Used by VizArchitect.App.Desktop" becomes "Used by VizArchitect.App.Desktop and VizArchitect.App.Cli".
- **Machine code location settings:**
  - "The path is built in `src/Apps/VizArchitect.App.Desktop/App.axaml.cs`" becomes "The path comes from `VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath()`, used by both apps".
  - Add: "Core watches it and re-reads it when the other app changes it."
  - "Used by" adds VizArchitect.App.Cli.
- **The user's code:** "Used by" adds VizArchitect.App.Cli.

## `modules/VizArchitect.Core.md`

- **Project layout:**
  - `Editing/`: add "`EditLock` takes, refreshes (a 30-second heartbeat for the desktop), lets go of and breaks the system's edit lock, and says whether another live app holds it; `OpenSystem` is opened as an editor (the desktop, a session or a one-off command), takes the lock on its first change (re-reading the folder first if it changed since it was loaded), lets go on `Save` (except for a session) and `Close`, and reloads on outside changes when it has no unsaved work. `SystemSessions` also starts and ends edit sessions."
  - `Storage/`: add "`IEditLockStore` (`JsonEditLockStore`, the `.vizarchitect.lock` record, `EditLockRecord`), `IFolderWatcher` (`FileSystemFolderWatcher`), `FolderStamp` and `ISystemFolderStore.StampOf`."
  - `ApiAdapters/`: add `VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath`.
- **"Every change goes through `OpenSystem.Apply`"**: "Nothing writes to the system folder until File → Save" becomes "Nothing writes to the system folder until `Save`: the desktop calls it on File → Save, the command-line app after each change". Add: "`Apply` first takes the edit lock and throws `EditLockedException` if another live app holds it."
- New section **"Only the edit lock's holder writes"**: the lock record and its stale limits (2 minutes for the desktop or a one-off command, 10 for a session), taking with create-only-if-missing, letting go only by the holder's ID, breaking only a session's (Take Over), and `IClock` for testing.
- **Write methods return nothing**: add `TakeOverEditLock`, `Close`, `StartEditSession` (returns the token, like the factories), `EndEditSession`.
- **Ports with one JSON implementation each**: add `IEditLockStore`, `IFolderWatcher` and `IClock`, registered by `AddVizArchitectCore`.
- **The system folder**: add `.vizarchitect.lock` and that the store ignores it.
- **Testing:** add `FakeEditLockStore`, `FakeFolderWatcher` and `FakeClock` to the Core fakes; `EditLock` unit tested in `Editing/`; `JsonEditLockStore`, `FileSystemFolderWatcher` and `StampOf` integration tested in `Storage/`.

## `modules/VizArchitect.Core.Api.md`

- **Project layout:** add `EditLockDto` and `EditLockHolder`.
- **One method per user action:** add `TakeOverEditLock`, `Close`, `StartEditSession`, `EndEditSession`; reads `EditLock` and `CanEdit`; `Open` takes an optional editor ID; every write may throw `EditLockedException`.
- **The change event:** add `FolderChanged`, raised on a worker thread after Core reloads the system from the folder; `Changed` is also raised when the edit lock's holder changes.
- **Testing:** the fakes move to `tests/Apps/VizArchitect.App.Fakes/`, used by the desktop's and the command-line app's tests; `FakeOpenSystem` can script an edit lock held by another app and an `EditLockedException`.

## `modules/VizArchitect.Domain.Common.md`

- Add `EditLockedException` to the errors: thrown by any write while another live app holds the edit lock, carrying the holder and since.

## `components/vizarchitect-app-desktop/`

- **`conventions.md`**, The screen: new bullet "**Only one app edits a system at a time.**" (read-only while another app holds the edit lock, with the banner naming it and since when, Take Over for a session after confirming, and reloading what other apps save, keeping the user's place). "Unsaved work is shown, not hidden" adds that the first unsaved change takes the edit lock and Save or Discard lets go.
- **`components.md`**: the `MainWindowViewModel` row gains `IsReadOnly`, `LockBannerText`, `TakeOverCommand` and closing the old system; `SystemMapViewModel` and `MapLevelViewModel` rows gain `IsReadOnly` and the reload on `FolderChanged`; `MainWindow` gains the banner.
- **Startup**: the settings path comes from `VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath()`.

## `test-suites/unit-tests/`

- **`description.md`**, When to use: "…or in a view model in `VizArchitect.App.Desktop`" becomes "…or in a view model in `VizArchitect.App.Desktop`, or a command or output mapping in `VizArchitect.App.Cli` (tested in `VizArchitect.App.Cli.Tests`)".
- Its infrastructure section: the Core.Api fakes live in `VizArchitect.App.Fakes`.

## Domain docs (applied with the request's domain changes)

- **Edit Lock** is added by `/mich-docs-init-domain-concept "Edit Lock" Storage` (request Domain
  changes).
- **System Folder** gets the lock-file exception (D3) beside "Nothing specific to one machine is
  saved in the folder", as the request's Domain changes state.
