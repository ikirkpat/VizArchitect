# Flow: pick a code editor (Edit → Code Editor…, or the hint)

Breakdown 4.2, 4.3.

```mermaid
flowchart LR
  subgraph Views
    A["Edit → Code Editor…\n(or Pick editor… on the hint)"]
    D[CodeEditorDialog]
  end
  subgraph ViewModels
    B["MainWindowViewModel.PickCodeEditorCommand\n(or MapLevelViewModel)"]
    C["CodeEditorPicker.Pick"]
    E["CodeEditorDialogViewModel\nVS Code / Rider / Visual Studio / Other…\nOther needs {file}"]
  end
  subgraph CoreApi["Core.Api"]
    F["IMachineSettings.CodeEditor()\n(preselects)"]
    G["IMachineSettings.SetCodeEditor(dto)"]
  end
  subgraph Core
    H[MachineSettingsApi → JsonCodeEditorSettings]
  end
  A --> B --> C --> F
  C -->|IDialogService.ShowDialog| D --> E
  E -->|OK: Picked| C --> G --> H --> I[("code-editor.json")]
  C -->|IOException| J["ShowError"]
```

Available with or without an open system, and while the system is read-only: it's never part of
the system and never unsaved work.
