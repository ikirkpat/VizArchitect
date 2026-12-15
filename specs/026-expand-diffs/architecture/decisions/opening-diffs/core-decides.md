# Option B: Core decides from the desktop's hiding

| Layer | File | Change |
|---|---|---|
| Core.Api | `DiffOpeningRequest.cs` NEW | the level's `CodeMapRequest`, starting boxes, Hide's list as `CodeBoxRef`s, `IsDiffsOnly`, `IsPrimarilyNodes`, `IsShowingRemoved`, boxes brought back by hand (two sets) |
| Core.Api | `IOpenSystem.cs` | + `DiffBoxesToOpen(DiffOpeningRequest) : IReadOnlyList<CodeBoxRef>` |
| Core | `CodeMaps/ConnectionTrace.cs` NEW | as in A |
| Core | `Planning/DiffOpening.cs` NEW | as in A, plus the desktop's hiding rules: Hide's list, `DiffMarks.IsOutside`, removed, each minus brought back |
| Desktop | `HiddenBoxViewModel.cs` | + the hidden box's `CodeBoxRef`, so Hide's list can be sent |
| Desktop | `MapLevelViewModel.cs` | builds the request from its hiding state, adds the answer to the open list, reloads, fits |
| Fakes | `FakeOpenSystem` | scripted `DiffBoxesToOpen` answers |

## API contract change

```text
DiffOpeningRequest NEW  sealed record(
  Map CodeMapRequest, StartingBoxes IReadOnlyList<CodeBoxRef>,
  Hidden IReadOnlyList<CodeBoxRef>, IsDiffsOnly bool, IsPrimarilyNodes bool, IsShowingRemoved bool,
  ShownByHand IReadOnlyList<CodeBoxRef>, ShownRemovedByHand IReadOnlyList<CodeBoxRef>)
IOpenSystem  + DiffBoxesToOpen(DiffOpeningRequest) : IReadOnlyList<CodeBoxRef>
             throws DomainRuleException with no plan open
```

## Trade-offs

- ✅ Core owns the whole rule; the command-line app could use it later.
- ✅ The desktop only adds the answer and reloads once.
- ⚠️ A second copy of the level's hiding rules, in Core, which must stay in step with the desktop's.
- ⚠️ Hide's list and both brought-back sets must carry `CodeBoxRef`s, and every place that adds to
  them changes.
- ⚠️ Screen state (what the user hid) crosses into Core.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem { +DiffBoxesToOpen() NEW }
  class DiffOpeningRequest { <<NEW>> +Map +StartingBoxes +Hidden +IsDiffsOnly +IsPrimarilyNodes +IsShowingRemoved +ShownByHand +ShownRemovedByHand }
  class DiffOpening { <<NEW>> +Open() with hiding rules }
  class ConnectionTrace { <<NEW>> }
  class HiddenBoxViewModel { +Ref NEW }
  class MapLevelViewModel { +ExpandDiffsCommand NEW +ExpandDiffsFromHereCommand NEW }
  IOpenSystem ..> DiffOpeningRequest
  DiffOpening --> ConnectionTrace
  MapLevelViewModel --> IOpenSystem
  MapLevelViewModel --> HiddenBoxViewModel
```

## Flow chart

```mermaid
flowchart TB
  User([Architect]) --> Act[Expand Diffs / From Here]
  subgraph Desktop
    Act --> Req[request + whole hiding state]
    Add[add refs to the open list] --> Reload[reload] --> Fit[FitToView]
  end
  subgraph Core
    Read[DiffBoxesToOpen] --> Trace[ConnectionTrace] --> Loop[DiffOpening with hiding rules]
  end
  Req --> Read
  Loop --> Add
```
