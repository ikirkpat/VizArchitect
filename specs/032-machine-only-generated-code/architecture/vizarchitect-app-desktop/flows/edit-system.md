# Flow: pick where code artifacts are saved in Edit System (breakdown 1, 1.1, 1.3, 2.2, 2.3)

```mermaid
flowchart TB
  User([Architect]) --> Menu["Edit → Edit System..."]
  subgraph Views
    Dlg["SystemDetailsDialog NEW: radio Save code artifacts to... + folder (only for This machine only)"]
  end
  subgraph VM[View models]
    VMD["SystemDetailsDialogViewModel CHANGED"]
  end
  subgraph Dialogs
    Pick["IDialogService.PickCodeArtifactsFolder NEW"]
    Conf["IDialogService.Confirm: folder already holds code artifacts"]
  end
  subgraph Api[Core.Api]
    Cur["IOpenSystem.Current: CodeArtifacts, CodeArtifactsFolder"]
    Holds["IOpenSystem.CodeArtifactsFolderHolds"]
    Ed["IOpenSystem.EditSystemDetails (unchanged)"]
    Set["IOpenSystem.SetCodeArtifactsPlace NEW"]
  end
  Menu --> VMD -->|fill in| Cur
  VMD --> Dlg
  Dlg -->|Browse…| Pick --> VMD
  Dlg -->|OK| VMD
  VMD -->|folder changed| Holds
  Holds -->|has data| Conf
  Conf -->|back out| Dlg
  VMD -->|details changed| Ed
  VMD -->|choice or folder changed| Set
```

- The folder field is filled in with this machine's folder (or the proposed default), so the user
  only ever changes it.
- Backing out of the warning keeps the dialog open with nothing changed.
