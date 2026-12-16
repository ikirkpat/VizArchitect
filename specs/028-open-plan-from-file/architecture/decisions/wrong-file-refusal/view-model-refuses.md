# Option A: The view model refuses

| Layer | File | Change |
|---|---|---|
| Desktop | `ViewModels/AppSessionViewModel.cs` | `[CHANGED] OpenFile` (was `OpenSystem`): picks, then `.vap` → plan flow, `.vas` → system flow, else `ShowError(DialogText.NotSystemOrPlanFileFormat)` |
| Desktop | `Text/DialogText.cs` | `[NEW] NotSystemOrPlanFileFormat` = "{0} isn't a system or plan file: system files end in .vas and plan files in .vap." |

No Core.Api change.

**Trade-offs**

- ✅ No new Core.Api member; matches `IsPlanFile` for the startup file.
- ⚠️ A refusal message lives in the app, not in a Core exception.

```mermaid
classDiagram
  class AppSessionViewModel { +OpenFileCommand [CHANGED] -IsSystemFile(path) [NEW] -IsPlanFile(path) }
  class DialogText { +NotSystemOrPlanFileFormat [NEW] }
  AppSessionViewModel --> DialogText
```

```mermaid
flowchart LR
  subgraph Desktop
    P[PickSystemOrPlanFileToOpen] --> R{extension}
    R -- .vas --> S[OpenSystemFile]
    R -- .vap --> Pl[OpenPlanFile]
    R -- other --> E[ShowError NotSystemOrPlanFileFormat]
  end
```
