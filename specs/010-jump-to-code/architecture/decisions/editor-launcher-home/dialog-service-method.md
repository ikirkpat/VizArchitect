# Option: Dialog service method

| Layer | File | Change |
|---|---|---|
| Dialogs | `IDialogService.cs` [CHANGED] | `Task OpenInEditor(CodeSpotDto spot, CodeEditorDto? editor)` |
| Dialogs | `AvaloniaDialogService.cs` [CHANGED] | Starts the editor or the default app |
| Dialogs | `KnownCodeEditors.cs` [NEW] | Known editors and their commands |
| Tests | `ScriptedDialogService` [CHANGED] | Records opens |

**Trade-offs**
- ✅ No new folder or layer; one fake already exists.
- ⚠️ Stretches "one interface for every separate window" to cover starting other programs.

```mermaid
classDiagram
  class IDialogService {
    <<interface>>
    OpenInEditor(spot, editor)
  }
  MapLevelViewModel --> IDialogService
  AvaloniaDialogService ..|> IDialogService
```

```mermaid
flowchart LR
  subgraph ViewModels
    A[OpenInEditorCommand]
  end
  subgraph Dialogs
    B[AvaloniaDialogService.OpenInEditor]
  end
  A --> B --> C[(editor process)]
```
