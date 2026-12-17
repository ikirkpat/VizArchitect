# D2: Where is the last picked view mode kept on the machine?

## Decision (2026-12-17)

Add to code-editor.json ([code-editor-file.md](code-editor-file.md)).

## What this decision is solving

The last view mode picked has to survive a restart, on this machine only.

| Today | Where |
|---|---|
| Machine settings reach the app only through `IMachineSettings` | `src/Core/VizArchitect.Core.Api/IMachineSettings.cs:8` |
| Code editor pick and hint live in `code-editor.json` | `src/Core/VizArchitect.Core/Settings/JsonCodeEditorSettings.cs:11` |
| Recent plans have their own file and port | `src/Core/VizArchitect.Core/Settings/JsonRecentPlans.cs`, `IRecentPlans.cs` |
| Code locations have their own file and port | `src/Core/VizArchitect.Core/Settings/JsonCodeLocationSettings.cs` |
| Files are placed beside the code location settings file | `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs:68`, `:82` |

## Fixed no matter which option

- The app reads and writes it only through `IMachineSettings` (new `ChangeListViewMode()` and
  `SetChangeListViewMode(mode)`), with a `ChangeListViewMode` enum in Core.Api. The app never
  touches the file.
- Missing setting means Minimal. Writes happen right away and are never unsaved work.

## The question

> "Does the view mode go in a new settings file with its own port, or in the existing code editor
> settings file?"

## Why it matters

The desktop conventions say files belong to Core behind Core.Api. The Core module doc shows each
kind of machine setting with its own port and JSON file (`ICodeLocationSettings`,
`ICodeEditorSettings`, `IRecentPlans`), but nothing forbids adding to one.

## Options

| Option | File | Summary |
|---|---|---|
| New view settings file | [new-view-settings-file.md](new-view-settings-file.md) | `IViewSettings` / `JsonViewSettings` in `view-settings.json` beside the others. |
| Add to code-editor.json | [code-editor-file.md](code-editor-file.md) | Add a field to the code editor settings document and port. |

## Recommendation

**New view settings file.** Each kind of machine setting already has its own port and file, and a
view mode has nothing to do with the code editor. It also gives later screen choices kept on the
machine a natural home. Adding to `code-editor.json` would only be better if keeping the number of
files down mattered more than clear names.
