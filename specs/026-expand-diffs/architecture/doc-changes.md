# Architecture doc changes

No new services, modules or test suites. `services.md`, `service-level-diagram.md` and
`external-dependencies.md` don't change.

## `components/vizarchitect-app-desktop/conventions.md`

- **Menus (View menu entry, line 52).** In the Diffs submenu entry, after the Show Removed
  description add: "and Expand Diffs (a one-time action, greyed out except on a component's level
  and a build unit's code levels: opens every shown diff box with at least one shown box inside it,
  at every depth down to members, as if opened by hand; never closes a box or brings a hidden one
  back; then fits the level in view)".
- **Right-click menus (lines 211–228).** After "code boxes: Open, Expand / Collapse;" add: "build
  units and the system's own code boxes (not packages, package groups, anything inside a package,
  or component boxes) also have Expand Diffs From Here right after Expand / Collapse (only while a
  plan is open: opens the diff boxes Expand Diffs would, limited to the box, what's inside it and
  boxes holding anything reached from it through links, either way, any number of steps, through
  hidden boxes; then fits the level) and Hide Everything Else right after Hide (and Show Connected
  Nodes) (hides every shown box but the selected ones, the boxes holding them and the boxes inside
  them);". In "With several items selected, the box menu lists only actions that apply to all of
  them (`SelectionMenuItems`)" (line 272) add: ", except Expand Diffs From Here and Hide Everything
  Else, which show when at least one shown selected box takes them and act on those".
- **Boxes can be hidden (lines 127–143).** After "Hide in any box's menu, or Ctrl+H (Cmd+H), takes
  the box off its level, with the boxes inside it and every line to any of them." add: "Hide
  Everything Else does the same to every box but the selected ones, the boxes holding them and the
  boxes inside them; the boxes it hides are in Hide's list like any other."
- **Levels (lines 508–513).** After "apart from its `shownRemovedByHand` set." add: "Levels don't
  work out which boxes Expand Diffs opens either: they ask `CodeMapFor` with `OpenDiffs`, Core opens
  the diff boxes (tracing links for Expand Diffs From Here) and names them in `OpenedDiffs`, and the
  level keeps those its hiding rules show with something shown inside, adding them to its expanded
  boxes (decision D1 of
  [request 026](../../../../specs/026-expand-diffs/architecture/decisions/opening-diffs/question.md))."

## `components/vizarchitect-app-desktop/components.md`

- **`MainWindow.axaml(.cs)` (line 47).** In the Diffs submenu entry, after Show Removed
  (`ShowRemovedMenuItem`) add "and Expand Diffs (`ExpandDiffsMenuItem`, bound straight to the level
  shown's `ExpandDiffsCommand`)".
- **Text (line 90).** Add `WindowText.ExpandDiffs` to the Diffs submenu's text, and add: "The box
  menu's `MapText.ExpandDiffsFromHere` and `MapText.HideEverythingElse`."
- **`MapLevelViewModel` (line 297).** After the `HideCommand` sentence add: "`ExpandDiffsCommand`
  (View → Diffs → Expand Diffs) and `ExpandDiffsFromHereCommand` (box menu, from `DiffMenuItems()`)
  read `CodeMapFor` with the level's `MapRequest()` and `OpenDiffs`, keep the opened boxes
  `DiffOpenings.KeptOf` finds shown with something shown inside (`IsHiddenNow`), add them to the
  expanded boxes, apply the map (`BoxesOf`, `ApplyMap`) or reload when some were dropped, and raise
  `ViewRequested` with `FitToView`; `OpensDiffs` (false; true on the component and code levels)
  greys out Expand Diffs elsewhere. `HideEverythingElseCommand` (from
  `HideEverythingElseMenuItem()`) puts the boxes `EverythingElse.BoxesToHide` names into Hide's
  list. Both act on the shown selected boxes that are `MapBoxViewModel.IsSystemCode`."
- **`ComponentLevelViewModel` (line 309) and `CodeLevelViewModel` (line 310).** Add to each: "Its
  box menu, for one box or several, adds Expand Diffs From Here (with a plan) and Hide Everything
  Else on build units and the system's own code boxes; it gives `MapRequest()`, `BoxesOf` and
  `ApplyMap`, which its reload uses too." To `ComponentLevelViewModel` also: "`StartingRefOf` names
  an own build unit by its ID."
- **`MapBoxViewModel` (line 312).** Add "`IsSystemCode`: a build unit's box, or a node box whose owner is
  a build unit".
- **Helpers.** Add rows: "`DiffOpenings` | Which boxes Core opened for Expand Diffs a level keeps:
  shown, inside kept boxes, with a shown box inside. Pure; unit tested." and "`EverythingElse` |
  Which boxes Hide Everything Else hides: each top-most box that isn't kept. Pure; unit tested."

## `modules/VizArchitect.Core.Api.md`

