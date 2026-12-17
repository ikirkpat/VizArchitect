# Flow: Switch the view mode (actions 1, 1.1–1.3)

```mermaid
flowchart LR
  subgraph Views
    P[PlanChangesPanel: three-way choice]
  end
  subgraph ViewModels
    VM[PlanChangesViewModel.PickMode]
    R[Reload: lay out in new mode]
    MEM[ChangeListModeMemory.Note]
    SM[SystemMapViewModel.ViewStateCopy / ApplyViewState]
  end
  subgraph CoreApi[Core.Api]
    MS[IMachineSettings.SetChangeListViewMode]
  end
  subgraph Core
    CE[ICodeEditorSettings]
  end
  subgraph Disk
    F[(code-editor.json)]
  end
  P -->|click| VM --> R
  VM --> MEM -->|background| MS --> CE --> F
  SM -.->|split-off window copies ViewMode| VM
```

Starting a window's mode:

```mermaid
flowchart LR
  subgraph ViewModels
    S[AppSessionViewModel start] --> L[ChangeListModeMemory.Load]
    W[New SystemMapViewModel] --> PC[PlanChangesViewModel ViewMode = memory.Last]
  end
  subgraph CoreApi[Core.Api]
    G[IMachineSettings.ChangeListViewMode]
  end
  subgraph Disk
    F[(code-editor.json)]
  end
  L --> G --> F
  L -.->|none saved| M[Minimal]
```

Collapse and Hide don't touch `ViewMode`; it applies again when the list shows.
