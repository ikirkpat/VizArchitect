# Flow: Add a build unit from the Component level's right-click menu (request breakdown 2, 2.1, 2.2, 3)

```mermaid
flowchart TB
  U((Architect)) -->|right-click empty space<br/>on a Component level| RC

  subgraph View
    RC[MapCanvas: SelectedBox = null,<br/>current LevelScreenState.Placements.PlaceNextNewAt spot,<br/>open MapMenu: Add build unit]
    DLG[BuildUnitDialog:<br/>ID, name, description,<br/>CodePathField]
    PK[AvaloniaDialogService<br/>PickCodeFile / PickCodeFolder<br/>start in code location]
    ERR[dialog stays open,<br/>shows ErrorMessage]
    SY[MapCanvas: Placements.Sync<br/>new box at the right-click spot]
  end

  subgraph VM["View models"]
    AB[ComponentLevelViewModel.AddBuildUnit<br/>→ BuildUnitDialogViewModel.ForAdd]
    BR[CodePathFieldViewModel.BrowseFile / BrowseFolder<br/>CanBrowse = code location set]
    AC[BuildUnitDialogViewModel.Accept:<br/>ItemId.Parse, OptionalText,<br/>code path text → OpenSystem.CodePathFor]
    RL[ComponentLevelViewModel.Reload]
  end

  subgraph Core
    CP[OpenSystem.CodePathFor text:<br/>no code location → DomainRuleException<br/>full path inside → relative<br/>relative → CodePath.Parse<br/>outside → DomainRuleException]
    AP[OpenSystem.Apply AddBuildUnitChange]
    SS[SoftwareSystem.AddBuildUnit:<br/>component exists, ID format,<br/>ID and name unique in component]
    CHG[Changed, title gets *]
  end

  RC -->|Add build unit| AB --> DLG
  DLG -->|Browse file… / Browse folder…| BR --> PK -->|path or null| DLG
  DLG -->|OK| AC
  AC -->|blank code path: skip| AP
  AC --> CP -->|CodePath| AP --> SS
  CP -->|rule broken| ERR
  SS -->|rule broken| ERR
  SS -->|ok| CHG --> RL --> SY
```

A blank code path is allowed (OQ4). The path isn't checked for existence. Two build units may
share a code path (OQ5).
