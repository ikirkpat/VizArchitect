# System architecture: Diffs menu with Primarily Nodes and Show Removed

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DMenu[View → Diffs submenu: Show Only Diffs, Primarily Nodes, Show Removed, only while a plan is open CHANGED]
    DMap[SystemMapViewModel: IsPrimarilyNodes, IsShowingRemoved NEW, in MapViewState]
    DLevel[MapLevelViewModel: picks a DiffMarks answer; hides removed boxes and wholly removed lines while Show Removed is off CHANGED]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    Dto[CodeBoxDto / FlowNodeDto / SystemDto / ExternalSystemDto: DiffMarks replaces the two marks CHANGED]
    Marks[DiffMarksDto: four answers NEW]
    Line[CodeLineDto + IsWhollyRemoved NEW]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Focus[Planning/DiffFocus: four kept sets in one pass CHANGED]
    Tally[CodeMaps/LineTally: wholly removed lines CHANGED]
    Mappers[CodeMapMapper / FlowMapper / SystemMapper build DiffMarks CHANGED]
  end
  Cli[VizArchitect.App.Cli unchanged]
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Mappers --> Focus
  Mappers --> Tally
```

No new services, projects, data stores or test projects. Nothing is saved.

**Nuances**

- **One rule, four answers (D1, D2).** `DiffFocus` works out, in one pass, four kept sets for each
  level:

  | | Show Removed on | Show Removed off |
  |---|---|---|
  | **Primarily Nodes off** | today's Show Only Diffs | same, without removed boxes and lines |
  | **Primarily Nodes on** | the primary set (no unchanged targets) | same, without removed boxes and lines |

  "Without removed" means a removed box doesn't count as a diff, and a line that is wholly removed
  or touches a removed box doesn't count as a changed line. So an unchanged box joined to a diff
  only by removed lines goes (request 5.3). A box that is changed only because it holds a removed
  item is still "modified", so it's still a diff and stays (Q10). Holders are worked out from each
  set, as today.
- **`DiffMarksDto` (D2).** One small value on every box Core returns under a plan, holding the four
  answers, with `IsOutside(primarilyNodes, showRemoved)` to pick one. It replaces
  `IsOutsideDiffs` and `IsOutsidePrimaryDiffs`. In a method flow the Primarily Nodes answers equal
  the plain ones, since flow joins are never changed lines (request 4).
- **Wholly removed lines.** A code line's `PlanStatus` says "removed" when every *changed* link is
  removed, even with unchanged links in it. Show Removed hides a line only when *every* link is
  removed (Q9), so `CodeLineDto` gets `IsWhollyRemoved`, set by `LineTally`. Line colors don't
  change. Hand-made lines on the world and System levels are one link each, so their `PlanStatus`
  is enough.
- **The desktop hides what's removed.** While Show Removed is off, a level hides every box whose
  `PlanStatus` has Removed (Core already marks everything inside a removed item removed) and every
  wholly removed line, with or without Show Only Diffs (Q8). This is a plain status check, not the
  Show Only Diffs rule, so it stays in the level.
- **Brought back by hand.** A level keeps a second set, `shownRemovedByHand`, next to
  `shownByHand`. Show Hidden… and Show Connected Nodes put a box hidden by Show Removed into it,
  and the lines to it come back too (Q11). Turning Show Removed on clears only that set. Show All
  Hidden turns Show Removed on everywhere, as it turns Show Only Diffs off (Q14).
- **View settings.** `IsPrimarilyNodes` (starts off) and `IsShowingRemoved` (starts on) live on
  `SystemMapViewModel` (one per window), are set on every kept level and on each new one, are
  copied to a new window through `MapViewState`, are kept across plans and are never saved
  (Q6, Q12). Flipping either reloads the shown level.
- **Menu.** The Diffs submenu holds **Show Only Diffs**, **Primarily Nodes** and **Show Removed**.
  Inside the desktop, the feature keeps its `DiffsOnly` names, which match Core and the
  command-line app.
- **Command-line app.** Unchanged (Q7, Q13). Its `--diffs-only` read still uses today's kept set
  through `CodeMapRequest.DiffsOnly`, and never read the box marks.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does Core tell the desktop which boxes Primarily Nodes hides? | [primarily-nodes-marks](decisions/primarily-nodes-marks/question.md) | Decided: A. Second mark |
| D2 | How does Core tell the desktop what Show Only Diffs keeps while Show Removed is off? | [show-removed-marks](decisions/show-removed-marks/question.md) | Decided: B. One marks value |

D2 folds D1's two marks into `DiffMarksDto`. D1's choice (Core sends every answer, the desktop
picks) still holds.

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking:

- First run: added a flow for Show Connected Nodes and Show Hidden… under Primarily Nodes (C1);
  added `FakeOpenSystem` scripting of the second mark (C5); added the Core module doc's `DiffFocus`
  paragraph to the doc changes (C4).
- Second run (Show Removed): added a Show Removed flow, and Show Removed to the Show Connected Nodes
  and Diffs menu flows (C1). Added `LevelViewState.ShownRemovedByHand`, so a new window keeps what
  was brought back (C5). Added the Core.Api read-flags and fakes entries for `DiffMarksDto` and
  `IsWhollyRemoved` to the doc changes (C4). Corrected D2's write-up: the command-line app never
  read the box marks.
