# Flow: Right-click a component: Edit, Rename, Remove (request breakdown 8)

```mermaid
flowchart TB
  U((Architect)) -->|right-click a box| RC

  subgraph View
    RC[MapCanvas: box under pointer<br/>→ SelectedBox = box, open BoxMenu]
    SY[MapCanvas / BoxPlacements.Sync:<br/>box with PreviousKey takes that spot]
    RD[RenameDialog: ID, name]
  end

  subgraph VM["View models"]
    E[EditComponentCommand<br/>→ ComponentDialogViewModel.ForEdit]
    RN[RenameComponentCommand<br/>→ RenameComponentDialogViewModel]
    RM[RemoveComponentCommand<br/>→ IDialogService.Confirm]
    RL[ReloadBoxes change:<br/>EditComponentChange with new ID<br/>→ new box PreviousKey = CurrentId]
  end

  subgraph Core
    OSE[OpenSystem.Apply EditComponentChange<br/>Changed with the change]
    OSR[OpenSystem.Apply RemoveComponentChange]
  end

  RC -->|Edit| E --> OSE
  RC -->|Rename| RN --> RD -->|ok| OSE
  RD -->|rule broken| ERR[dialog shows the reason]
  RC -->|Remove| RM -->|confirmed| OSR
  RM -->|cancel| X[no change]
  OSE --> RL --> SY
  OSR -->|Changed| RL
```

Rename keeps the component's description: `RenameComponentDialogViewModel.Accept` passes the
current one into `EditComponentChange`. The menu items bind to the same commands the removed
buttons used, so their `CanExecute` (a box is selected) still applies.
