# Option: Desktop settings file

| Layer | File | Change |
|---|---|---|
| Desktop | `ICodeEditorSettings.cs`, `JsonCodeEditorSettings.cs` [NEW] | The app reads and writes `<app-data>/VizArchitect/code-editor.json` |
| Desktop | `App.axaml.cs` [CHANGED] | Builds the settings with `new` |
| Docs | desktop `conventions.md` [CHANGED] | Records an exception to "The app never reads or writes a file itself" |

**Trade-offs**
- ✅ Nothing about editors in Core at all.
- ⚠️ Breaks the desktop's file rule; needs its own safe write (Core's `SafeFileWriter` is Core's own).
- ⚠️ A second place on the machine that writes settings.

```mermaid
classDiagram
  class ICodeEditorSettings {
    <<interface>>
  }
  CodeEditorDialogViewModel --> ICodeEditorSettings
  JsonCodeEditorSettings ..|> ICodeEditorSettings
```

```mermaid
flowchart LR
  subgraph Desktop
    A[Edit → Code Editor…] --> B[CodeEditorDialogViewModel] --> C[JsonCodeEditorSettings]
  end
  C --> F[(code-editor.json)]
```
