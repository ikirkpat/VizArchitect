# Flow: Right-click empty space, Add component (request breakdown 7)

```mermaid
flowchart TB
  U((Architect)) -->|right-click empty space| RC

  subgraph View["MapCanvas"]
    RC[OnPointerPressed right button:<br/>no box → SelectedBox = null,<br/>BoxPlacements.PlaceNextNewAt map point,<br/>open MapMenu]
    SY[BoxPlacements.Sync:<br/>the one new key goes at the spot]
    R[Render]
  end

  subgraph VM["View models"]
    A[SystemMapViewModel.AddComponentCommand]
    DLG[ComponentDialogViewModel.ForAdd]
    RL[ReloadBoxes]
  end

  subgraph Core
    OS[OpenSystem.Apply AddComponentChange]
    SYS[SoftwareSystem rules]
  end

  RC -->|Add component| A --> DLG
  DLG -->|cancel| X[no change; next press<br/>forgets the spot]
  DLG -->|ok| OS --> SYS
  SYS -->|rule broken| ERR[dialog shows the reason]
  SYS -->|ok| RL -->|Boxes changed| SY --> R
```

No system open means no map, so no menu.
