# Option A: Core opens, desktop drops

| Layer | File | Change |
|---|---|---|
| Core.Api | `DiffOpeningRequest.cs` NEW | `sealed record(StartingBoxes)`: empty for every diff box, else the starting boxes |
| Core.Api | `CodeMapRequest.cs` | + `OpenDiffs DiffOpeningRequest? = null` (needs an open plan) |
| Core.Api | `CodeMapDto.cs` | + `OpenedDiffs IReadOnlyList<CodeBoxRef>? = null`: the boxes the read opened |
| Core | `CodeMaps/ConnectionTrace.cs` NEW | items reached from the starting boxes through links |
| Core | `Planning/DiffOpening.cs` NEW | builds the map, opens closed diff boxes with contents (that hold a reached item), rebuilds until none is left |
| Core | `ApiAdapters/OpenSystemApi.cs`, `CodeMapMapper.cs` | run `DiffOpening` for an `OpenDiffs` read; map `OpenedDiffs` |
| Desktop | `ViewModels/DiffOpenings.cs` NEW | which opened boxes to keep: shown, inside kept boxes, with a shown box inside |
| Desktop | `MapLevelViewModel.cs` | `ExpandDiffs`, `ExpandDiffsFromHere` commands; keep, read again if needed, fit |
| Desktop | `ComponentLevelViewModel.cs`, `CodeLevelViewModel.cs` | give their request and turn a map into boxes, shared by reload and the new commands |
| Fakes | `FakeOpenSystem` | answers `OpenDiffs` reads (`AnswerCodeMap`), records them |

## API contract change

```text
DiffOpeningRequest NEW  sealed record(StartingBoxes IReadOnlyList<CodeBoxRef>)   empty = every diff box
CodeMapRequest   + OpenDiffs DiffOpeningRequest? = null
CodeMapDto       + OpenedDiffs IReadOnlyList<CodeBoxRef>? = null   (null unless OpenDiffs was asked)
CodeMapFor       DomainRuleException also for OpenDiffs with no plan open
```

## Trade-offs

- ✅ Each side keeps its own half: Core the tree, diffs, links and view toggles; the desktop
  its hiding rules, used through the same code as every reload.
- ✅ Opens exactly what opening by hand would show, since Core opens with `CodeMapBuilder`.
- ✅ One read, plus one only when the desktop drops something.
- ⚠️ Core opens boxes the desktop then drops, so the first read can do more than needed.
- ⚠️ `CodeMapFor` grows a second kind of flag (it opens boxes, not just leaves some out).

## Class diagram

```mermaid
classDiagram
  class CodeMapRequest { +OpenDiffs NEW }
  class DiffOpeningRequest { <<NEW>> +StartingBoxes }
  class CodeMapDto { +OpenedDiffs NEW }
  class DiffOpening { <<NEW>> +Open(shown, index, query, planned, starting) }
  class ConnectionTrace { <<NEW>> +ReachedFrom(starting) }
  class DiffOpenings { <<NEW>> +KeptOf(boxes, opened, isHidden) }
  class MapLevelViewModel { +ExpandDiffsCommand NEW +ExpandDiffsFromHereCommand NEW }
  CodeMapRequest --> DiffOpeningRequest
  DiffOpening --> ConnectionTrace
  MapLevelViewModel --> DiffOpenings
  MapLevelViewModel ..> CodeMapRequest
  MapLevelViewModel ..> CodeMapDto
```

## Flow chart

```mermaid
flowchart TB
  User([Architect]) --> Act[Expand Diffs / Expand Diffs From Here]
  subgraph Desktop
    Act --> Req[level request + OpenDiffs]
    Keep[DiffOpenings.KeptOf with the level's hiding]
    Open[add kept to the open list]
    Again{dropped any?}
    Reload[normal reload]
    Apply[apply the read]
    Fit[FitToView]
  end
  subgraph Core
    Read[CodeMapFor]
    Trace[ConnectionTrace]
    Loop[DiffOpening: build, open diff boxes, rebuild]
  end
  Req --> Read --> Trace --> Loop --> Keep --> Open --> Again
  Again -- yes --> Reload --> Fit
  Again -- no --> Apply --> Fit
```
