# System Architecture: Move Build Units Anywhere

No service or project is added. The desktop app and the command-line app change, along with the
Core and Core.Api modules they share.

```mermaid
flowchart LR
  user([Architect]) --> desktop
  agent([Agent / script]) --> cli
  subgraph desktop[VizArchitect.App.Desktop CHANGED]
    drag[Drag onto a component: BuildUnitMoveDrop]
    menu[Move to Component… / Ctrl+M]
    dialog[Move to Component dialog]
    edit[Edit dialog: picker with or without a plan]
    remove[Remove a visiting build unit]
  end
  subgraph cli[VizArchitect.App.Cli CHANGED]
    move[build-unit move: no plan needed]
  end
  subgraph api[VizArchitect.Core.Api CHANGED]
    moves[MoveBuildUnits list, to]
    targets[BuildUnitMoveTargetsFor list]
    find[Find + Kinds filter]
  end
  subgraph core[VizArchitect.Core CHANGED]
    change[MoveBuildUnitsChange: actual state]
    entry[SetPlanEntryChange: plan]
    domain[SoftwareSystem.MoveBuildUnits / MoveRefusalFor]
    finder[ItemFinder: kinds]
  end
  drag --> targets
  drag --> moves
  menu --> dialog
  dialog --> find
  dialog --> moves
  edit --> moves
  remove --> rm[RemoveBuildUnit / RemoveItems unchanged]
  move --> moves
  moves --> change --> domain
  moves --> entry --> domain
  targets --> domain
  find --> finder
  change --> folder[(system folder: build-units/*.json, code files, link files)]
```

Nuances:

- One way in for every move (D1): `MoveBuildUnits` takes a list. Build units already in the target
  are skipped; any other refusal throws and nothing moves. With no plan open it's a
  `MoveBuildUnitsChange` on the actual state (unsaved work in the desktop app; the command-line app
  saves straight away). With a plan open it's one `SetPlanEntryChange` with one edit per build unit
  that moves.
- The drag asks Core once, in the background, for every component's verdict when it passes its
  threshold (D2), and draws the highlight or the not-allowed look from that answer. The drop asks
  `MoveBuildUnits`, which checks again.
- The Move to Component… dialog asks Core's `Find` for components only, through a new `Kinds`
  filter on `FindRequest` (D3), so it ranks results like Find.
- Removing a visiting build unit needs no Core change: the component level now hands the build
  unit's own component to the existing `RemoveBuildUnit` and `RemoveItems`.
- On disk, a move rewrites the build unit's file under its new component and deletes the old one,
  as an ID change already does.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does a front end ask Core to move several build units at once? | [move-api-shape](decisions/move-api-shape/question.md) | Decided: A. One list method |
| D2 | How does a drag know, before the drop, that a component would refuse the build units? | [drop-verdicts](decisions/drop-verdicts/question.md) | Decided: A. All targets on drag start |
| D3 | Where does the Move to Component… dialog search the components? | [component-search](decisions/component-search/question.md) | Decided: B. Core's Find, components only |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking:

- C1: added a flow for removing a visiting build unit and one for the Edit dialog's picker.
- C2: added Plan Change (`SetPlanEntryChange`) and Integration (link re-pointing) to the Core
  class diagram.
- C3: no HTTP endpoints. `IOpenSystem` methods and the `build-unit move` command are the
  contracts, and each one is in a flow.
- C4: added the command-line docs (`docs/cli/`) beside the `docs/architecture/` changes, since they
  say "Plan only".
- C5: `SoftwareSystem.MoveBuildUnit` didn't move package group home levels with the build unit.
  That gap didn't matter while moves lived only in plans, but it does for the actual state. The
  fix is part of the design, because the rule "a build unit that gets a new place takes its
  groups' home levels with it" requires it.
