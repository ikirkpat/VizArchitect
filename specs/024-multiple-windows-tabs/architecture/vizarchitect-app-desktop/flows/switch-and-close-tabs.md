# Flow: switch tabs and close a tab (actions 5, 6)

```mermaid
flowchart TB
  subgraph Views
    CLK["click a tab"]
    X["× / middle-click on tab / Ctrl+W / Ctrl+F4 /\nmenu Close Tab, Close Other Tabs"]
  end
  subgraph VM["View models"]
    LEAVE["SystemMapViewModel: active tab's history.Leave(selection, view)"]
    ACT["MapTabsViewModel.Activate(tab)"]
    SHOW["SystemMapViewModel.ShowTab(tab):\nLevel = LevelFor(tab.Place), RestoreView, RestoreSelection"]
    CL["MapTabsViewModel.Close(tab) / CloseOthers(tab)\n(never asks: work belongs to the system)"]
    NEXT["active closed → tab to its right, else its left"]
    LAST{"no tabs left?"}
    WIN["MainWindowViewModel.CloseWindow()\n(see close-window)"]
  end

  CLK --> LEAVE --> ACT --> SHOW
  X --> CL --> LAST
  LAST -- no --> NEXT --> SHOW
  LAST -- yes --> WIN
```
