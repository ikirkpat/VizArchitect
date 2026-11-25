# Flow: Cancel linking (request breakdown 7)

```mermaid
flowchart TB
  subgraph Triggers
    K[Escape on canvas]
    R[right-click: cancels, opens no menu]
    F[canvas LostFocus:<br/>breadcrumb, button, menu bar]
    W[window Deactivated:<br/>a dialog, another app]
    C[IOpenSystem.Changed:<br/>Save, any edit]
  end

  subgraph VM["App view models"]
    X[Level.CancelLinking:<br/>Linking = null; SelectedBox stays]
    DEL[RemoveSelectedCommand.CanExecute = false<br/>while Linking != null]
  end

  subgraph View["Map"]
    RD[redraw: no arrow, no looks]
  end

  K --> X
  R --> X
  F --> X
  W --> X
  C -->|Reload| X
  X --> RD
```
