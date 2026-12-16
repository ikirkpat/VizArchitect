# System architecture: two links between the same two boxes, one each way, are drawn as two lines (bug 004)

```mermaid
flowchart LR
  User([User]) --> Desktop
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    MC[Map/MapCanvas.Links: DrawnLines, AddSideBySide CHANGED]
    LG[Map/LinkGeometry.SideBySide NEW]
    SB[Map/SideBySideLine NEW]
    LA[Map/MapCanvas.Links: LineAt unchanged]
  end
  subgraph Api[VizArchitect.Core.Api unchanged]
    Lines[level lines: source, target, label]
  end
  subgraph Core[VizArchitect.Core unchanged]
  end
  Desktop --> Api
  Api -. implemented by .-> Core
  MC --> LG --> SB
  LA --> MC
```

Only the desktop app's map drawing changes. No Core, API, storage or command-line change: the
command-line app draws no lines, and the level's lines already come through with their source and
target.

**Nuances**

- **One "sideways" per pair.** The pair of boxes gets one fixed order, the same ordinal order
  `PairKeyOf` already sorts by. A line whose source is the pair's second box "runs back". For it,
  `LinkGeometry.SideBySide` flips the side offset (so it's measured along the pair's sideways
  direction, not the line's own) and measures its label share from the pair's first box (label
  index `count - 1 - index`). Lines that all run the pair's way come out exactly as today.
- **One call, both fixes.** `SideBySide(from, to, index, count, runsBack)` returns the line's
  ends and label spot together (`SideBySideLine`), so the canvas can't flip one and forget the
  other. It's built on the existing `SideOffset`, `LineEnds` and `LabelSpot`, which stay as they
  are.
- **Picking follows.** Lines in a pair are now `LineSpacing` (14) apart, more than twice
  `LineHitTolerance` (6), so `LineAt` reaches each one. No change there.
- **Every level.** The fix is in the drawing every level shares, so it covers the world view,
  component levels and code levels at once (request OQ1).

## Actions and their flows

| Request action | Flow |
|---|---|
| 1, 1.1, 1.2 See links both ways | [desktop/flows/see-links-both-ways.md](desktop/flows/see-links-both-ways.md) |
| 2 Pick a link | [desktop/flows/pick-a-link.md](desktop/flows/pick-a-link.md) |
| 3 Act on a picked link | Unchanged: the line's menu, breakdown, remove and comment work on the picked line as today. |

## Decisions

None. The only valid place for the fix is `LinkGeometry`, which the desktop component docs keep
apart from the canvas so line layout can be unit tested; the look (side by side, as same-way lines
already are) is fixed by the request.

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: action 3 doesn't change, so it points at today's behavior instead of a new
flow (C1). No endpoint (no `IOpenSystem` member) changes, so there's no API contract (C3). Added the
`LinkGeometry` entry change in the desktop component docs (C4).
