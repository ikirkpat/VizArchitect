# D3 option A: Filter in the dialog

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop | `ViewModels/MoveToComponentDialogViewModel.cs` [NEW] | `SearchText`; `Results` from `Current.Components` whose name or ID contains the text (ignoring capital letters), sorted by name; first selected; `Accept` calls `MoveBuildUnits` |
| Desktop | `ViewModels/ComponentChoiceViewModel.cs` [NEW] | one result row: name, kind label, plan status text |
| Desktop | `Views/MoveToComponentDialog.axaml(.cs)` [NEW] | laid out like Find |
| Desktop | `Dialogs/AvaloniaDialogService.cs` | maps the view model to the window |
| Desktop | `Text/DialogText.cs` | title, search placeholder, hint |

## API contract change

None.

## Trade-offs

- ✅ No Core or API change.
- ✅ Same approach as Show Hidden….
- ⚠️ Ordering is by name, not Find's "best match first".

## Class diagram

```mermaid
classDiagram
  class MoveToComponentDialogViewModel { [NEW] SearchText Results SelectedResult Accept() }
  class ComponentChoiceViewModel { [NEW] Id Name KindLabel PlanStatusText }
  RuleCheckedDialogViewModel <|-- MoveToComponentDialogViewModel
  MoveToComponentDialogViewModel --> ComponentChoiceViewModel
  MoveToComponentDialogViewModel --> IOpenSystem : Current.Components, MoveBuildUnits
```

## Flow

```mermaid
flowchart LR
  User([Architect]) -->|types| VM[MoveToComponentDialogViewModel]
  VM --> Filter[filter Current.Components by name or ID] --> Rows[Results, first selected]
```
