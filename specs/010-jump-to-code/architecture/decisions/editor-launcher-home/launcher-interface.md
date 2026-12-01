# Option: Launcher interface

| Layer | File | Change |
|---|---|---|
| Launching [NEW folder] | `Launching/ICodeEditorLauncher.cs` [NEW] | `Task Open(CodeSpotDto spot, CodeEditorDto? editor)` |
| Launching | `Launching/ProcessCodeEditorLauncher.cs` [NEW] | Starts the picked editor (its command from `KnownCodeEditors`, or the Other… command) or the default app |
| Launching | `Launching/KnownCodeEditors.cs` [NEW] | VS Code, Rider, Visual Studio: ID, name, command with `{file}` / `{line}` |
| Startup | `App.axaml.cs` [CHANGED] | Builds it with `new`, passes it to the map |
| Docs | desktop `conventions.md` [CHANGED] | Adds the Launching layer |
| Tests | `ScriptedCodeEditorLauncher` [NEW] | Records opens; can fail the next one |

**Trade-offs**
- ✅ Dialog service stays about our windows; the launcher has one job.
- ⚠️ One more layer in the desktop's list.

```mermaid
classDiagram
  class ICodeEditorLauncher {
    <<interface>>
    Open(spot, editor)
  }
  MapLevelViewModel --> ICodeEditorLauncher
  ProcessCodeEditorLauncher ..|> ICodeEditorLauncher
  ProcessCodeEditorLauncher --> KnownCodeEditors
```

```mermaid
flowchart LR
  subgraph ViewModels
    A[OpenInEditorCommand]
  end
  subgraph Launching
    B[ProcessCodeEditorLauncher]
  end
  A --> B --> C[(editor process)]
```
