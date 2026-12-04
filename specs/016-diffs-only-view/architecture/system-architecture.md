# System architecture: Diffs Only view

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DMenu[View → Diffs Only check item, only while a plan is open NEW]
    DMap[SystemMapViewModel: IsDiffsOnly, off when the plan closes NEW]
    DLevel[MapLevelViewModel: hides Core-marked boxes, shownByHand, Show Connected Nodes NEW]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    CMap[map show --diffs-only, flow show --diffs-only NEW]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    Req[CodeMapRequest / MethodFlowRequest + DiffsOnly NEW]
    Dto[CodeBoxDto / FlowNodeDto + IsOutsideDiffs, HasLeftOutNeighbors; SystemDto / ExternalSystemDto + IsOutsideDiffs NEW]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Focus[Planning/DiffFocus: which nodes stay NEW]
    Reads[OpenSystemApi.CodeMapFor / MethodFlowFor; mappers set marks CHANGED]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Reads --> Focus
```

No new services, projects, data stores or test projects. Nothing is saved: Diffs Only and every
kind of hiding are screen state; the command-line read stands on its own.

**Nuances**

- **One rule, in Core (D1).** `DiffFocus` decides which nodes stay. A node stays when one of these
  is true:
  - it's a diff node: any plan status but "unchanged", flagged ones included;
  - a changed line drawn on the level (one the plan adds, removes or changes; for a rolled-up
    line, any link it stands for) joins it to a diff node, in either direction. Unchanged lines
    keep nothing, and the joins between flow steps are never changed;
  - it holds a node that stays (an expanded box's children; in a method flow, a node's
    ancestors).

  The ends of a changed link need no special case. The plan already marks the link's source as
  modified, and the target is joined to it by that line (request Q3). Core marks every box and
  flow node it returns, and the world's system and external systems. Marks are set only while a
  plan is open, and always reflect the plan after the last `Changed`, so plan edits show right
  away (request 4.3).
- **Leaving out (command-line app).** With `DiffsOnly` on the request, Core drops the boxes outside
  the diffs, and every line with an end among them. Each box it keeps gets `HasLeftOutNeighbors`.
  With no plan open, the read is refused with a `DomainRuleException`. The command-line app prints
  that as a `rule` failure.
- **Hiding (desktop, D2).** Diffs Only is one flag on `SystemMapViewModel`, pushed to every level.
  On each reload, a level hides its own Hide list plus the boxes Core marked outside the diffs,
  except the boxes in its `shownByHand` set (ones the user brought back). Hide's list never holds
  Diffs Only's picks, so turning Diffs Only off undoes only its own hiding (request 5.1).
- **Where each level's marks come from.**
  - Code levels and method flows: the boxes they already read from Core.
  - The System and component levels: the `CodeMapFor` box with the same key. Those levels
    already make that read for their lines.
  - The world: `SystemDto` and `ExternalSystemDto`.
- **Show Connected Nodes** is desktop only, and works with or without a plan open. A level keeps
  every line it was given (`allLines`), so it knows the neighbors even while they're hidden. The
  item brings back neighbors hidden by Hide or Diffs Only. While Hide All Connections is on, it
  also shows the lines between the chosen box and the boxes it brought back
  (`connectionsShownBetween`).
- **Show All Hidden** clears the level's Hide list and `shownByHand`, then turns Diffs Only off for
  the whole map (request Q10). **Show Hidden…** lists both kinds of hidden box. Picking a box hidden
  by Diffs Only adds it to `shownByHand`.
- **Plans.** The menu item is visible only while a plan is open. Closing the plan turns Diffs Only
  off. Opening another plan keeps it on, and the reload remarks the boxes for the new plan.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where is "which nodes stay under Diffs Only" worked out? | [diff-focus-home](decisions/diff-focus-home/question.md) | Decided: A. Core marks, and leaves out on request |
| D2 | How does a desktop level keep Diffs Only's hiding apart from Hide? | [desktop-hiding-state](decisions/desktop-hiding-state/question.md) | Decided: A. Work it out on every reload |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking:

- Added the world level's marks (`SystemDto`, `ExternalSystemDto`) to the Core.Api contract (C3).
- Added the reference docs the command-line app ships, the `describe` result fields and
  `CommandFailures.ReadRefusable` on `map show`, to the doc changes and the CLI design (C4, C5).
- Added the `FakeOpenSystem` changes, so the app tests keep faking Core.Api (C5).
