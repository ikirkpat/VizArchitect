# Option C: Desktop opens level by level

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | + `BoxesHoldingReached(CodeMapRequest, starting) : IReadOnlyList<CodeBoxRef>` (From Here only) |
| Core | `CodeMaps/ConnectionTrace.cs` NEW | as in A; the answer adds every box holding a reached item |
| Desktop | `MapLevelViewModel.cs` | loop: open every shown, closed diff box with contents (and, for From Here, in the answer), reload, repeat until nothing new opens; then close the ones that show nothing inside; reload; fit |
| Fakes | `FakeOpenSystem` | scripted `BoxesHoldingReached` answers |

## API contract change

```text
IOpenSystem  + BoxesHoldingReached(CodeMapRequest map, IReadOnlyList<CodeBoxRef> starting) : IReadOnlyList<CodeBoxRef>
             (Expand Diffs itself needs no change)
```

## Trade-offs

- ✅ Expand Diffs needs no Core change; the desktop uses only what it has today.
- ✅ Hiding stays wholly on the desktop.
- ⚠️ One full read and redraw per depth (namespaces nest, so often 5–8), each with the map busy.
- ⚠️ The desktop works out "opens at every depth" itself, a map rule the conventions give to Core.
- ⚠️ "Holds something reached" needs the grouping and the context boxes Core already works out,
  so the answer depends on the level's request anyway.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem { +BoxesHoldingReached() NEW }
  class ConnectionTrace { <<NEW>> }
  class MapLevelViewModel { +ExpandDiffsCommand NEW +ExpandDiffsFromHereCommand NEW -OpenDiffRound() NEW }
  IOpenSystem ..> ConnectionTrace
  MapLevelViewModel --> IOpenSystem
```

## Flow chart

```mermaid
flowchart TB
  User([Architect]) --> Act[Expand Diffs / From Here]
  subgraph Desktop
    Act --> Reach{From Here?}
    Round[open shown closed diff boxes with contents]
    Reload[reload]
    More{opened any?}
    Trim[close boxes showing nothing inside, reload]
    Fit[FitToView]
  end
  subgraph Core
    Holding[BoxesHoldingReached]
    Read[CodeMapFor]
  end
  Reach -- yes --> Holding --> Round
  Reach -- no --> Round
  Round --> Reload --> Read --> More
  More -- yes --> Round
  More -- no --> Trim --> Fit
```
