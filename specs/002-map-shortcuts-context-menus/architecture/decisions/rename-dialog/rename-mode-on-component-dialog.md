# Option: Rename mode on the component dialog

## Changes

| Layer | Files | Change |
|---|---|---|
| View models | `ViewModels/ItemDetailsDialogViewModel.cs` | [CHANGED] `ShowsDescription` (true by default) |
| View models | `ViewModels/ComponentDialogViewModel.cs` | [CHANGED] `ForRename(openSystem, component)`: title "Rename component", description kept but hidden; `Accept` unchanged |
| Views | `Views/ItemDetailsDialog.axaml` | [CHANGED] description label and box bound to `ShowsDescription` |
| Views | `Text/DialogText.cs` | [CHANGED] `RenameComponentTitle` |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ Rename and Edit share one `Accept`, so they apply the same rules the same way.
- ✅ No new window or dialog service branch.
- ⚠️ The shared window gets a show/hide flag.

## Class diagram

```mermaid
classDiagram
  class ItemDetailsDialogViewModel {
    Title
    IdText
    Name
    Description
    ShowsDescription [NEW]
  }
  class ComponentDialogViewModel {
    ForAdd()
    ForEdit()
    ForRename() [NEW]
    Accept()
  }
  ItemDetailsDialogViewModel <|-- ComponentDialogViewModel
```

## Flow: rename a component

```mermaid
flowchart TB
  U((Architect)) -->|right-click box, Rename| VM
  subgraph VM_[View models]
    VM[SystemMapViewModel.RenameComponent]
    DLG[ComponentDialogViewModel.ForRename<br/>ID and name shown]
  end
  subgraph Core
    OS[OpenSystem.Apply<br/>EditComponentChange<br/>same description]
  end
  VM --> DLG
  DLG -->|cancel| X[no change]
  DLG -->|ok| OS
  OS -->|rule broken| ERR[dialog shows the reason]
```
