# Option B: Core sorts the file

| Layer | File | Change |
|---|---|---|
| Core.Api | `ISystemSessions.cs` | `[NEW] OpenableFileKind KindOfFile(string path)`; throws `SystemFolderException` for any other file |
| Core.Api | `OpenableFileKind.cs` | `[NEW] enum { SystemFile, PlanFile }` |
| Core | `Editing/SystemSessions.cs` | `[NEW] KindOfFile`, with `NotSystemOrPlanFileMessageFormat` |
| Desktop | `ViewModels/AppSessionViewModel.cs` | `[CHANGED] OpenFile`: switches on `KindOfFile`, shows the exception's message |
| Desktop tests | `Fakes/FakeSystemSessions.cs` | `[NEW] KindOfFile` |

**API contract (Core.Api):** `ISystemSessions.KindOfFile(string path) → OpenableFileKind`;
throws `SystemFolderException`.

**Trade-offs**

- ✅ The refusal comes from a Core exception, as the text convention says.
- ⚠️ A new enum and member for a check that only reads the extension.
- ⚠️ Two places sort by extension (this and the startup file), unless the startup file moves too.

```mermaid
classDiagram
  class ISystemSessions { <<interface>> +KindOfFile(path) OpenableFileKind [NEW] }
  class OpenableFileKind { <<enum>> SystemFile PlanFile }
  class AppSessionViewModel { +OpenFileCommand [CHANGED] }
  AppSessionViewModel --> ISystemSessions
```

```mermaid
flowchart LR
  subgraph Desktop
    VM[AppSessionViewModel.OpenFile]
  end
  subgraph Api[Core.Api]
    K[ISystemSessions.KindOfFile NEW]
  end
  subgraph Core
    S[SystemSessions.KindOfFile]
  end
  VM --> K --> S
  S -- kind / SystemFolderException --> VM
```
