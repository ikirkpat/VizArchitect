# Option A: Two more marks

| Layer | File | Change |
|---|---|---|
| Core | `Planning/DiffFocus.cs` | `Focus` also works out the kept and primary kept sets without removed boxes and lines; `ForCodeMap` / `ForFlow` / `ForWorld` pass which boxes and lines are removed. |
| Core | `Planning/DiffFocusResult.cs` | + `OutsideLessRemoved`, `OutsidePrimaryLessRemoved` |
| Core | `CodeMaps/LineTally.cs`, `CodeMapLine.cs` | + `IsWhollyRemoved` on a line |
| Core | `ApiAdapters/CodeMapMapper.cs`, `FlowMapper.cs`, `SystemMapper.cs` | set the two new marks and the line flag |
| Core.Api | `CodeBoxDto`, `FlowNodeDto`, `SystemDto`, `ExternalSystemDto` | + `IsOutsideDiffsLessRemoved`, `IsOutsidePrimaryDiffsLessRemoved` (default `false`) |
| Core.Api | `CodeLineDto` | + `IsWhollyRemoved` (default `false`) |
| Desktop | `MapBoxViewModel`, `MapLineViewModel` | carry them |
| Desktop | `MapLevelViewModel` | picks one of four marks |
| Fakes | `FakeOpenSystem.DiffsOnly.cs` | + `OutsideDiffsLessRemoved…` sets, like the others |

## API contract change

```text
CodeBoxDto / FlowNodeDto / SystemDto / ExternalSystemDto
  + IsOutsideDiffsLessRemoved bool = false
  + IsOutsidePrimaryDiffsLessRemoved bool = false
CodeLineDto
  + IsWhollyRemoved bool = false
```

## Trade-offs

- ✅ Same shape as D1; nothing shipped changes.
- ✅ Each mark is a plain bool, easy to fake in tests.
- ⚠️ Four box DTOs carry four Diffs marks each, which is getting crowded.

## Class diagram

```mermaid
classDiagram
  class DiffFocusResult~TKey~ {
    +Outside
    +OutsidePrimary
    +OutsideLessRemoved NEW
    +OutsidePrimaryLessRemoved NEW
  }
  class CodeBoxDto { +IsOutsideDiffs +IsOutsidePrimaryDiffs +IsOutsideDiffsLessRemoved NEW +IsOutsidePrimaryDiffsLessRemoved NEW }
  class CodeLineDto { +PlanStatus +IsWhollyRemoved NEW }
  class MapLevelViewModel { -IsHiddenByDiffsOnly() CHANGED picks 1 of 4 }
  DiffFocusResult ..> CodeBoxDto
  CodeBoxDto ..> MapLevelViewModel
  CodeLineDto ..> MapLevelViewModel
```

## Flow chart

```mermaid
flowchart TB
  subgraph Core
    F[DiffFocus: four kept sets]
    M[Mappers: four marks + IsWhollyRemoved]
  end
  subgraph Desktop
    P{Primarily Nodes? Show Removed?}
    H[hide boxes with the mark in force]
  end
  F --> M --> P --> H
```
