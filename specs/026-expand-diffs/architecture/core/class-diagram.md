# Class diagram: VizArchitect.Core and VizArchitect.Core.Api

```mermaid
classDiagram
  class IOpenSystem { <<interface>> +CodeMapFor(CodeMapRequest) CodeMapDto }
  class CodeMapRequest { +Expanded +Collapsed +OpenDiffs NEW }
  class DiffOpeningRequest { <<NEW>> +StartingBoxes }
  class CodeMapDto { +Boxes +Lines +Path +OpenedDiffs NEW }
  class OpenSystemApi { +CodeMapFor() CHANGED  runs DiffOpening for OpenDiffs }
  class CodeMapMapper { +ToQuery() +ToDto() CHANGED  maps OpenedDiffs, CallStack NEW }
  class DiffOpening {
    <<NEW, Planning>>
    +Open(shown, index, query, planned, starting) DiffOpeningResult
    -ClosedDiffBoxes(map, reached)
    -IsDiffItem(item) NEW  isDiff for the trace
    -CallStackOf(map, reached) NEW  boxes holding a reached item
  }
  class DiffOpeningResult { <<NEW>> +Map +Opened +CallStack NEW }
  class ConnectionTrace {
    <<NEW, CodeMaps>>
    +From(shown, index, starting, grouping, isDiff) ReachedItems CHANGED
    -Branch(starts, step, isDiff) NEW  one way, cut after the last diff
  }
  class ReachedItems { <<NEW>> +Holds(CodeMapBox) }
  class CodeIndex { +LinksAt(CodeBoxKey) NEW  code links with this node at either end }
  class CodeMapBuilder { +Build() unchanged }
  class DiffFocus { +IsDiff(status) CHANGED  made shared with DiffOpening }
  class PlannedSystem { +StatusOf() }
  class SoftwareSystem { +AllLinks() }

  IOpenSystem <|.. OpenSystemApi
  IOpenSystem ..> CodeMapRequest
  IOpenSystem ..> CodeMapDto
  CodeMapRequest --> DiffOpeningRequest
  OpenSystemApi --> CodeMapMapper
  OpenSystemApi --> DiffOpening
  DiffOpening --> CodeMapBuilder
  DiffOpening --> ConnectionTrace
  DiffOpening --> DiffFocus
  DiffOpening --> PlannedSystem
  DiffOpening --> CodeIndex
  DiffOpening --> DiffOpeningResult
  ConnectionTrace --> CodeIndex
  ConnectionTrace --> SoftwareSystem
  ConnectionTrace --> ReachedItems
  CodeMapBuilder --> PlannedSystem
```

- **`DiffOpening.Open`** builds the map from the query. It collects every box, at any depth, that
  isn't expanded, `CanExpand`, has a diff plan status (`DiffFocus.IsDiff`: any status but unchanged,
  flagged included) and, with starting boxes, `ReachedItems.Holds` it. It adds them to the query's
  `Expanded` (and takes them out of `Collapsed`), builds again, and repeats until none is found.
  Each round opens one more layer, so it ends after as many rounds as the deepest diff. It returns
  the last map and every box it opened. `OpenSystemApi` then runs `DiffFocus` and the mapper on
  that map as today, so marks and lines match the opened boxes.
- **`ConnectionTrace.From`** [CHANGED after Q17–Q20] starts from each starting box's item and the
  nodes inside it (in the request's grouping; a build unit's box starts from the build unit and all
  its nodes). These always count. Then it runs `Branch` twice, down and up:
  1. **Walk:** breadth first from the starts, one way only. Down, a node reaches the target node of
     each code link it is the source of (`CodeIndex.LinksAt`, then the link's ends), and a build
     unit the target of each link between build units it is the source of (`AllLinks()`). Up is
     the same from target to source. This is everything on a branch.
  2. **Cut:** of what the walk reached, keep the diff items (`isDiff`), then walk back the other
     way, only through items the walk reached, keeping each one met. What's kept is every item
     with a diff at or past it on its branch.
  The reached items are the starts plus both kept sets. Read only; it doesn't read the disk.
- **`DiffOpening.IsDiffItem(item)`** [NEW]: `DiffFocus.IsDiff(planned.StatusOf(ref))`, where the
  ref is `PlanItemRef.ForCode` (the node's kind from `CodeIndex.NodeOf`) for a node, and
  `PlanItemRef.ForBuildUnit` for a build unit. Passed to the trace as `isDiff`.
- **`DiffOpening.CallStackOf(map, reached)`** [NEW after Q21–Q23]: every box of the last map, at
  any depth, that `ReachedItems.Holds`, outermost first. `Open` returns it as
  `DiffOpeningResult.CallStack` (empty with no starting boxes), and `OpenSystemApi` passes it to the
  mapper as `CodeMapDto.CallStack`, next to `OpenedDiffs`. The trace is unchanged: the reached
  items are already every item on a kept branch, plus the starting boxes' own items and contents
  (Q6), so the boxes holding them are the call stack the desktop brings back. A box the View
  toggles leave off isn't on the map, so it never comes back (Q23).
- **`ReachedItems.Holds(box)`**: a node box holds it when the box's node is reached or is an
  ancestor of a reached node (`CodeIndex.AncestorsOf`, in the grouping); a build unit's or
  package's box when it's reached or owns a reached node; a component's context box or a package
  group's box when it holds a reached build unit or package, or one owning a reached node.
- **Domain concepts:** plan, plan change (`PlanStatusSet`), diff node (`DiffFocus.IsDiff`),
  integration (`Integration`, found in code or saved), build unit, external package, namespace,
  code folder, code file, type, member (`CodeMapBox`, `CodeNode`), component (its context box).
- **Fakes:** no change. `FakeOpenSystem.AnswerCodeMap` already gets the request, so tests answer
  an `OpenDiffs` read with `OpenedDiffs`, and `CodeMapRequests` already keeps every request.
