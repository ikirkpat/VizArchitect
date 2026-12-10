# Option: Own view model

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `PlanCommentsViewModel.cs` | [NEW] `Rows`, `IsEmpty`, `Count`, `Reload()` (async, `RunAside`), listens to `NotesChanged`. |
| View models | `PlanCommentRowViewModel.cs` | [NEW] `Where` (names, "+N more" or inside text), `Author`, `IsAgent`, `ReplyCountText`, `LastReplier`, `ShowCommand`. |
| View models | `PlanChangesViewModel.cs` | [CHANGED] holds `Comments`; `IsTreeShown` also hides comments. |
| Views | `PlanCommentsList.axaml` | [NEW] heading with count, empty message, rows. |
| Views | `PlanChangesPanel.axaml` | [CHANGED] docks `PlanCommentsList` below the tree, shown with `IsTreeShown`. |
| Text | `MapText.cs` | [CHANGED] comments heading, empty, "+{0} more", "Inside {0}", "World view", reply counts, "last:". |

## Trade-offs

- ✅ Each list has one job and its own tests.
- ✅ Async notes reload stays out of the sync change tree.
- ⚠️ Two more files and one more control.

## Shape

```text
ViewModels/
  PlanChangesViewModel.cs        [CHANGED] .Comments
  PlanCommentsViewModel.cs       [NEW]
  PlanCommentRowViewModel.cs     [NEW]
Views/
  PlanChangesPanel.axaml         [CHANGED] hosts PlanCommentsList
  PlanCommentsList.axaml(.cs)    [NEW]
```
