# D1 option C: Core only leaves out

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Planning/DiffFocus.cs` [NEW], `OpenSystemApi` [CHANGED] | As in A, but only used to leave boxes out when asked. |
| Core.Api | `CodeMapRequest`, `MethodFlowRequest` [CHANGED] | `+ DiffsOnly bool = false` |
| Core.Api | `CodeBoxDto`, `FlowNodeDto` [CHANGED] | `+ HasLeftOutNeighbors bool = false` |
| Core.Api | world | A new world read, or `SystemDto` marks as in A. |
| Desktop | every level [CHANGED] | While Diffs Only is on, reads twice (whole and diffs only); hidden = whole minus diffs only. |
| CLI | as A | |

## API contract change

```text
CodeMapRequest / MethodFlowRequest + DiffsOnly bool = false
CodeBoxDto / FlowNodeDto + HasLeftOutNeighbors bool = false
```

## Trade-offs

- ✅ The rule stays in Core.
- ✅ The DTOs gain one field, not two.
- ⚠️ Doubles the desktop's slowest read on every level while Diffs Only is on (against "prefer the
  background for anything that grows with the system" and the map's speed).
- ⚠️ The desktop works out "hidden" by comparing two reads, a fiddly step that's easy to get wrong
  with expanded boxes.

## Class diagram

```mermaid
classDiagram
  class OpenSystemApi { +CodeMapFor(request) CHANGED }
  class DiffFocus { <<NEW>> }
  class CodeLevelViewModel { +Reload() CHANGED two reads }
  OpenSystemApi --> DiffFocus
  CodeLevelViewModel --> OpenSystemApi
```

## Flow chart (a desktop code level read)

```mermaid
flowchart LR
  subgraph Desktop
    Level[CodeLevelViewModel]
    Diff[hidden = whole − diffs only]
  end
  subgraph Core
    Whole[CodeMapFor DiffsOnly=false]
    Only[CodeMapFor DiffsOnly=true]
  end
  Level --> Whole --> Level
  Level --> Only --> Level
  Level --> Diff
```
