# D4: What dialog does Rename open?

## Decision (2026-11-24)

**Separate rename dialog.** A new `RenameComponentDialogViewModel` (ID and name) and
`RenameDialog` window, mapped in `AvaloniaDialogService.CreateDialogFor`. Its `Accept` applies
`EditComponentChange` with the component's current description.

## What this decision is solving

Rename opens a small dialog with just the component's ID and name (request breakdown 8.2, OQ7).
Edit keeps the full ID, name and description dialog.

| Current state | Where |
|---|---|
| One dialog view model for Add and Edit, with a factory per mode | `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentDialogViewModel.cs:33`, `:41` |
| One ID / name / description window for every item dialog | `src/Apps/VizArchitect.App.Desktop/Views/ItemDetailsDialog.axaml` |
| The dialog service maps a view model type to its window | `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs:64` |

## What's fixed

- Rename applies Core's existing `EditComponentChange`, passing the component's current
  description through unchanged. No Core change.
- Broken rules (ID format, taken ID or name, blank name) keep the dialog open with the reason, as
  every rule-checked dialog does.
- Rename is a new command on the map, `RenameComponent`, acting on the selected box.

## The question

> "Is Rename a new mode of the component dialog, or its own dialog?"

## Why it matters

The conventions say dialogs that ask for the same fields share one window, and one dialog view
model serving several actions gets a factory per action
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`). Rename asks for fewer
fields, so both reusing the window with the description hidden and adding a new window fit.

## Options

| Option | File | Summary |
|---|---|---|
| Rename mode on the component dialog | [rename-mode-on-component-dialog.md](rename-mode-on-component-dialog.md) | `ComponentDialogViewModel.ForRename`; the shared window hides the description when the view model says so. |
| Separate rename dialog | [separate-rename-dialog.md](separate-rename-dialog.md) | A new `RenameComponentDialogViewModel` and `RenameDialog` window with ID and name only. |

## Recommendation

**Rename mode on the component dialog.** It's one factory and one "show description" flag, and the
rename runs through exactly the same code as Edit, so the two can't drift apart. A separate dialog
would be better if Rename later gains its own behavior (for example, a plan's "renamed" change,
G6).
