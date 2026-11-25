# Flow: Remove the selected component with Delete or Backspace (request breakdown 9)

```mermaid
flowchart TB
  U((Architect)) -->|click a box, then Delete or Backspace| K

  subgraph View["SystemMapView"]
    K[KeyBindings Delete, Back<br/>→ RemoveComponentCommand<br/>canvas has focus after the click]
  end

  subgraph VM["SystemMapViewModel"]
    C{SelectedBox?}
    Q[IDialogService.Confirm<br/>Remove component]
  end

  subgraph Core
    OS[OpenSystem.Apply RemoveComponentChange]
  end

  K --> C
  C -->|none: CanExecute false| X[nothing happens]
  C -->|selected| Q
  Q -->|cancel| Y[no change]
  Q -->|Remove| OS -->|Changed| R[ReloadBoxes, title gets *]
```

While a dialog is open it's a separate modal window, so the keys go to the dialog's text boxes,
not the map.
