# Flow: Right-click a build unit: Edit, Rename, Edit Code, Remove (request breakdown 4)

```mermaid
flowchart TB
  U((Architect)) -->|right-click a build unit box| RC

  subgraph View
    RC[MapCanvas: SelectedBox = box,<br/>open BoxMenu from Level.BoxMenuItems]
    BD[BuildUnitDialog: ID, name,<br/>description, code path]
    RD[RenameDialog: ID, name]
    CD[CodePathDialog: code path]
    ERR[dialog shows the reason]
    SY[MapCanvas: box with PreviousKey<br/>takes that spot]
  end

  subgraph VM["View models"]
    E[EditBuildUnit<br/>→ BuildUnitDialogViewModel.ForEdit]
    R[RenameBuildUnit<br/>→ RenameBuildUnitDialogViewModel<br/>keeps description, code path]
    C[EditCode<br/>→ CodePathDialogViewModel<br/>keeps ID, name, description]
    RM[RemoveBuildUnit<br/>→ IDialogService.Confirm names it]
    RL[ComponentLevelViewModel.Reload change:<br/>EditBuildUnitChange with new ID<br/>→ PreviousKey = CurrentId]
  end

  subgraph Core
    CP[OpenSystem.CodePathFor]
    OE[OpenSystem.Apply EditBuildUnitChange]
    OR[OpenSystem.Apply RemoveBuildUnitChange]
  end

  RC -->|Edit| E --> BD -->|OK| CP --> OE
  RC -->|Rename| R --> RD -->|OK| OE
  RC -->|Edit Code| C --> CD -->|OK| CP
  BD & RD & CD -->|rule broken| ERR
  RC -->|Remove| RM -->|confirmed| OR
  RM -->|cancel| X[no change]
  OE -->|Changed| RL --> SY
  OR -->|Changed| RL
```

Every change is unsaved work until File → Save (4.5). Edit Code's dialog holds only the code path
for now; the adapter joins it in a later request.
