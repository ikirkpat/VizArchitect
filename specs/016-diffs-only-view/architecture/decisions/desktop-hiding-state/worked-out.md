# D2 option A: Work it out on every reload

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `SystemMapViewModel` [CHANGED] | `IsDiffsOnly`; `ToggleDiffsOnly()`, `TurnOffDiffsOnly()`; pushes it to every kept level (like `IsShown`) and reloads the shown one; turns it off when the plan closes. |
| View models | `MapLevelViewModel` [CHANGED] | `IsDiffsOnly` (set by the map), `shownByHand` set, `allLines` kept from `ReplaceLines`; `ReplaceBoxes` hides `hidden` ∪ (marked outside − `shownByHand`) while on. Clears `shownByHand` when Diffs Only turns off. |
| View models | `MapBoxViewModel` [CHANGED] | `IsOutsideDiffs`. |

## API contract change

None beyond D1.

## Trade-offs

- ✅ Plan changes show right away with no extra work (request 4.3).
- ✅ Turning off is one flag; Hide's list never holds Diffs Only's picks (request 5.1).
- ✅ Follows "re-read on `Changed`".
- ⚠️ `HiddenBoxes` (for Show Hidden…) becomes a computed list over two sources.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel { +IsDiffsOnly NEW +ToggleDiffsOnly() NEW +TurnOffDiffsOnly() NEW }
  class MapLevelViewModel { +IsDiffsOnly NEW -hidden -shownByHand NEW -allLines NEW +ReplaceBoxes() CHANGED }
  class MapBoxViewModel { +IsOutsideDiffs NEW }
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
```

## Flow chart (reload while Diffs Only is on)

```mermaid
flowchart LR
  subgraph Level[MapLevelViewModel]
    Reload[reload on Changed / toggle] --> Hide[hidden ∪ outside − shownByHand]
    Hide --> Boxes[Boxes, Lines]
  end
  subgraph Core
    Read[CodeMapFor / MethodFlowFor / Current with marks]
  end
  Reload --> Read --> Reload
```
