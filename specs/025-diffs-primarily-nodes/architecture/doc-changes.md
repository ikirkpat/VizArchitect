# Architecture doc changes

No new services, modules or test suites. `services.md`, `service-level-diagram.md` and
`external-dependencies.md` don't change.

## `components/vizarchitect-app-desktop/conventions.md`

- **Menus (View menu entry, line 52).** Replace the Diffs submenu entry with:
  "the Diffs submenu (shown only while a plan is open): Show Only Diffs (hides, on every level,
  every box that isn't changed by the plan, joined to a changed box by a line the plan adds,
  removes or changes, or holding one (in a method flow, every step that isn't changed or holding a
  changed step); follows plan edits right away; turning it off undoes only its own hiding; turned
  off when the plan closes, kept when another opens; screen state, never saved), Primarily Nodes
  (while on, Show Only Diffs also hides an unchanged box that is the target of a changed line from
  a changed box, with that line; an unchanged source of a changed line into a changed box still
  shows; starts off, kept across plans, copied to new windows, never saved) and Show Removed
  (starts on; while off, every level hides every box the plan removes, with everything inside it,
  and every line whose links are all removed, with or without Show Only Diffs; with Show Only Diffs
  on, an unchanged box joined to a changed one only by removed lines goes too; kept across plans,
  copied to new windows, never saved)".
- **Boxes can be hidden (lines 132–139).** After "With Primarily Nodes on, it hides the boxes Core
  marks outside the plan's primary diffs instead." add: "With Show Removed off, a level also hides
  every removed box and wholly removed line, and Show Only Diffs uses Core's answer without removed
  boxes and lines. A removed box brought back stays shown while Show Removed stays off; turning
  Show Removed on forgets which were brought back." Replace "Show All Hidden shows every one and
  turns Show Only Diffs off" with "Show All Hidden shows every one, turns Show Only Diffs off and
  turns Show Removed on".
- **Levels (lines 505–508).** Replace with: "Levels don't work out which boxes Show Only Diffs
  hides; Core marks them (`DiffMarks`, four answers for Primarily Nodes and Show Removed), and a
  level hides the boxes `DiffMarks.IsOutside(IsPrimarilyNodes, IsShowingRemoved)` names while
  `IsDiffsOnly` (all three set on every level by `SystemMapViewModel`), apart from its
  `shownByHand` set. While `!IsShowingRemoved`, it also hides boxes whose plan status is removed and
  lines Core marks `IsWhollyRemoved`, apart from its `shownRemovedByHand` set."

## `components/vizarchitect-app-desktop/components.md`

- **`MainWindow.axaml(.cs)` (line 47).** In the Diffs submenu entry, after Primarily Nodes
  (`PrimarilyNodesMenuItem`) add "and Show Removed (`ShowRemovedMenuItem`)".
- **Text (line 90).** Add `WindowText.ShowRemoved` to the Diffs submenu's text.
- **`MainWindowViewModel` (line 286).** After the `TogglePrimarilyNodesCommand` entry add
  "`ToggleShowRemovedCommand`, checked by `IsShowingRemoved`".
- **`SystemMapViewModel` (line 288).** Replace the `IsPrimarilyNodes` sentence with
  "`IsPrimarilyNodes` (starts off) and `IsShowingRemoved` (starts on) are screen state set on every
  kept level and on each new one, copied in `MapViewState`, and left alone when the plan closes."
- **`MapLevelViewModel` (line 297).** Replace "`ReplaceBoxes` also hides boxes marked
  `IsOutsideDiffs` (or `IsOutsidePrimaryDiffs` while `IsPrimarilyNodes`) while it's on" with
  "`ReplaceBoxes` also hides boxes whose `DiffMarks` answer for the current Primarily Nodes and Show
  Removed settings is outside, while it's on; while Show Removed is off it hides removed boxes, and
  `ReplaceLines` wholly removed lines".

## `modules/VizArchitect.Core.md`

- **Planning (lines 174–181).** Replace the sentence about the primary kept set with: "It also
  works out the primary kept set for Primarily Nodes (the same, except that a changed line from a
  diff box doesn't keep its unchanged target), and both sets again without removed items for Show
  Removed (a removed box isn't a diff, and a line wholly removed or touching a removed box isn't a
  changed line)." Replace the `DiffFocusResult` description with "giving a `DiffFocusResult` (the
  keys outside each of the four kept sets, and of today's kept ones, those with an outside
  neighbor)".
- **Code maps.** Add: "`LineTally` marks a line `IsWhollyRemoved` when every link it stands for,
  and its saved link, is removed. Its plan status is unchanged by this."

## `modules/VizArchitect.Core.Api.md`

- **Read flags (lines 96–98).** Replace "(`IsOutsideDiffs`, also on `SystemDto` and
  `ExternalSystemDto` for the world level) and whether it would hide it with Primarily Nodes on
  (`IsOutsidePrimaryDiffs`, on the same DTOs)" with "(`DiffMarks`, a `DiffMarksDto` with four
  answers, one per Primarily Nodes and Show Removed setting, picked with `IsOutside`; also on
  `SystemDto` and `ExternalSystemDto` for the world level). `CodeLineDto.IsWhollyRemoved` says every
  link a line stands for is removed."
- **DTO list (line 25).** Add `DiffMarksDto` next to `PlanStatusDto`.
- **Fakes (line ~183).** Replace the `OutsideDiffs` / `OutsidePrimaryDiffs` scripting note with
  "`OutsideDiffs…`, `OutsidePrimaryDiffs…`, `OutsideDiffsLessRemoved…` and
  `OutsidePrimaryDiffsLessRemoved…` (code boxes, flow paths, systems), built into `DiffMarks`, and
  `WhollyRemovedLines`".
