# Class diagram: VizArchitect.Core and VizArchitect.Core.Api

```mermaid
classDiagram
  class IOpenSystem { <<interface>> +CodeMapFor(CodeMapRequest) CodeMapDto }
  class CodeMapRequest { +Expanded +Collapsed +OpenDiffs NEW }
  class DiffOpeningRequest { <<NEW>> +StartingBoxes }
  class CodeMapDto { +Boxes +Lines +Path +OpenedDiffs NEW }
  class OpenSystemApi { +CodeMapFor() CHANGED  runs DiffOpening for OpenDiffs }
  class CodeMapMapper { +ToQuery() +ToDto() CHANGED  maps OpenedDiffs }
  class DiffOpening {
    <<NEW, Planning>>
    +Open(shown, index, query, planned, starting) DiffOpeningResult
    -ClosedDiffBoxes(map, reached)
  }
  class DiffOpeningResult { <<NEW>> +Map +Opened }
  class ConnectionTrace {
    <<NEW, CodeMaps>>
    +From(shown, index, starting, grouping) ReachedItems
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
- **`ConnectionTrace.From`** starts from each starting box's item and the nodes inside it (in the
  request's grouping; a build unit's box starts from the build unit and all its nodes). It walks
  breadth first: from a node, every code link at it (`CodeIndex.LinksAt`, either end) reaches the
  node at the other end; from a build unit, every link between build units in `AllLinks()` (saved
  links and source references) reaches the other build unit. Read only; it doesn't read the disk.
- **`ReachedItems.Holds(box)`**: a node box holds it when the box's node is reached or is an
  ancestor of a reached node (`CodeIndex.AncestorsOf`, in the grouping); a build unit's or
  package's box when it's reached or owns a reached node; a component's context box or a package
  group's box when it holds a reached build unit or package, or one owning a reached node.
- **Domain concepts:** plan, plan change (`PlanStatusSet`), diff node (`DiffFocus.IsDiff`),
  integration (`Integration`, found in code or saved), build unit, external package, namespace,
  code folder, code file, type, member (`CodeMapBox`, `CodeNode`), component (its context box).
- **Fakes:** no change. `FakeOpenSystem.AnswerCodeMap` already gets the request, so tests answer
  an `OpenDiffs` read with `OpenedDiffs`, and `CodeMapRequests` already keeps every request.
