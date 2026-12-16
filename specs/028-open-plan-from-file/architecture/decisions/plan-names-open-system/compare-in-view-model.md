# Option B: Compare in the view model

| Layer | File | Change |
|---|---|---|
| Desktop | `ViewModels/AppSessionViewModel.cs` | `[NEW] private static bool NamesOpenSystem(PlanFileDto, string? folderPath)`: full paths of `FolderPath` and the folder of `SystemFilePath`, compared ordinal |

No Core.Api change.

**Trade-offs**

- ✅ No change to Core or Core.Api.
- ⚠️ A second copy of Core's path rule. If Core's rule changes (say, case-insensitive on Windows),
  the two can disagree.
- ⚠️ Bends the "product rules and file questions go to Core" convention.

```mermaid
classDiagram
  class AppSessionViewModel { -OpenPlanFile(path) [CHANGED] -NamesOpenSystem(PlanFileDto, folder) bool [NEW] }
  class IOpenSystem { <<interface>> +FolderPath }
  AppSessionViewModel --> IOpenSystem
```

```mermaid
flowchart LR
  subgraph Desktop
    VM[AppSessionViewModel.OpenPlanFile] --> C[NamesOpenSystem NEW]
  end
  subgraph Api[Core.Api]
    F[IOpenSystem.FolderPath]
  end
  C --> F
```
