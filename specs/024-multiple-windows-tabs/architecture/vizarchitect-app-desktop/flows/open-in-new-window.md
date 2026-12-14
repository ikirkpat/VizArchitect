# Flow: open a node in a new window, or a new window with nothing selected (actions 2, 4)

```mermaid
flowchart TB
  subgraph Views
    G["Ctrl+Shift+opening click / menu Split to New Window /\nbreadcrumb menu / Ctrl+Shift+N / View → Add New Window"]
    APP["App.axaml.cs: on WindowOpened, new MainWindow\n+ its own dialog and toast services;\nCanvas.CopyLayoutFrom(source canvas, by place)"]
    TD["TabDragCoordinator.Register(new window's bar)"]
  end
  subgraph VM["View models"]
    NAV["MapNavigator.Open(place, NewWindow)\n(or OpenSelectedOrCurrent)"]
    SES["AppSessionViewModel.OpenWindow(from window, tab)"]
    WIN["new MainWindowViewModel(IsPrimary = false)"]
    COPY["Map.ApplyViewState(from.Map.ViewStateCopy()):\nView choices + grouping, each level's LevelViewState,\nplan changes panel IsHidden / Width"]
    TAB["one tab: the place, a copy of the source tab's history;\nsame place → same MapViewSpot"]
  end
  subgraph Api["Core.Api"]
    R["CodeMapFor / MethodFlowFor (new window's grouping)"]
  end

  G --> NAV --> SES --> WIN --> COPY --> TAB
  SES -. WindowOpened .-> APP --> TD
  TAB --> R
```

The "switch to the tab" rule never applies here: a node open in a tab of this window still opens
in the new window.
