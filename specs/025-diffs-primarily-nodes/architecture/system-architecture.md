# System architecture: Diffs menu with Primarily Nodes

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DMenu[View → Diffs submenu: Show Only Diffs, Primarily Nodes, only while a plan is open CHANGED]
    DMap[SystemMapViewModel: IsPrimarilyNodes, in MapViewState NEW]
    DLevel[MapLevelViewModel: hides IsOutsidePrimaryDiffs boxes while IsPrimarilyNodes CHANGED]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    Dto[CodeBoxDto / FlowNodeDto / SystemDto / ExternalSystemDto + IsOutsidePrimaryDiffs NEW]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Focus[Planning/DiffFocus: works out both answers CHANGED]
    Mappers[CodeMapMapper / FlowMapper / SystemMapper set the second mark CHANGED]
  end
  Cli[VizArchitect.App.Cli unchanged]
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Mappers --> Focus
```

No new services, projects, data stores or test projects. Nothing is saved.

**Nuances**

- **One rule, two answers (D1).** `DiffFocus` works out, in one pass, two kept sets for each level:
  - **Show Only Diffs** (today's Diffs Only): diff boxes, both ends of a changed line joined to a
    diff box, and their holders.
  - **Primarily Nodes**: the same, except that a changed line from a diff box doesn't keep its
    unchanged **target**. It still keeps an unchanged **source** of a changed line into a diff box
    (request Q4). Holders are worked out from this smaller set, so a box kept only for holding an
    unchanged target goes too.

  Every box Core returns under a plan carries both marks: `IsOutsideDiffs` and
  `IsOutsidePrimaryDiffs`. In a method flow the two are always equal, since flow joins are never
  changed lines (request 4).
- **The desktop picks a mark.** While `IsDiffsOnly` is on, a level hides `IsOutsidePrimaryDiffs`
  boxes if `IsPrimarilyNodes` is on, and `IsOutsideDiffs` boxes otherwise. `shownByHand`, Show
  Hidden…, Show All Hidden, the empty-level hint and Show Connected Nodes work as they do today,
  using whichever mark is in force.
- **Primarily Nodes is a View setting.** It lives on `SystemMapViewModel` (one per window) next to
  `IsDiffsOnly`, and is set on every kept level and on each new one. It starts off. It's copied to a
  new window through `MapViewState`, and never saved. Unlike `IsDiffsOnly`, it isn't turned off when
  the plan closes, so it carries across plans (request Q6). Flipping it reloads the shown level
  (request Q5).
- **Menu.** The View menu's Diffs Only check item becomes a **Diffs** submenu, like Layout, visible
  only while a plan is open. Inside it: **Show Only Diffs** (today's toggle, renamed) and
  **Primarily Nodes** (a new check item). Inside the desktop, the feature keeps its `DiffsOnly`
  names (`IsDiffsOnly`, `ToggleDiffsOnlyCommand`), which match Core and the command-line app. Only
  the menu text changes.
- **Command-line app.** Unchanged (request Q7). It ignores the new DTO field, and its `--diffs-only`
  read still uses `IsOutsideDiffs`.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does Core tell the desktop which boxes Primarily Nodes hides? | [primarily-nodes-marks](decisions/primarily-nodes-marks/question.md) | Decided: A. Second mark |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking:

- Added a flow for Show Connected Nodes and Show Hidden… under Primarily Nodes, since they now
  depend on which mark is in force (C1).
- Added `FakeOpenSystem` scripting of the second mark, so the desktop tests keep faking Core.Api
  (C5).
- Added the Core module doc's `DiffFocus` paragraph to the doc changes (C4).
