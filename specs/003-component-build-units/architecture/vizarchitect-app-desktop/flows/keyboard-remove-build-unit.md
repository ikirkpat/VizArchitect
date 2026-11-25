# Flow: Remove the selected build unit with Delete or Backspace (request breakdown 5)

```mermaid
flowchart TB
  U((Architect)) -->|click a build unit box,<br/>press Delete or Backspace| K

  subgraph View
    K[SystemMapView KeyBinding<br/>→ Level.RemoveSelectedCommand]
  end

  subgraph VM["View models"]
    CE{CanExecute:<br/>a box is selected?}
    RM[ComponentLevelViewModel.RemoveBuildUnit<br/>→ IDialogService.Confirm]
  end

  subgraph Core
    OR[OpenSystem.Apply RemoveBuildUnitChange]
  end

  K --> CE
  CE -->|no| N[nothing]
  CE -->|yes| RM -->|confirmed| OR
  RM -->|cancel| N
```

Dialogs are separate modal windows, so the keys can't reach the map while one is open. On the
System level the same binding runs `SystemLevelViewModel`'s remove component.
