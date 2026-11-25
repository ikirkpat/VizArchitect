# Option: Separate rename dialog

## Changes

| Layer | Files | Change |
|---|---|---|
| View models | `ViewModels/RenameComponentDialogViewModel.cs` | [NEW] derives `RuleCheckedDialogViewModel`; `IdText`, `Name`; `Accept` applies `EditComponentChange` with the current description |
| Views | `Views/RenameDialog.axaml(.cs)` | [NEW] ID and name, inherits `RuleCheckedDialog` |
| Dialogs | `Dialogs/AvaloniaDialogService.cs` | [CHANGED] a `CreateDialogFor` branch for the new view model |
| Views | `Text/DialogText.cs` | [CHANGED] `RenameComponentTitle` |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ Rename can grow its own behavior without touching Edit.
- ⚠️ Two places build an `EditComponentChange`; they can drift apart.
- ⚠️ A new window, view model and dialog service branch for two fields.

## Class diagram

```mermaid
classDiagram
  class RuleCheckedDialogViewModel
  class RenameComponentDialogViewModel {
    [NEW]
    IdText
    Name
    Accept()
  }
  RuleCheckedDialogViewModel <|-- RenameComponentDialogViewModel
```

## Flow: rename a component

```mermaid
flowchart TB
  U((Architect)) -->|right-click box, Rename| VM
  subgraph VM_[View models]
    VM[SystemMapViewModel.RenameComponent]
    DLG[RenameComponentDialogViewModel]
  end
  subgraph Core
    OS[OpenSystem.Apply EditComponentChange]
  end
  VM --> DLG -->|ok| OS
```
