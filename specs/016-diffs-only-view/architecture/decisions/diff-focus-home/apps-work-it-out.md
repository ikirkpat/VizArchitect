# D1 option B: Each app works it out

## Changes

| Layer | File | Change |
|---|---|---|
| Core, Core.Api | none | Nothing changes. |
| Desktop | `ViewModels/DiffsOnlyFilter.cs` [NEW] | From the level's `MapBoxViewModel`s (plan status, children) and `MapLineViewModel`s (ends), the keys outside the diffs. |
| Desktop | `MapLevelViewModel.ReplaceBoxes` [CHANGED] | Hides what `DiffsOnlyFilter` says. |
| CLI | `Running/DiffsOnlyFilter.cs` [NEW] | The same rule over `CodeMapDto` / `MethodFlowDto`, plus left-out neighbors. |
| CLI | `MapCommands`, `FlowCommands`, `BoxOutput`, `FlowNodeOutput` [CHANGED] | `--diffs-only`; filter; print `hasLeftOutNeighbors`; refuse with no plan in the command. |

## API contract change

None.

## Trade-offs

- ✅ Smallest change; Core and its fakes stay as they are.
- ⚠️ Breaks "Levels don't work out … which nodes show; Core does" (desktop conventions) and "A
  command never checks a domain rule itself" (command-line conventions).
- ⚠️ The same rule written twice, over two different shapes (breaks DRY); they can drift.
- ⚠️ The command-line app would check "needs a plan" itself.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel { +ReplaceBoxes() CHANGED }
  class DesktopDiffsOnlyFilter { <<NEW>> +OutsideKeys(boxes, lines) }
  class CliDiffsOnlyFilter { <<NEW>> +Filter(CodeMapDto) +Filter(MethodFlowDto) }
  MapLevelViewModel --> DesktopDiffsOnlyFilter
  MapCommands --> CliDiffsOnlyFilter
```

## Flow chart (a code level read)

```mermaid
flowchart LR
  subgraph App
    Caller[Desktop level / CLI map show]
    Filter[DiffsOnlyFilter, one per app]
  end
  subgraph Core
    Read[CodeMapFor, unchanged]
  end
  Caller --> Read --> Caller --> Filter --> Caller
```
