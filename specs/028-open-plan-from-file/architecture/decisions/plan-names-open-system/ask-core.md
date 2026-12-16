# Option A: Ask Core

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | `[NEW] bool IsSystemOf(PlanFileDto planFile)` |
| Core | `Editing/OpenSystem.cs` | `[NEW] IsSystemOf`: false with no folder; else `PathsAreSame(FolderPath, folder of planFile.SystemFilePath)` |
| Desktop tests | `Fakes/FakeOpenSystem.cs` | `[NEW] IsSystemOf`, set by the test |
| Desktop | `ViewModels/AppSessionViewModel.cs` | Calls `Map.OpenSystem.IsSystemOf(planFile)` to skip the question |

**API contract (Core.Api):** `IOpenSystem.IsSystemOf(PlanFileDto planFile) → bool`. No exceptions.

**Trade-offs**

- ✅ One path rule, in Core, next to `PathsAreSame`.
- ✅ Easy to unit test in Core, and easy to fake in the desktop tests.
- ⚠️ One more member on `IOpenSystem`.

```mermaid
classDiagram
  class IOpenSystem { <<interface>> +FolderPath +IsSystemOf(PlanFileDto) bool [NEW] }
  class AppSessionViewModel { -OpenPlanFile(path) [CHANGED] }
  AppSessionViewModel --> IOpenSystem
```

```mermaid
flowchart LR
  subgraph Desktop
    VM[AppSessionViewModel.OpenPlanFile]
  end
  subgraph Api[Core.Api]
    I[IOpenSystem.IsSystemOf NEW]
  end
  subgraph Core
    O[OpenSystem.IsSystemOf → PathsAreSame]
  end
  VM --> I --> O
  O -- true: open over it / false: ask --> VM
```
