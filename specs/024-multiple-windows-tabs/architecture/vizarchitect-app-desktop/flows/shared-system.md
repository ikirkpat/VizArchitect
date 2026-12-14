# Flow: one system, seen and changed from every window (actions 13, 14)

```mermaid
flowchart TB
  subgraph Views
    ED["any window: map edits, comments, palette, Revert,\nCtrl+S / Ctrl+R / Ctrl+X / Ctrl+V / Esc"]
    PLAN["primary's File → Plan → Open / Close"]
    TITLE["every MainWindow.Title binding"]
    TOAST["toast in the window that made the change;\nreload toast in the active window"]
  end
  subgraph VM["View models"]
    WA["window's MapActivity.WriteInBackground\n(notes this window as the last writer)"]
    SES["AppSessionViewModel: Title (* while unsaved),\nCut : SharedCodeCut, plan commands"]
    CUT["SharedCodeCut.Changed → every window's levels mark IsCut"]
    MAPS["each window's SystemMapViewModel + levels\nreload on Changed (only shown levels)"]
  end
  subgraph Api["Core.Api"]
    W["IOpenSystem writes"]
    CH["Changed / NotesChanged / FolderChanged"]
  end

  ED --> WA --> W --> CH
  ED -- "Ctrl+X / Esc" --> CUT
  PLAN --> SES --> W
  CH --> SES --> TITLE
  CH --> MAPS
  CH -- "Summary" --> SES --> TOAST
```

Every window shows the same open plan, since the plan is a mode of the one open system. Turning
Diffs Only off when the plan closes happens in each window's map.
