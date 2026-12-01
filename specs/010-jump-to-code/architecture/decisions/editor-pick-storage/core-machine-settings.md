# Option: Core machine settings

| Layer | File | Change |
|---|---|---|
| Core.Api | `IMachineSettings.cs` [NEW] | `CodeEditor()`, `SetCodeEditor(CodeEditorDto)`, `HasShownEditorHint()`, `MarkEditorHintShown()` |
| Core.Api | `CodeEditorDto.cs` [NEW] | `record(string EditorId, string? Command)` |
| Core | `Settings/ICodeEditorSettings.cs`, `Settings/JsonCodeEditorSettings.cs` [NEW] | Port + JSON file `<app-data>/VizArchitect/code-editor.json`, through `SafeFileWriter` |
| Core | `ApiAdapters/MachineSettingsApi.cs` [NEW] | Implements `IMachineSettings` over the port |
| Core | `ApiAdapters/ServiceCollectionExtensions.cs`, `VizArchitectCoreOptions.cs` [CHANGED] | Registers both; `CodeEditorSettingsFilePath` option with a default next to the code locations file |
| Desktop | `App.axaml.cs` [CHANGED] | Gets `IMachineSettings` from the container, passes it down |
| Fakes | `tests/Apps/VizArchitect.App.Fakes/FakeMachineSettings.cs` [NEW] | In-memory fake for app tests |

**Trade-offs**
- ✅ Follows "the app never reads or writes a file"; one safe writer for machine settings.
- ✅ Testable with a fake like the rest of Core.Api.
- ⚠️ Core gains an interface the command-line app doesn't use.

```mermaid
classDiagram
  class IMachineSettings {
    <<interface>>
    CodeEditor()
    SetCodeEditor()
    HasShownEditorHint()
    MarkEditorHintShown()
  }
  class ICodeEditorSettings {
    <<interface>>
  }
  MachineSettingsApi ..|> IMachineSettings
  MachineSettingsApi --> ICodeEditorSettings
  CodeEditorDialogViewModel --> IMachineSettings
```

```mermaid
flowchart LR
  subgraph Desktop
    A[Edit → Code Editor…] --> B[CodeEditorDialogViewModel]
  end
  subgraph Core.Api
    C[IMachineSettings.SetCodeEditor]
  end
  subgraph Core
    D[MachineSettingsApi] --> E[ICodeEditorSettings]
  end
  B --> C --> D
  E --> F[(code-editor.json)]
```
