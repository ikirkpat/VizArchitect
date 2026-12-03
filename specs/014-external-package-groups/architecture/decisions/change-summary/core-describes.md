# Option B: Core describes, the desktop words it

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `ChangeAction.cs` [NEW] | enum: Added, Edited, Renamed, Removed, Moved, Linked, Unlinked, Grouped, Ungrouped, JoinedGroup, LeftGroup, Reverted, Generated, PlanStarted, PlanEdited, PlanDeleted, Saved, … |
| Api | `ChangeSummaryDto.cs` [NEW] | `Action`, `ItemKind?`, `ItemNames`, `Count`, `TargetName?`, `PlanId?`, `PlanTitle?`, `RefusedCount` |
| Api | `OpenSystemChangedEventArgs` [CHANGED] | `+ ChangeSummaryDto? Summary` (null only for screen-only events) |
| Core / Editing | `ISystemChange` [CHANGED] | `+ ChangeSummary? Summary` set in `ApplyTo` from what was really done |
| Core / Changes | every change class [CHANGED] | sets its summary; `RemoveItemsChange` counts removed and refused; `SetPlanEntryChange` takes the inner edit's summary |
| Core / ApiAdapters | `OpenSystemApi` [CHANGED] | maps the summary, adds the open plan's ID and title; `Save` raises a `Saved` summary |
| Desktop / Dialogs | `IToastService`, `AvaloniaToastService` [NEW] | `Show(string message)` |
| Desktop / ViewModels | `ToastWording.cs` [NEW], `MainWindowViewModel` [CHANGED] | on `Changed` with a summary, word it with `ToastText` and show it; on `FolderChanged`, the reload toast |
| Desktop / Text | `ToastText.cs` [NEW] | formats per action, the plan suffix, counts |

## API contract change

| Member | Kind | Shape |
|---|---|---|
| `OpenSystemChangedEventArgs.Summary` [NEW] | event data | `ChangeSummaryDto?` |
| `ChangeSummaryDto` [NEW] | value | `ChangeAction Action, ItemKind? ItemKind, IReadOnlyList<string> ItemNames, int Count, string? TargetName, ItemId? PlanId, string? PlanTitle, int RefusedCount` |

## Trade-offs

- ✅ One place words every toast; a new change kind gets a toast by setting its summary.
- ✅ Says what actually happened (counts after refusals, build units added along the way).
- ✅ Follows the convention: callers don't need to know what changed.
- ⚠️ Every change class gains a summary (about 30 small additions).
- ⚠️ An Api change; the CLI ignores the new field.

## Class diagram

```mermaid
classDiagram
  class ISystemChange {
    <<interface>>
    Summary
  }
  class ChangeSummary {
    Action
    ItemKind
    ItemNames
    Count
    TargetName
    RefusedCount
  }
  class OpenSystemApi {
    raise Changed with ChangeSummaryDto
  }
  class OpenSystemChangedEventArgs {
    IdChange
    Summary
  }
  class ToastWording {
    TextOf(summary)
  }
  class IToastService {
    <<interface>>
    Show(message)
  }
  ISystemChange o-- ChangeSummary
  OpenSystemApi ..> ISystemChange
  OpenSystemApi ..> OpenSystemChangedEventArgs
  ToastWording ..> OpenSystemChangedEventArgs
  ToastWording ..> IToastService
```

## Flow: drag a package out of its group

```mermaid
flowchart LR
  subgraph Desktop
    D[Level.DropPackages] --> W[IOpenSystem.MovePackagesToGroup]
    TW[ToastWording on Changed] --> S[IToastService.Show: Serilog removed from group Logging in plan Add payments]
  end
  subgraph Core
    W --> C[MovePackagesToGroupChange.ApplyTo sets Summary LeftGroup] --> R[OpenSystemApi raises Changed with summary + plan title]
  end
  R --> TW
```
