# Option: Core lays it out

## Changes

| Layer | File | Change |
|---|---|---|
| Core (domain) | `Planning/PlanChangeTree.cs` | Work out `IsOwnChange`. |
| Core (domain) | `Planning/PlanChangeLayout.cs` [NEW] | Fold or flatten the tree, write paths. |
| Core (adapter) | `ApiAdapters/PlanMapper.cs`, `OpenSystemApi.cs` | Answer the new read. |
| Core.Api | `IOpenSystem.cs`, `ChangeListViewMode.cs` [NEW], `PlanChangeDto.cs` | `PlanChangesIn(ChangeListViewMode)`; entry gets `Path`. |
| Desktop view models | `PlanChangesViewModel.cs`, `PlanChangeItemViewModel.cs` | Ask for the chosen mode; show `Path`. |

## API change

- `IOpenSystem.PlanChangesIn(ChangeListViewMode mode) → IReadOnlyList<PlanChangeDto>` [NEW]
- `PlanChangeDto` + `string? Path` [CHANGED]

## Trade-offs

- ✅ All rules about the change list in one place; the command-line app could use them later.
- ⚠️ Core.Api grows a second shape of the same list that only the desktop uses.
- ⚠️ Switching mode reads from Core again.
- ⚠️ Departs from how the map's folding is split (`BoxFolding` is in the desktop).

## Class diagram

```mermaid
classDiagram
  class IOpenSystem { [CHANGED] +PlanChangesIn(mode) }
  class PlanChangeLayout { [NEW] Core }
  class PlanChangeDto { [CHANGED] +Path; +IsOwnChange }
  class PlanChangesViewModel { [CHANGED] ViewMode }
  PlanChangesViewModel --> IOpenSystem
  IOpenSystem ..> PlanChangeLayout
  PlanChangeLayout --> PlanChangeDto
```

## Flow: read the list in Compact or Minimal

```mermaid
flowchart LR
  subgraph Desktop
    VM[PlanChangesViewModel.Reload]
  end
  subgraph Core
    API[IOpenSystem.PlanChangesIn mode] --> T[PlanChangeTree.Build] --> L[PlanChangeLayout]
  end
  VM --> API
```
