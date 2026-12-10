# Option: Inside the change list

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `PlanChangesViewModel.cs` | [CHANGED] adds `Threads` rows, `HasNoThreads`, async notes reload, `NotesChanged` listener. |
| View models | `PlanCommentRowViewModel.cs` | [NEW] one row. |
| Views | `PlanChangesPanel.axaml` | [CHANGED] adds the comments section inline. |
| Text | `MapText.cs` | [CHANGED] same text. |

## Trade-offs

- ✅ Fewer files; one place for the whole panel.
- ⚠️ `PlanChangesViewModel` mixes a sync tree reload with an async, notes-driven one.
- ⚠️ Its tests grow to cover two lists.

## Shape

```text
ViewModels/
  PlanChangesViewModel.cs        [CHANGED] change tree + thread rows
  PlanCommentRowViewModel.cs     [NEW]
Views/
  PlanChangesPanel.axaml         [CHANGED]
```
