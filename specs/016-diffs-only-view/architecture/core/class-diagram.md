# Class diagram: VizArchitect.Core / Core.Api

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    +Current SystemDto
    +CodeMapFor(CodeMapRequest) CodeMapDto CHANGED
    +MethodFlowFor(MethodFlowRequest) MethodFlowDto CHANGED
  }
  class CodeMapRequest { +DiffsOnly bool NEW }
  class MethodFlowRequest { +DiffsOnly bool NEW }
  class CodeBoxDto { +PlanStatus +IsOutsideDiffs NEW +HasLeftOutNeighbors NEW }
  class FlowNodeDto { +PlanStatus +IsOutsideDiffs NEW +HasLeftOutNeighbors NEW }
  class SystemDto { +IsOutsideDiffs NEW }
  class ExternalSystemDto { +IsOutsideDiffs NEW }

  class OpenSystemApi { +CodeMapFor() CHANGED +MethodFlowFor() CHANGED }
  class ReadSnapshot { +Shown +Index +Planned }
  class CodeMapBuilder { +Build() CodeMap }
  class MethodFlowBuilder { +Build() MethodFlowTree }
  class DiffFocus {
    <<NEW static>>
    +ForCodeMap(CodeMap) DiffFocusResult
    +ForFlow(MethodFlowTree, statusOf) DiffFocusResult
    +ForWorld(SoftwareSystem, PlannedSystem) DiffFocusResult
  }
  class DiffFocusResult {
    <<NEW record>>
    +Outside IReadOnlySet~string~
    +WithLeftOutNeighbors IReadOnlySet~string~
    +IsOutside(key) bool
  }
  class CodeMapMapper { +ToDto(map, focus, diffsOnly) CHANGED }
  class FlowMapper { +ToDto(tree, ..., focus, diffsOnly) CHANGED }
  class SystemMapper { +ToDto(system, planned, focus) CHANGED }
  class PlannedSystem { +StatusOf(PlanItemRef) PlanStatusSet }

  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> ReadSnapshot
  OpenSystemApi --> CodeMapBuilder
  OpenSystemApi --> MethodFlowBuilder
  OpenSystemApi --> DiffFocus
  SystemMapper --> DiffFocus
  DiffFocus --> DiffFocusResult
  DiffFocus ..> PlannedSystem : statuses
  OpenSystemApi --> CodeMapMapper
  OpenSystemApi --> FlowMapper
  CodeMapMapper ..> CodeBoxDto
  FlowMapper ..> FlowNodeDto
  SystemMapper ..> SystemDto
  SystemMapper ..> ExternalSystemDto
  IOpenSystem ..> CodeMapRequest
  IOpenSystem ..> MethodFlowRequest
```

- `DiffFocus` lives in `Planning/`, beside `PlannedSystem`. It's a pure function over what the
  builders already made: boxes with plan statuses, their children, and the lines. It reads
  nothing else.
- Keys are the boxes' own keys (`CodeBoxKey` text, flow `Path`, item IDs on the world level).
