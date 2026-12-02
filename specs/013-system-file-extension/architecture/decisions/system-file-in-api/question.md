# D1: How do the apps tell Core which system to open: by its file, or by its folder?

## Decision (2026-12-01)

**A. The Api takes the file.**

## What this decision is solving

People now open a system by picking its `.vas` system file, not its folder (request 5.1, 5.2). The
command-line app's `--folder` becomes `--system <file>`, and with it left out the command uses the
one `.vas` file in the current folder (5.2). Three things must be refused with the usual folder
failure: a file that isn't a `.vas` file, a folder with no `.vas` file, and a folder with more than
one (5.3, 6).

| Today | Where |
|---|---|
| The Api opens a system by its folder | `src/Core/VizArchitect.Core.Api/ISystemSessions.cs:31` |
| A session starts and ends by its folder | `src/Core/VizArchitect.Core.Api/ISystemSessions.cs:41`, `:48` |
| The store finds `system.json` in the folder it's given | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:95` |
| The desktop picks a folder to open | `src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs:230` |
| The command-line app turns `--folder` (or the current folder) into a full path | `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs:35` |
| `lock` / `unlock` pass the folder to the session methods | `src/Apps/VizArchitect.App.Cli/Commands/LockCommands.cs:47`, `:75` |
| The command-line app reports `SystemFolderException` as `folder`, `DomainRuleException` as `rule` | `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs:7` |

## What's fixed no matter which option

- Inside Core, an open system is still kept by its **folder** (`OpenSystem.FolderPath`). The edit
  lock, the folder watcher, stamps and this machine's code location settings all stay keyed by the
  folder, so none of them change.
- The store's `Load` finds the folder's system file itself: exactly one `*.vas` file at the top,
  any name (OQ3). None or several throws `SystemFolderException`.
- The first save still takes a folder (`IOpenSystem.Save(folderPath)`), and `CheckFolder` still
  checks a folder (request 1, 7).
- No new projects.

## The question

> "Should Core's Api take the system file's path, and own every rule about it, or should it keep
> taking a folder, with the apps turning the picked file into its folder?"

## Why it matters

The `.vas` rules (the extension, one per folder, which file a folder means) are needed by both
apps. [Code Style](../../../../../docs/conventions/code-style.md) asks for DRY and no magic strings,
and [VizArchitect.Core](../../../../../docs/architecture/modules/VizArchitect.Core.md) says rules
about the system folder live in Core's `Storage/` and fail with `SystemFolderException`. On the
other side, [VizArchitect.Domain.Common](../../../../../docs/architecture/modules/VizArchitect.Domain.Common.md)
says value types check themselves and throw `DomainRuleException`, which the command-line app
reports as `rule`, not `folder`. Where the check lives decides which error kind the user sees.

## Options

| Option | File | Summary |
|---|---|---|
| A. The Api takes the file | [file-path-api.md](file-path-api.md) | `Open`, `StartEditSession` and `EndEditSession` take the system file's path; a new `SystemFileIn(folder)` finds the one `.vas` file for the command-line default; Core's store checks it all. |
| B. The Api keeps the folder | [folder-api-with-value-type.md](folder-api-with-value-type.md) | A new `SystemFile` value type in Domain.Common checks the extension and gives the folder; each app parses the picked file and passes its folder to the unchanged Api. |

## Recommendation

**A.** Every `.vas` rule sits in one place (Core's store), both apps get the same messages, and
every failure is a `SystemFolderException`, so the command-line app reports `folder` as the request
asks. B keeps the Api smaller, but its value type would have to throw `DomainRuleException` (shown as
`rule`) or break Domain.Common's own convention. B would be the better pick only if other front ends
were coming that work with folders, not files.
