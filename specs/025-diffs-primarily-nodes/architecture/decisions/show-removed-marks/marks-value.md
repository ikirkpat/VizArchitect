# Option B: One marks value

| Layer | File | Change |
|---|---|---|
| Core | `Planning/DiffFocus.cs`, `DiffFocusResult.cs` | same four kept sets as A |
| Core | `CodeMaps/LineTally.cs`, `CodeMapLine.cs` | + `IsWhollyRemoved` on a line |
| Core.Api | `DiffMarksDto.cs` NEW | `readonly record struct` with four bools and `IsOutside(primarilyNodes, showRemoved)` |
| Core.Api | `CodeBoxDto`, `FlowNodeDto`, `SystemDto`, `ExternalSystemDto` | `IsOutsideDiffs` + `IsOutsidePrimaryDiffs` replaced by `DiffMarks` |
| Core.Api | `CodeLineDto` | + `IsWhollyRemoved` |
| Core | three mappers | build `DiffMarksDto` |
| Desktop | `MapBoxViewModel`, `MapLevelViewModel` | carry `DiffMarks`; ask it with the two settings |
| Fakes | `FakeOpenSystem.DiffsOnly.cs` | builds `DiffMarksDto` |

## API contract change

```text
DiffMarksDto NEW  { Outside, OutsidePrimary, OutsideLessRemoved, OutsidePrimaryLessRemoved : bool }
CodeBoxDto / FlowNodeDto / SystemDto / ExternalSystemDto
  - IsOutsideDiffs, IsOutsidePrimaryDiffs   [REMOVED]
  + DiffMarks DiffMarksDto = default
CodeLineDto
  + IsWhollyRemoved bool = false
```

## Trade-offs

- ✅ One field per box; the rule for picking a mark lives next to the marks.
- ✅ A future Diffs setting adds to one value, not four DTOs.
- ⚠️ Changes fields that just shipped, and every desktop and Core test that sets them.

## Class diagram

```mermaid
classDiagram
  class DiffMarksDto { <<NEW>> +Outside +OutsidePrimary +OutsideLessRemoved +OutsidePrimaryLessRemoved +IsOutside(primarilyNodes, showRemoved) }
  class CodeBoxDto { +DiffMarks CHANGED }
  class CodeLineDto { +IsWhollyRemoved NEW }
  class MapLevelViewModel { -IsHiddenByDiffsOnly() CHANGED asks DiffMarks }
  CodeBoxDto --> DiffMarksDto
  CodeBoxDto ..> MapLevelViewModel
```

## Flow chart

```mermaid
flowchart TB
  subgraph Core
    F[DiffFocus: four kept sets]
    M[Mappers: DiffMarksDto + IsWhollyRemoved]
  end
  subgraph Desktop
    H[hide box if DiffMarks.IsOutside primarilyNodes, showRemoved]
  end
  F --> M --> H
```
