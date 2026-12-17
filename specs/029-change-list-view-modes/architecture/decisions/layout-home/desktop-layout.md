# Option: Desktop lays it out

## Changes

| Layer | File | Change |
|---|---|---|
| Core (domain) | `Planning/PlanChangeTree.cs`, `Planning/PlanChangeNode.cs` | Work out `IsOwnChange` per entry. |
| Core (adapter) | `ApiAdapters/PlanMapper.cs` | Map `IsOwnChange` to the DTO. |
| Core.Api | `PlanChangeDto.cs` | Add `bool IsOwnChange`. |
| Desktop view models | `ViewModels/PlanChangeLayout.cs` [NEW] | Plain static class: tree + mode → lines (`PlanChangeLine`), with folding and paths. |
| Desktop view models | `ViewModels/PlanChangePath.cs` [NEW] | Writes a path from a run of entries (`/`, `#`, `.`). |
| Desktop view models | `PlanChangesViewModel.cs`, `PlanChangeItemViewModel.cs` | Build items from lines; item gets `Path`. |

No API change beyond the new DTO field.

## Trade-offs

- ✅ Same pattern as the map's `BoxFolding`: screen arrangement in a plain desktop class, unit tested without Core.
- ✅ Core.Api keeps one change list both apps share.
- ✅ Switching mode needs no call to Core; the list re-lays what it already has.
- ⚠️ The folding and path rules live in the desktop; a command-line version later would have to move them.

## Class diagram

```mermaid
classDiagram
  class PlanChangeDto { [CHANGED] +IsOwnChange }
  class PlanChangeLayout { [NEW] +Lay(entries, mode) }
  class PlanChangeLine { [NEW] Change; Path; Children }
  class PlanChangePath { [NEW] +Of(run) }
  class PlanChangesViewModel { [CHANGED] ViewMode }
  class PlanChangeItemViewModel { [CHANGED] +Path }
  PlanChangesViewModel --> PlanChangeLayout
  PlanChangeLayout --> PlanChangePath
  PlanChangeLayout --> PlanChangeLine
  PlanChangeLine --> PlanChangeDto
  PlanChangeItemViewModel --> PlanChangeLine
```

## Flow: read the list in Compact or Minimal

```mermaid
flowchart LR
  subgraph Desktop
    VM[PlanChangesViewModel.Reload] --> L[PlanChangeLayout.Lay]
    L --> I[PlanChangeItemViewModel per line]
  end
  subgraph Core
    API[IOpenSystem.PlanChanges] --> T[PlanChangeTree.Build + IsOwnChange]
  end
  VM --> API
```
