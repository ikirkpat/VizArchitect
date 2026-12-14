# Flow: the menus change (action 16)

```mermaid
flowchart TB
  subgraph Views
    MW["MainWindow.axaml"]
    FILE["File: New, Open, Save, Save As, Plan ▸ [MOVED], Exit\n(IsVisible = IsPrimary)"]
    EDIT["Edit: Edit System [MOVED], Code Location, Refresh All Code,\nCode Editor… (IsVisible = IsPrimary)"]
    VIEW["View: … + Add New Window (Ctrl+Shift+N) [NEW]"]
    MAPV["SystemMapView: Edit System and Refresh all code buttons [REMOVED]"]
    KEYS["every window: key bindings for Ctrl+S, Ctrl+Alt+S, Ctrl+R,\nCtrl+Shift+L, Ctrl+T, Ctrl+W, Ctrl+F4, Ctrl+Shift+N, Ctrl+Shift+W"]
  end
  subgraph VM["View models"]
    S["AppSessionViewModel commands"]
    W["MainWindowViewModel commands"]
  end
  MW --> FILE --> S
  MW --> EDIT --> S
  MW --> VIEW --> W
  MW --> KEYS --> S
  KEYS --> W
  MAPV
```

Ctrl+N (New System) and Ctrl+O work in every window too, as File shortcuts. Today's shortcuts
are bound to menu items, so a window without the menu gets its own key bindings to the same
session commands.
