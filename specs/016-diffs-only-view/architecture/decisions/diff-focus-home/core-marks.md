# D1 option A: Core marks, and leaves out on request

## Changes

| Layer | File | Change |
|---|---|---|
| Core (Planning) | `Planning/DiffFocus.cs` [NEW] | Pure rule: from boxes (with plan statuses), lines and holders, the keys outside the diffs, and, of the rest, those with an outside neighbor. One entry for a code map, one for a flow tree, one for the world. |
| Core (ApiAdapters) | `OpenSystemApi.CodeMapFor`, `MethodFlowFor` [CHANGED] | Run `DiffFocus` when a plan is open; with `DiffsOnly`, refuse with no plan, else drop outside boxes and their lines. |
| Core (ApiAdapters) | `CodeMapMapper`, `FlowMapper`, `SystemMapper` [CHANGED] | Set `IsOutsideDiffs` / `HasLeftOutNeighbors` on the DTOs. |
| Core.Api | `CodeMapRequest`, `MethodFlowRequest` [CHANGED] | `+ DiffsOnly bool = false` |
| Core.Api | `CodeBoxDto`, `FlowNodeDto` [CHANGED] | `+ IsOutsideDiffs bool = false`, `+ HasLeftOutNeighbors bool = false` |
| Core.Api | `SystemDto`, `ExternalSystemDto` [CHANGED] | `+ IsOutsideDiffs bool = false` (the world level) |
| Desktop | `MapBoxViewModel`, the five levels [CHANGED] | Carry the mark; System and component levels take it from the `CodeMapFor` box with the same key. |
| CLI | `MapCommands`, `FlowCommands`, `BoxOutput`, `FlowNodeOutput` [CHANGED] | `--diffs-only` → `DiffsOnly`; print `hasLeftOutNeighbors`. |

## API contract change

```text
CodeMapRequest   + DiffsOnly bool = false
MethodFlowRequest + DiffsOnly bool = false
CodeBoxDto       + IsOutsideDiffs bool = false, + HasLeftOutNeighbors bool = false
FlowNodeDto      + IsOutsideDiffs bool = false, + HasLeftOutNeighbors bool = false
SystemDto        + IsOutsideDiffs bool = false
ExternalSystemDto + IsOutsideDiffs bool = false
CodeMapFor / MethodFlowFor throws DomainRuleException + "Diffs only needs an open plan."
```

## Trade-offs

- ✅ Follows both apps' conventions: Core decides which nodes show.
- ✅ One rule, unit tested once in `VizArchitect.Core.Tests`.
- ✅ No extra read for the desktop; marks follow every `Changed` for free (request 4.3).
- ⚠️ Touches Core, Core.Api, both apps and the fakes.
- ⚠️ The world level's marks ride on `SystemDto` / `ExternalSystemDto`, since that level has no
  map read of its own.

## Class diagram

```mermaid
classDiagram
  class DiffFocus { <<NEW>> +ForCodeMap(map) +ForFlow(tree, statuses) +ForWorld(system) }
  class DiffFocusResult { <<NEW>> +Outside set +WithLeftOutNeighbors set }
  class OpenSystemApi { +CodeMapFor(request) CHANGED +MethodFlowFor(request) CHANGED }
  class CodeMapRequest { +DiffsOnly NEW }
  class CodeBoxDto { +IsOutsideDiffs NEW +HasLeftOutNeighbors NEW }
  OpenSystemApi --> DiffFocus
  DiffFocus --> DiffFocusResult
  OpenSystemApi ..> CodeMapRequest
  OpenSystemApi ..> CodeBoxDto
```

## Flow chart (a code level read)

```mermaid
flowchart LR
  subgraph App
    Caller[Desktop level / CLI map show]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor request]
  end
  subgraph Core
    Build[CodeMapBuilder.Build]
    Focus[DiffFocus.ForCodeMap]
    Drop{DiffsOnly?}
    Map[CodeMapMapper.ToDto + marks]
  end
  Caller --> Read --> Build --> Focus --> Drop
  Drop -- no --> Map
  Drop -- yes --> Leave[drop outside boxes and their lines] --> Map
  Map --> Caller
```
