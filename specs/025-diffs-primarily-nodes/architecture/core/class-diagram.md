# Class diagram: VizArchitect.Core and VizArchitect.Core.Api

```mermaid
classDiagram
  class DiffFocus {
    <<static>>
    +ForCodeMap(map) CHANGED  passes removed boxes, wholly removed lines
    +ForFlow(tree, statusOf) CHANGED  passes removed steps
    +ForWorld(system, planned) CHANGED  passes removed external systems and links
    -Focus() CHANGED  four kept sets in one pass
  }
  class DiffFocusResult~TKey~ {
    +Outside
    +OutsidePrimary
    +OutsideLessRemoved NEW
    +OutsidePrimaryLessRemoved NEW
    +WithLeftOutNeighbors
    +MarksOf(key) NEW
  }
  class LineTally { +ToLine() CHANGED  sets IsWhollyRemoved }
  class CodeMapLine { +PlanStatus +IsWhollyRemoved NEW }
  class CodeMapMapper { CHANGED builds DiffMarks; maps IsWhollyRemoved }
  class FlowMapper { CHANGED builds DiffMarks }
  class SystemMapper { CHANGED builds DiffMarks on the world }
  class OpenSystemApi { +CodeMapFor() +MethodFlowFor() +Current }
  class DiffMarksDto {
    <<NEW readonly record struct>>
    +Outside
    +OutsidePrimary
    +OutsideLessRemoved
    +OutsidePrimaryLessRemoved
    +IsOutside(primarilyNodes, showRemoved)
  }
  class CodeBoxDto { +DiffMarks CHANGED  replaces IsOutsideDiffs, IsOutsidePrimaryDiffs }
  class FlowNodeDto { +DiffMarks CHANGED }
  class SystemDto { +DiffMarks CHANGED }
  class ExternalSystemDto { +DiffMarks CHANGED }
  class CodeLineDto { +PlanStatus +IsWhollyRemoved NEW }
  class PlannedSystem { +StatusOf(place) }

  OpenSystemApi --> DiffFocus
  OpenSystemApi --> CodeMapMapper
  OpenSystemApi --> FlowMapper
  OpenSystemApi --> SystemMapper
  SystemMapper --> DiffFocus
  DiffFocus --> DiffFocusResult
  DiffFocus ..> PlannedSystem : plan statuses
  DiffFocus ..> CodeMapLine
  LineTally ..> CodeMapLine
  CodeMapMapper ..> CodeBoxDto
  CodeMapMapper ..> CodeLineDto
  FlowMapper ..> FlowNodeDto
  SystemMapper ..> SystemDto
  SystemMapper ..> ExternalSystemDto
  CodeBoxDto --> DiffMarksDto
  FlowNodeDto --> DiffMarksDto
  SystemDto --> DiffMarksDto
  ExternalSystemDto --> DiffMarksDto
```

- **`Focus` rule.** Kept: diffs, plus both ends of a changed line with a diff end, plus holders.
  Kept primary: diffs, plus the **source** of a changed line whose target is a diff, plus holders.
  The two "less removed" sets run the same rules with removed boxes taken out of the diffs, and
  with wholly removed lines and lines touching a removed box taken out of the changed lines.
- **Removed.** A box or step is removed when its `PlanStatusSet` has `Removed` (which already
  covers everything inside a removed item). A code line is wholly removed when every one of its
  links' statuses, and its saved link's, has `Removed`. A world link is removed by its own status.
- `WithLeftOutNeighbors` stays based on today's set. Only the command-line read uses it, and that
  read doesn't change.
- **Fakes:** `FakeOpenSystem` (in `VizArchitect.App.Fakes`) keeps its `OutsideDiffs…` and
  `OutsidePrimaryDiffs…` sets and gains `OutsideDiffsLessRemoved…` and
  `OutsidePrimaryDiffsLessRemoved…` sets (code boxes, flow paths, systems), building `DiffMarks`
  from all four, plus `WhollyRemovedLines` to set `IsWhollyRemoved`.