- **DTO list (line 25).** Add `DiffOpeningRequest` after `CodeMapRequest`.
- **Read flags (lines 94–100).** Add: "`CodeMapRequest.OpenDiffs` (a `DiffOpeningRequest`) opens,
  at every depth, each closed diff box with contents, or with starting boxes only those holding
  something reached from them through links, and the answer names them
  (`CodeMapDto.OpenedDiffs`); it needs an open plan."
- **Failures (lines 151–152).** After "`CodeMapFor` and `MethodFlowFor` throw `DomainRuleException`
  for a `DiffsOnly` read with no plan open" add "and `CodeMapFor` for an `OpenDiffs` read".
- **Fakes (lines 185–186).** After "`AnswerCodeMap` for answers that depend on the request" add
  "(how tests answer an `OpenDiffs` read, with `OpenedDiffs`; `CodeMapRequests` keeps each request)".

## `modules/VizArchitect.Core.md`

- **Planning (after the `DiffFocus` paragraph, line 187).** Add: "`DiffOpening` opens the diff
  boxes for an `OpenDiffs` read: it builds the map, opens every closed box that has contents and a
  diff status (`DiffFocus.IsDiff`) and, with starting boxes, holds something `ConnectionTrace`
  reached, and builds again until none is left, giving the last map and the boxes it opened."
- **CodeMaps (after the `CodeIndex` sentence, line 246).** Add: "`CodeIndex.LinksAt` gives the code
  links at a node, either end. `ConnectionTrace` finds the items reached from starting boxes
  (each box's item and the nodes inside it), following code links node to node and links between
  build units (`SoftwareSystem.AllLinks`) build unit to build unit, both ways, any number of steps;
  `ReachedItems.Holds` says whether a map box is or holds one. Read only."
- **Testing (lines 730 and 748).** Add `ConnectionTraceTests` beside the `CodeMapBuilder` tests in
  `CodeMaps/`, `DiffOpeningTests` beside `DiffFocusTests`, and `OpenDiffs` cases to
  `OpenSystemApiTests`.

## After the non-diff tweak (Q17–Q20)

The text above is already in the docs. These replace the parts of it that describe the trace.

### `modules/VizArchitect.Core.md`

- **CodeMaps (lines 252–255).** Replace "`ConnectionTrace` finds the items reached from starting
  boxes (each box's item and the nodes inside it), following code links node to node and links
  between build units (`SoftwareSystem.AllLinks`) build unit to build unit, both ways, any number
  of steps;" with: "`ConnectionTrace` finds the items reached from starting boxes: each box's item
  and the nodes inside it, then the items on branches from them, following code links node to node
  and links between build units (`SoftwareSystem.AllLinks`) build unit to build unit, one way per
  branch (down, source to target, or up), any number of steps, each branch cut after its last diff
  item (an `isDiff` function the caller gives);".
- **Planning (lines 188–189).** After "holds something `ConnectionTrace` reached" add "(telling it
  which items are diffs from `PlannedSystem.StatusOf`)".

### `components/vizarchitect-app-desktop/conventions.md`

- **Right-click menus (lines 221–222).** Replace "boxes holding anything reached from it through
  links, either way, any number of steps, through hidden boxes;" with "boxes holding anything on a
  branch from it: links followed one way, down or up, any number of steps, through hidden and
  unchanged boxes, up to the last diff on the branch; a box that isn't a diff finds the diffs
  connected to it the same way;".

## After the feedback that From Here brings back hidden boxes (Q21–Q23)

The text above is already in the docs. These add to it.

### `modules/VizArchitect.Core.Api.md`

- **Code maps (lines 100–103).** After "(`CodeMapDto.OpenedDiffs`)" add "and, with starting boxes,
  the boxes on the map that are or hold a reached item (`CodeMapDto.CallStack`, empty without
  starting boxes), which the desktop brings back when hidden".

### `modules/VizArchitect.Core.md`

- **Planning (lines 186–190).** Replace "giving the last map and the boxes it opened
  (`DiffOpeningResult`)" with "giving the last map, the boxes it opened, and the boxes on it that
  hold a reached item (`DiffOpeningResult.CallStack`)".

### `components/vizarchitect-app-desktop/conventions.md`

- **Right-click menus (lines 220–225).** After "a box that isn't a diff finds the diffs connected
  to it the same way;" add "hidden boxes on those branches come back first (out of Hide's list,
  with their other contents hidden in their place, and out of Show Only Diffs and Show Removed;
  not out of Primarily Nodes or the View toggles);".
- **Levels and Core (lines 525–528).** After "names them in `OpenedDiffs`," add "names the boxes
  on the call stack in `CallStack`, which the level brings back first (`HiddenCallStack`),".

### `components/vizarchitect-app-desktop/components.md`

- **`MapLevelViewModel` row (line 298).** After "keep the opened boxes `DiffOpenings.KeptOf` finds
  shown with something shown inside" add "after bringing back the hidden boxes Core names in
  `CallStack` (`HiddenCallStack.BroughtBack`, applied to the hiding sets by `ApplyBroughtBack`)".
- **`ComponentLevelViewModel` row (line 313).** Replace "`StartingRefOf` names an own build unit by
  its ID." with "`BoxRefOf` names an own build unit by its ID."
