# Architecture doc changes

No new service, shared module or test suite. No change to `service-level-diagram.md` or
`external-dependencies.md`: no new data store or outside system, and nothing new is saved.

## `services.md`

- **VizArchitect.App.Desktop**, Purpose: after "hides a right-click menu that would be empty;",
  add "focuses a plan on its changes with View → Diffs Only (hiding every box that isn't changed,
  joined by a line to a changed box, or holding one, on every level, while a plan is open) and
  brings back a box's hidden neighbors with Show Connected Nodes;".
- **VizArchitect.App.Cli**, Purpose: after "shows a method flow with `flow show`", add "; reads a
  level or a flow as diffs only under a plan (`map show --diffs-only`, `flow show --diffs-only`),
  marking boxes with left-out neighbors".
- **VizArchitect.Core**, Purpose: after "plan statuses and flags,", add "which boxes stay under
  Diffs Only (`Planning/DiffFocus`, marked on every map read and the world's systems, and left out
  on request),".
- **VizArchitect.Core.Api**, Purpose: after "`ChangeSummaryDto` on `Changed`,", add "the Diffs Only
  marks (`IsOutsideDiffs`, `HasLeftOutNeighbors`) and the `DiffsOnly` request flag,".

## `modules/VizArchitect.Core.md`

- **Project layout**, `Planning/`: add "`DiffFocus` works out which boxes stay under Diffs Only:
  diff boxes (any plan status but unchanged, flagged included), boxes a line the plan changes
  joins to one in either direction, and boxes holding those (an expanded box's children; a flow node's
  ancestors). It's a pure function over a built `CodeMap`, `MethodFlowTree` or the world, giving a
  `DiffFocusResult` (the keys outside, and of the rest, those with an outside neighbor).
  `OpenSystemApi` runs it on every map read while a plan is open; the mappers set the marks, and
  a `DiffsOnly` request leaves the outside boxes and their lines out, refused with no plan open."
- **Testing**: add "`DiffFocusTests` in `tests/Core/VizArchitect.Core.Tests/Planning/`".

## `modules/VizArchitect.Core.Api.md`

- **One method per user action; writes return nothing**: add "A read can carry screen-only flags
  that change what it returns, not what it is: `CodeMapRequest.DiffsOnly` and
  `MethodFlowRequest.DiffsOnly` leave out boxes outside a plan's diffs. Every box returned under a
  plan says whether Diffs Only would hide it (`IsOutsideDiffs`, also on `SystemDto` and
  `ExternalSystemDto` for the world level); a diffs-only read says which kept boxes had neighbors
  left out (`HasLeftOutNeighbors`)."
- **Failures are exceptions from Domain.Common**: add "`CodeMapFor` and `MethodFlowFor` throw
  `DomainRuleException` for a `DiffsOnly` read with no plan open."

## `components/vizarchitect-app-desktop/conventions.md`

- **The screen**, "One main window, one menu bar", the View menu list: after "Show Other Build
  Units (on a build unit's code levels only),", add "Diffs Only (shown only while a plan is open;
  hides, on every level, every box that isn't changed by the plan, joined by a line to a changed
  box, or holding one; follows plan edits right away; turning it off undoes only its own hiding;
  turned off when the plan closes, kept when another opens; screen state, never saved),".
- **The screen**, "Boxes can be hidden to narrow the focus": add "Diffs Only hides boxes Core
  marks outside the plan's diffs, on top of Hide's list, except boxes the user brought back. Show
  Hidden… lists both kinds; Show All Hidden shows every one and turns Diffs Only off. A level
  whose boxes are all hidden by Diffs Only says "Nothing in this plan changes here." Show
  Connected Nodes in a box's menu (only when a box joined to it by a line is hidden by Hide or
  Diffs Only) brings back those boxes, one step out, with or without a plan open; while the
  level's connections are hidden it also brings back the lines between them. Boxes left off by a
  View toggle aren't counted."
- **The screen**, "Actions on what's under the pointer are in right-click menus": change "every
  box also has Hide, then Show Connections To This" to "every box also has Hide, then Show
  Connected Nodes (when a connected box is hidden), then Show Connections To This".
- **Design Patterns**, View models, "One view model per map level": add "Levels don't work out
  which boxes Diffs Only hides; Core marks them (`IsOutsideDiffs`), and a level hides the marked
  ones while `IsDiffsOnly` (set on every level by `SystemMapViewModel`), apart from its
  `shownByHand` set."

## `components/vizarchitect-app-desktop/components.md`

- **Windows and dialogs**, `MainWindow.axaml(.cs)`: in the View menu list, after "Show Platform
  Libraries", add "Diffs Only (`DiffsOnlyMenuItem`, visible while a plan is open)".
- **View Models**, `MainWindowViewModel`: after the Show Other Build Units entry, add "Diffs Only
  (`ToggleDiffsOnlyCommand`, checked by `IsDiffsOnly`, visible by `IsPlanOpen`)".
- **View Models**, `SystemMapViewModel`: add "`IsDiffsOnly` is screen state set on every kept
  level; `ToggleDiffsOnly` flips it and `TurnOffDiffsOnly` clears it (also when `OpenPlanId`
  becomes null on `Changed`, and when a level's Show All Hidden asks)."
- **View Models**, `MapLevelViewModel`, Hiding: add "`IsDiffsOnly`; `ReplaceBoxes` also hides boxes
  marked `IsOutsideDiffs` while it's on, apart from `shownByHand`; `HiddenBoxes` lists both; `Show`
  adds a Diffs Only box to `shownByHand`; `ShowConnectedNodesCommand` (the box menu's
  `ShowConnectedNodesMenuItem()`, after Hide) brings back the hidden far ends of the box's lines
  (`allLines`, kept by `ReplaceLines`) and, while connections are hidden, those lines
  (`connectionsShownBetween`); `ShownEmptyHint` says "Nothing in this plan changes here." when
  Diffs Only hid every box."
- **UI text**: add `WindowText.DiffsOnly`, `MapText.ShowConnectedNodes`,
  `MapText.DiffsOnlyEmptyHint`.

## `components/vizarchitect-app-cli/components.md`

- **Command groups**, `MapCommands`: change "`map show`" to "`map show` (with `--diffs-only`)";
  `FlowCommands`: note `flow show --diffs-only`.
- **Shared options**: add "`OptionNames.DiffsOnly` (`--diffs-only`), used by `map show` and `flow
  show`; `map show` now declares `CommandFailures.ReadRefusable`, since Core refuses a diffs-only
  read with no plan."
- **`OutputMapper`, output records**: add "`BoxOutput` and `FlowNodeOutput` carry
  `hasLeftOutNeighbors`, set only for a diffs-only read."

## Outside `docs/architecture/` (required by the CLI conventions in the same change)

- `docs/cli/commands.md`: `map show` and `flow show` gain `--diffs-only`, the
  `hasLeftOutNeighbors` field and the `rule` failure.
- `docs/cli/vizarchitect.1`: the same options in the man page.
- `docs/cli/guides/plans.md`: a short "Focus on the changes" section using
  `map show --diffs-only`.
- `docs/cli/answers-and-failures.md`: the "Diffs only needs an open plan." rule failure.
