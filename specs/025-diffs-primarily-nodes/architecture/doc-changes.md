# Architecture doc changes

No new services, modules or test suites. `services.md`, `service-level-diagram.md` and
`external-dependencies.md` don't change.

## `components/vizarchitect-app-desktop/conventions.md`

- **Menus (View menu entry, line 52).** Replace the "Diffs Only (…)" entry with:
  "the Diffs submenu (shown only while a plan is open): Show Only Diffs (hides, on every level,
  every box that isn't changed by the plan, joined to a changed box by a line the plan adds,
  removes or changes, or holding one (in a method flow, every step that isn't changed or holding a
  changed step); follows plan edits right away; turning it off undoes only its own hiding; turned
  off when the plan closes, kept when another opens; screen state, never saved) and Primarily Nodes
  (while on, Show Only Diffs also hides an unchanged box that is the target of a changed line from
  a changed box, with that line; an unchanged source of a changed line into a changed box still
  shows; starts off, kept across plans, copied to new windows, never saved)".
- **Boxes can be hidden (lines 132–139).** Replace "Diffs Only" with "Show Only Diffs" throughout,
  and after "except boxes the user brought back." add: "With Primarily Nodes on, it hides the boxes
  Core marks outside the plan's primary diffs instead."
- **Levels (lines 504–505).** Replace with: "Levels don't work out which boxes Show Only Diffs
  hides; Core marks them (`IsOutsideDiffs`, and `IsOutsidePrimaryDiffs` for Primarily Nodes), and a
  level hides the boxes with the mark in force while `IsDiffsOnly` (set, with `IsPrimarilyNodes`,
  on every level by `SystemMapViewModel`), apart from its `shownByHand` set."

## `components/vizarchitect-app-desktop/components.md`

- **`MainWindow.axaml(.cs)` (line 47).** Replace "Diffs Only (`DiffsOnlyMenuItem`, visible while a
  plan is open)" with "the Diffs submenu (`DiffsMenuItem`, visible while a plan is open: Show Only
  Diffs (`ShowOnlyDiffsMenuItem`) and Primarily Nodes (`PrimarilyNodesMenuItem`))".
- **Text (line 90).** Replace "Diffs Only's text is `WindowText.DiffsOnly`" with "The Diffs
  submenu's text is `WindowText.Diffs`, `WindowText.ShowOnlyDiffs`, `WindowText.PrimarilyNodes`".
- **`MainWindowViewModel` (line 286).** After the `ToggleDiffsOnlyCommand` entry add
  "`TogglePrimarilyNodesCommand`, checked by `IsPrimarilyNodes`".
- **`SystemMapViewModel` (line 288).** After the `IsDiffsOnly` sentence add "`IsPrimarilyNodes` is
  screen state set on every kept level and on each new one, copied in `MapViewState`, and left alone
  when the plan closes."
- **`MapLevelViewModel` (line 297).** Replace "`ReplaceBoxes` also hides boxes marked
  `IsOutsideDiffs` while it's on" with "`ReplaceBoxes` also hides boxes marked `IsOutsideDiffs`
  (or `IsOutsidePrimaryDiffs` while `IsPrimarilyNodes`) while it's on".

## `modules/VizArchitect.Core.md`

- **Planning (lines 174–181).** After "boxes holding those (an expanded box's children; a flow
  node's ancestors)." add: "It also works out the primary kept set for Primarily Nodes: the same,
  except that a changed line from a diff box doesn't keep its unchanged target." Replace "giving a
  `DiffFocusResult` (the keys outside, and of the rest, those with an outside neighbor)" with
  "giving a `DiffFocusResult` (the keys outside, the keys outside the primary set, and of the
  kept ones, those with an outside neighbor)".

## `modules/VizArchitect.Core.Api.md`

- **Read flags (lines 96–98).** After "(`IsOutsideDiffs`, also on `SystemDto` and
  `ExternalSystemDto` for the world level)" add "and whether it would hide it with Primarily Nodes
  on (`IsOutsidePrimaryDiffs`, on the same DTOs)".
- **Fakes (line ~183).** Add "`OutsidePrimaryDiffs` and `OutsidePrimaryDiffsFlowPaths`" next to
  the existing `OutsideDiffs` scripting.
