# Class diagram: VizArchitect.Core and VizArchitect.Core.Api

```mermaid
classDiagram
  class DiffFocus {
    <<static>>
    +ForCodeMap(map)
    +ForFlow(tree, statusOf)
    +ForWorld(system, planned)
    -Focus() CHANGED  two kept sets in one pass
  }
  class DiffFocusResult~TKey~ {
    +Outside
    +OutsidePrimary NEW
    +WithLeftOutNeighbors
    +IsOutside(key)
    +IsOutsidePrimary(key) NEW
    +HasLeftOutNeighbors(key)
  }
  class CodeMapMapper { CHANGED sets IsOutsidePrimaryDiffs }
  class FlowMapper { CHANGED sets IsOutsidePrimaryDiffs }
  class SystemMapper { CHANGED sets IsOutsidePrimaryDiffs on the world }
  class OpenSystemApi { +CodeMapFor() +MethodFlowFor() +Current }
  class CodeBoxDto { +IsOutsideDiffs +IsOutsidePrimaryDiffs NEW }
  class FlowNodeDto { +IsOutsideDiffs +IsOutsidePrimaryDiffs NEW }
  class SystemDto { +IsOutsideDiffs +IsOutsidePrimaryDiffs NEW }
  class ExternalSystemDto { +IsOutsideDiffs +IsOutsidePrimaryDiffs NEW }
  class PlannedSystem { +StatusOf(place) }

  OpenSystemApi --> DiffFocus
  OpenSystemApi --> CodeMapMapper
  OpenSystemApi --> FlowMapper
  OpenSystemApi --> SystemMapper
  SystemMapper --> DiffFocus
  DiffFocus --> DiffFocusResult
  DiffFocus ..> PlannedSystem : plan statuses
  CodeMapMapper ..> CodeBoxDto
  FlowMapper ..> FlowNodeDto
  SystemMapper ..> SystemDto
  SystemMapper ..> ExternalSystemDto
```

- **`Focus` rule.** Kept (today): diffs, plus both ends of a changed line with a diff end, plus
  holders. Kept primary: diffs, plus the **source** of a changed line whose target is a diff, plus
  holders of that set. A changed line from a diff to an unchanged target adds nothing.
- `WithLeftOutNeighbors` stays based on today's set. Only the command-line read uses it, and that
  read doesn't change.
- **Fakes:** `FakeOpenSystem` (in `VizArchitect.App.Fakes`) gains `OutsidePrimaryDiffs` and
  `OutsidePrimaryDiffsFlowPaths`, like `OutsideDiffs` and `OutsideDiffsFlowPaths`, and sets
  `IsOutsidePrimaryDiffs` from them.
