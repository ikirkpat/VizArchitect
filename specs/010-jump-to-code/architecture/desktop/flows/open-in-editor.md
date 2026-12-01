# Flow: Open in Editor (menu or Ctrl+G)

Breakdown 1.1, 1.2, 4.1, 4.3, 4.4, 5.

```mermaid
flowchart TB
  subgraph Views
    A["Pick Open in Editor\nor Ctrl+G / Cmd+G on the selected box"]
  end
  subgraph ViewModels
    B{"MapLevelViewModel.OpenInEditorCommand\nselected box Spot?"}
    C["IDialogService.ShowError(Problem)"]
    D["IMachineSettings.CodeEditor()"]
    J{"editor picked?"}
    K["HasShownEditorHint()?\nno → MarkEditorHintShown()\nConfirm(hint, 'Pick editor…')"]
    L[CodeEditorPicker.Pick]
    M["ShowError(could not start editor)"]
  end
  subgraph Launching
    E["ICodeEditorLauncher.Open(spot, editor)"]
  end
  subgraph CoreApi["Core.Api"]
    F[IMachineSettings]
  end
  B -->|null: nothing happens| Z((end))
  A --> B
  B -->|Problem| C
  B -->|FilePath| D --> F
  D --> E
  E -->|IOException| M
  E --> G[("Picked editor at file + line\nor default app at file")]
  E --> J
  J -->|yes| Z
  J -->|no| K --> F
  K -->|confirmed| L
```

- Ctrl+G with no selection, or on a box with no `Spot`, does nothing.
- Nothing here calls `Apply`, so it works while the system is read-only.
- The hint is shown at most once per machine (`MarkEditorHintShown` before showing it).
