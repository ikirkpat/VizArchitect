# Tasks: Fold open boxes that show only one box

**Spec:** [request.md](request.md), [architecture/](architecture/system-architecture.md)
(D1: the map works it out; D2: label lines are spots).

**Test commands**

| What | Command |
|---|---|
| Focused, unit suite | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class or Class.Test>"` |
| Focused, headless UI suite | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class or Class.Test>"` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Shared test setup.**
- Unit tests build boxes with the `Expanded(...)` / `Leaf(...)` helpers already in
  `NestedBoxLayoutTests` (add the same helpers to a new test class where needed).
- Headless UI tests show a code level the way `ExpandTests.ShowApiLevel` does, with a
  `FakeOpenSystem` code map. The "Core chain" means namespace Core (open) → namespace MiRead
  (open) → namespace Storage (open) → closed types MiReadContext and User, each the only shown
  child of the one above, with no line to Core, MiRead or Storage.

**Suites used.**
- **Unit** (`VizArchitect.App.Desktop.Tests`): view models, and the `Map/` math classes, which
  are already tested there.
- **Headless UI** (`VizArchitect.App.Desktop.UiTests`): one test per user action that changes
  what the map shows.
- **Not used:** integration (no file I/O), and performance. The fold rule is one pass over the
  shown boxes, inside the layout pass that already runs.

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` on branch `018-fold-single-child-boxes` and note any test already failing, so later failures can be told apart from it.

## Phase 2: Foundational

None. Everything the fold actions share (the fold rule, chain layout, `FoldsBoxes`) is built in
A1, which every other fold action needs. A7 (header gap) needs nothing.

## Phase 3: A7. A gap between an open box's header and its contents (request 7)

**Goal:** every open box, on every level, has the same gap under its header as at its sides and
bottom. **Test on its own:** expand any box; its first child starts `NestedBoxLayout.Padding`
below the header.

- [x] T002 [A7] RED: Unit, `NestedBoxLayoutTests.Layout_ExpandedBox_LeavesPaddingBetweenHeaderAndChildren` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/NestedBoxLayoutTests.cs`: an expanded box with one leaf; the leaf's top equals the box's top + `NestedBoxLayout.HeaderHeightOf(box)` + `NestedBoxLayout.Padding`. Fails today: the leaf starts right at the header's bottom (`NestedBoxLayout.cs:136`).
- [x] T003 [A7] RED: Unit, `NestedBoxLayoutTests.SizeOf_ExpandedBox_HasPaddingAboveAndBelowItsChildren` in the same file: an expanded box with one leaf is `HeaderHeightOf(box) + 2 * Padding + leaf height` tall. Fails today: only one `Padding` is added (`NestedBoxLayout.cs:167`).
- [x] T004 [A7] RED: Headless UI, `ExpandTests.Expand_LeavesTheSameGapUnderTheHeaderAsAtTheSides` in `tests/Apps/VizArchitect.App.Desktop.UiTests/ExpandTests.cs`: expand Order; the gap from `canvas.HeaderSpotOf(Order).Bottom` to Save's top equals the gap from Order's left to Save's left. Fails today: the top gap is 0.
- [x] T005 [A7] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/NestedBoxLayout.cs`, add `Padding` to the content offset's Y in `AddSpots` and to the height in `Measure`; update the `Padding` doc comment to say it's also under the header.
- [x] T006 [A7] GREEN: Run the unit and headless UI suites. Update any existing test whose expected spot or size assumed no top gap (likely in `NestedBoxLayoutTests.cs`, `BoxPlacementsTests.cs` and UI tests that check child positions), changing only the expected numbers.
- [x] T007 [A7] REFACTOR: Tidy `NestedBoxLayout` (one helper for "content origin" if `AddSpots` and `Measure` now repeat the header + padding sum); re-run both suites.

## Phase 4: A1. Work out the folds and lay them out (request 1)

**Goal:** on a code level, a run of open boxes that each show only the next is laid out as one
box: the last level owns the whole box, and each level above gets its label line as its spot.
**Test on its own:** show the Core chain; Storage's spot holds MiReadContext and User, and Core's
and MiRead's spots are one label line each inside it.

### `FoldsBoxes`

- [x] T008 [P] [A1] RED: Unit, `CodeLevelViewModelTests.FoldsBoxes_IsTrue` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs`. Fails today: `FoldsBoxes` doesn't exist.
- [x] T009 [P] [A1] RED: Unit, `ComponentLevelViewModelTests.FoldsBoxes_IsFalse` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs`. Fails today: `FoldsBoxes` doesn't exist.
- [x] T010 [A1] GREEN: Add `public virtual bool FoldsBoxes => false;` with a doc comment ("whether the map folds a run of open boxes that each show only the next") to `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`, and `public override bool FoldsBoxes => true;` to `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`.
- [x] T011 [A1] REFACTOR: Check the doc comments and placement against `docs/conventions/csharp-code-style.md`; re-run the unit suite.

### `BoxFolding` (D1)

- [x] T012 [A1] RED: Unit, `BoxFoldingTests.FoldedKeys_OpenBoxWhoseOnlyChildIsOpen_FoldsIt` in new `tests/Apps/VizArchitect.App.Desktop.Tests/Map/BoxFoldingTests.cs`: the Core chain with no line ends gives `{Core, MiRead}`. Fails today: `BoxFolding` doesn't exist.
- [x] T013 [A1] RED: Unit, `BoxFoldingTests.FoldedKeys_OnlyChildIsClosed_FoldsNothing`: open namespace with one closed type gives `{}`. Fails today: `BoxFolding` doesn't exist.
- [x] T014 [A1] RED: Unit, `BoxFoldingTests.FoldedKeys_OnlyChildIsOpenWithNothingInside_FoldsNothing`: open namespace whose only child is an open type with no children gives `{}`. Fails today: `BoxFolding` doesn't exist.
- [x] T015 [A1] RED: Unit, `BoxFoldingTests.FoldedKeys_TwoShownChildren_FoldsNothing`: open namespace with two open namespaces gives `{}`. Fails today: `BoxFolding` doesn't exist.
- [x] T016 [A1] RED: Unit, `BoxFoldingTests.FoldedKeys_LineEndsAtAMiddleLevel_KeepsItApartAndFoldsBelow`: Core → MiRead → Storage → Data (open, two closed types), line end MiRead, gives `{Storage}`. Fails today: `BoxFolding` doesn't exist.
- [x] T017 [A1] RED: Unit, `BoxFoldingTests.FoldedKeys_PackageGroup_NeverFoldsOrIsFoldedInto`: an open package group whose only child is an open package with children, and an open box whose only child is that group, give `{}`. Fails today: `BoxFolding` doesn't exist.
- [x] T018 [A1] RED: Unit, `BoxFoldingTests.FoldedKeys_ChainInsideABoxWithTwoChildren_FoldsTheInnerChain`: an open build unit holding the Core chain and one closed namespace gives `{Core, MiRead}`. Fails today: `BoxFolding` doesn't exist.
- [x] T019 [A1] GREEN: Add `src/Apps/VizArchitect.App.Desktop/Map/BoxFolding.cs`, a documented `public static class BoxFolding` with `public static IReadOnlySet<string> FoldedKeys(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlySet<string> lineEndKeys)`, walking every box at every depth. A box folds when it's expanded, isn't a package group, isn't a line end, and has exactly one child that's expanded, has at least one child, isn't a package group and isn't a line end.
- [x] T020 [A1] REFACTOR: Name the "can fold" test as a private method; re-run `BoxFoldingTests`.

### Chain layout in `NestedBoxLayout` (D2)

- [x] T021 [A1] RED: Unit, `NestedBoxLayoutTests.Layout_FoldedChain_GivesTheLastLevelTheWholeBox` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/NestedBoxLayoutTests.cs`: `UseFolds({Core, MiRead})`, then `Layout([Core])`; Storage's spot starts at Core's top-left and contains MiReadContext and User. Fails today: `UseFolds` doesn't exist.
- [x] T022 [A1] RED: Unit, `NestedBoxLayoutTests.Layout_FoldedChain_GivesEachLevelAboveItsIndentedLabelLine`: Core's spot is `LabelLineHeight` high at the box's top; MiRead's is the next `LabelLineHeight` down and `LabelIndent` further right; both end at the box's right edge and are inside Storage's spot. Fails today: `UseFolds`, `LabelLineHeight` and `LabelIndent` don't exist.
- [x] T023 [A1] RED: Unit, `NestedBoxLayoutTests.HeaderHeightOf_FoldedChainLastLevel_HasOneLabelLinePerLevel`: after `UseFolds` and `Layout`, `HeaderHeightOf(Storage)` is `3 * LabelLineHeight`, and MiReadContext's top is at least Storage's top + that + `Padding`. Fails today: `UseFolds` doesn't exist; `HeaderHeightOf` is static and one line.
- [x] T024 [A1] RED: Unit, `NestedBoxLayoutTests.FoldedChainOf_KeyInAChain_GivesItsLevelsTopToLast`: gives `[Core, MiRead, Storage]` for each of the three keys, and null for MiReadContext. Fails today: `FoldedChainOf` and `FoldedChain` don't exist.
- [x] T025 [A1] GREEN: Add `src/Apps/VizArchitect.App.Desktop/Map/FoldedChain.cs` (`public sealed record FoldedChain(IReadOnlyList<string> Keys)` with `Top` and `Last`, documented). In `src/Apps/VizArchitect.App.Desktop/Map/NestedBoxLayout.cs` add `LabelLineHeight`, `LabelIndent`, `UseFolds(IReadOnlySet<string>)`, `FoldedChainOf(string)`; make `Measure` size a folded box as its chain's last level with the folded header; make `AddSpots` give the last level the whole rectangle (children placed under the folded header + `Padding`) and each level above its label line; make `HeaderHeightOf` an instance method that counts the chain's levels (plus `BaseTypesLineHeight` when the last level shows base types). Update callers of the static `HeaderHeightOf` in `Map/MapCanvas.cs` to go through the current level's layout.
- [x] T026 [A1] REFACTOR: Keep `Measure` and `AddSpots` readable (split the chain case into private methods); re-run `NestedBoxLayoutTests`.

### `BoxPlacements` (D2)

- [x] T027 [A1] RED: Unit, `BoxPlacementsTests.Sync_WithFoldedKeys_LaysOutTheChainAsOneBox` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/BoxPlacementsTests.cs`: `Sync([Core], {Core, MiRead})`; `All[Storage]` contains `All[Core]`, `All[MiRead]`, `All[MiReadContext]` and `All[User]`. Fails today: no `Sync` overload takes folded keys.
- [x] T028 [A1] RED: Unit, `BoxPlacementsTests.BoxAt_FoldedChain_GivesTheLevelUnderThePoint`: a point on MiRead's label line gives MiRead; a point inside the box below the header gives Storage. Fails today: no `Sync` overload takes folded keys.
- [x] T029 [A1] RED: Unit, `BoxPlacementsTests.IsLabelLine_FoldedLevelsAboveTheLast_AreLabelLines`: true for Core and MiRead, false for Storage and MiReadContext; `FoldedChainOf(MiRead)` gives the chain. Fails today: `IsLabelLine` and `FoldedChainOf` don't exist.
- [x] T030 [A1] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/BoxPlacements.cs` add `Sync(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlySet<string> foldedKeys)` (handing the keys to `NestedBoxLayout.UseFolds` before measuring; the old `Sync(boxes)` calls it with none), `IsLabelLine(string)` and `FoldedChainOf(string)`. `BoxAt` and `BoxesInside` stay as they are.
- [x] T031 [A1] REFACTOR: Remove duplication between the two `Sync` paths; re-run `BoxPlacementsTests`.

### The map control

- [x] T032 [A1] RED: Headless UI, `FoldTests.CodeLevel_ChainOfSingleOpenBoxes_IsLaidOutAsOneBox` in new `tests/Apps/VizArchitect.App.Desktop.UiTests/FoldTests.cs`: show the Core chain; `canvas.LaidOutBoxes[Storage]` contains Core's and MiRead's spots, and Core's spot is `NestedBoxLayout.LabelLineHeight` high. Fails today: Core is a big box holding MiRead's box.
- [x] T033 [A1] RED: Headless UI, guard test, `FoldTests.ComponentLevel_OpenBoxWithOneOpenChild_DoesNotFold`: on a component's level, an open box whose only child is open keeps its own box around the child's. Passes today: nothing folds yet; it guards that folding stays on code levels.
- [x] T034 [A1] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs` `SyncPlacements`, when `Level.FoldsBoxes`, collect the line end keys from `Level.Lines` (`SourceKey`, `TargetKey`), run `BoxFolding.FoldedKeys(boxes, lineEnds)` and call `current.Placements.Sync(boxes, foldedKeys)`; otherwise sync with no folds. The method flow path is unchanged.
  - *Changed while building:* the component, build unit and namespace context boxes around an outside node on a code level now fold too (each the only open child of the one above). `CodeLinkTests.CodeLevel_OutsideNode_IsDrawnInsideItsNamespaceBuildUnitAndComponentBoxes` was renamed `…IsDrawnInsideItsFoldedNamespaceBuildUnitAndComponentBox` and now checks that the namespace's box holds the component's and build unit's label lines and the node.
- [x] T035 [A1] REFACTOR: Keep `SyncPlacements` short (a private `FoldedKeysNow(boxes)`); re-run `FoldTests` and `ExpandTests`.

## Phase 5: A2. Draw a folded box (request 2)

**Goal:** a folded box is drawn as one box whose header lists each level on its own indented
line, each in its own plan look with its own marks and toggle. **Test on its own:** show the Core
chain; each level above the last is drawn as a label line, and each line has its own toggle.

- [x] T036 [A2] RED: Headless UI, `FoldTests.FoldedBox_DrawsEachLevelAboveTheLastAsAnIndentedLabelLine` in `tests/Apps/VizArchitect.App.Desktop.UiTests/FoldTests.cs`: `canvas.LabelLineSpotOf(Core)` and `(MiRead)` are set, `(Storage)` is the bottom line of Storage's header, and MiRead's text starts `LabelIndent` right of Core's (`canvas.LabelLineTextOriginOf`). Fails today: `LabelLineSpotOf` and `LabelLineTextOriginOf` don't exist.
- [x] T037 [A2] RED: Headless UI, `FoldTests.FoldedBox_UnderAPlan_EachLabelLineKeepsItsLevelsFill`: with a plan where MiRead is modified and Storage is new, `canvas.LabelLineFillOf(MiRead)` is the modified fill and `(Storage)` the new fill (`PlanBrushes`). Fails today: `LabelLineFillOf` doesn't exist.
- [x] T038 [A2] RED: Headless UI, `FoldTests.FoldedBox_EachLevelHasItsToggleOnItsOwnLine`: `canvas.ToggleSpotOf(MiRead)` is inside MiRead's label line, and `ToggleSpotOf(Storage)` inside Storage's (the header's bottom line). Fails today: Storage's toggle is drawn at the whole box's top-right corner, on Core's line.
- [x] T039 [A2] RED: Headless UI, `FoldTests.HoverOverALabelLine_ShowsNoIcons`: a chain whose upper level is a type (an open type whose only child is an open nested type with members); hovering its label line leaves `canvas.ShownIcons` empty. Fails today: the hovered type shows its integration point icons.
- [x] T040 [A2] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`, make `Render` skip label lines in the box loop and call a new `DrawLabelLines` after all boxes: for each chain, top to last, a strip in the level's `FillOf`, its kind label and name indented `LabelIndent` per level, its border in its `LookOf` look when not normal, its toggle and (through `MapCanvas.Status.cs` `DrawStatus`) its status marks at the line's right. Draw the chain's last level as an expanded box with the folded header, its own text on the bottom line. Make `ToggleSpotOf` use a label line's spot (and the last level's bottom header line). Add the UI-test hooks `LabelLineSpotOf`, `LabelLineTextOriginOf` and `LabelLineFillOf`.
- [x] T041 [A2] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs` `DrawHoverIcons`, show no icons for a box whose spot is a label line (`Placements.IsLabelLine`).
- [x] T042 [A2] REFACTOR: Move label-line drawing into a partial file `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Folds.cs` if `MapCanvas.cs` grows; re-run `FoldTests`, `ExpandTests` and the UI suite's plan and status tests.
  - *Changed while building:* the label-line drawing went straight into the new partial file `MapCanvas.Folds.cs` during T040, so this step only tidied the hover-icon rule's comment into `ShownIcons`' doc comment.

## Phase 6: A5. A line change starts or undoes a fold (request 5)

**Goal:** hiding, showing, adding or removing a line that ends at a level folds or unfolds it
right away. **Test on its own:** Hide All Connections folds a level a line ended at; Show All
Connections unfolds it.

- [x] T043 [A5] RED: Headless UI, `FoldTests.HideAllConnections_FoldsTheLevelALineEndedAt` in `tests/Apps/VizArchitect.App.Desktop.UiTests/FoldTests.cs`: the Core chain with a line from MiReadContext to MiRead; MiRead has its own box; after View → Hide All Connections, `LabelLineSpotOf(MiRead)` is set. Fails today: a lines change only redraws (`MapCanvas.cs:715`), so the layout keeps the old folds.
  - *Changed while building:* passed as soon as it was written, so it's a **guard test**. Every change to a level's lines (Hide All / Show All Connections, Show Connections To/From, a link added or removed) reloads the whole level, boxes included, and the map already lays out again when the boxes change.
- [x] T044 [A5] RED: Headless UI, `FoldTests.ShowAllConnections_UnfoldsTheLevelTheLineEndsAt`: after hiding, then View → Show All Connections, `LabelLineSpotOf(MiRead)` is null and MiRead's box holds Storage's. Fails today: same reason.
  - *Changed while building:* a **guard test**, for the same reason as T043.
- [x] T045 [A5] RED: Headless UI, guard test, `FoldTests.LineToAMiddleLevel_KeepsItApartAndFoldsTheLevelsBelow`: Core → MiRead → Storage → Data with a line to MiRead; Core and MiRead have their own boxes, and Storage is a label line inside Data's box. Passes once A1 is done; guards OQ4.
- [x] T046 [A5] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`, make `OnLinesChanged` call `MarkPlacementsStale()` instead of only `InvalidateVisual()`.
  - *Changed while building:* not needed, so not built. No code path changes a level's lines without also replacing its boxes (lines change only in `ReplaceLines`, called only from each level's reload right after `ReplaceBoxes`), so the layout already follows line changes. T043 and T044 guard it. The doc changes (T064) leave out "lays out again when the lines change".
- [x] T047 [A5] REFACTOR: Re-run `FoldTests` and the UI suite's connection tests; tidy if needed.
  - *Changed while building:* nothing to tidy: no code changed in this phase.

## Phase 7: A4. Work with one level of a folded box (request 4)

**Goal:** a label line takes clicks, menus, shortcuts and Find as its level's own box; dragging
it moves the whole folded box. **Test on its own:** right-click MiRead's label line and see
MiRead's menu; drag it and see the whole box move.

- [x] T048 [A4] RED: Headless UI, guard test, `FoldTests.RightClickALabelLine_OpensThatLevelsMenu` in `tests/Apps/VizArchitect.App.Desktop.UiTests/FoldTests.cs`: right-click MiRead's label line; the selection is MiRead and `BoxMenu` holds Collapse. Passes once A1 is done (`BoxAt` finds the line).
- [x] T049 [A4] RED: Headless UI, guard test, `FoldTests.DoubleClickALabelLine_OpensThatLevel`: double-click MiRead's line; the breadcrumbs end with MiRead. Passes once A1 is done.
- [x] T050 [A4] RED: Headless UI, guard test, `FoldTests.CtrlE_OnASelectedLevel_CollapsesItAndFoldsAgain`: click Storage's line, press Ctrl+E; Storage is closed, MiRead has its own box (its only child is closed now), and Core is a label line over MiRead. Passes once A1 is done.
- [x] T051 [A4] RED: Headless UI, guard test, `FoldTests.Find_AFoldedLevel_SelectsItAndCentersOnItsLabelLine`: Find MiRead; the selection is MiRead and the view centers on its label line's spot. Passes once A1 is done.
- [x] T052 [A4] RED: Unit, `BoxPlacementsTests.Move_ALabelLine_MovesTheWholeFoldedBox` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/BoxPlacementsTests.cs`: `Move(MiRead, p)` moves Core's, MiRead's and Storage's spots by the same amount. Fails today: a label line has no spot of its own to move, so nothing moves.
- [x] T053 [A4] RED: Unit, `BoxPlacementsTests.MoveAll_TwoLevelsOfOneChain_MovesTheBoxOnce`: `MoveAll([Core, Storage], d)` moves Storage's spot by `d`, not `2d`. Fails today: each key is moved on its own.
  - *Changed while building:* passed as soon as it was written, so it is a guard test. `MoveAll` already skips a box inside another dragged box, and every level of a chain is inside the levels above it.
- [x] T054 [A4] RED: Headless UI, `FoldTests.DragALabelLine_MovesTheWholeFoldedBox`: drag MiRead's line by (100, 50); Storage's spot moves by (100, 50). Fails today: the drag doesn't move the folded box.
- [x] T055 [A4] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/BoxPlacements.cs`, make `Move` and `MoveAll` turn each key into its chain's top (`FoldedChainOf(key)?.Top ?? key`), once per chain. In `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs` `StartDrag` and `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Dragging.cs`, use the same keys.
  - *Changed while building:* only `BoxPlacements.Move` changed: a level of a chain moves the chain's top by the same distance. `MapCanvas` needed no change, because dragging already goes through `MoveAll` → `Move`.
- [x] T056 [A4] REFACTOR: One private `ChainTopOf(key)` in `BoxPlacements`; re-run `BoxPlacementsTests` and `FoldTests`.

## Phase 8: A3. Drop a palette entry on a level of a folded box (request 3)

**Goal:** while planning, a palette entry dropped on a label line lands in that level, and the
line is highlighted while the entry is over it; an existing box dragged over it just moves.
**Test on its own:** with a plan open, drag a palette type over MiRead's line and drop it; the
draft's parent is MiRead.

- [x] T057 [A3] RED: Headless UI, guard test, `FoldTests.PaletteDropOnALabelLine_PutsTheDraftInThatLevel` in `tests/Apps/VizArchitect.App.Desktop.UiTests/FoldTests.cs`: with a plan open, `canvas.DropPaletteItem(type item, MiRead's line center)`; the details panel's draft goes in MiRead. Passes once A1 is done (`DropPaletteItem` uses `BoxAt`).
- [x] T058 [A3] RED: Headless UI, `FoldTests.PaletteDragOverALabelLine_HighlightsThatLine`: `canvas.ShowDropTargetAt(MiRead's line center)`; `canvas.DropTargetKey` is MiRead, and over Storage's inside it's Storage. Fails today: `ShowDropTargetAt` and `DropTargetKey` don't exist.
- [x] T059 [A3] RED: Headless UI, `FoldTests.PaletteDragLeavesTheMap_ClearsTheHighlight`: after `ShowDropTargetAt`, `canvas.ClearDropTarget()` leaves `DropTargetKey` null. Fails today: `ClearDropTarget` doesn't exist.
- [x] T060 [A3] RED: Headless UI, guard test, `FoldTests.DragAnExistingBoxOverALabelLine_OnlyMovesIt`: with a plan open, drag MiReadContext onto Core's line; no plan change is made and MiReadContext stays in Storage. Passes today and after: existing boxes only move (OQ7).
- [x] T061 [A3] GREEN: In `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`, add `ShowDropTargetAt(Point viewPoint)` (sets `DropTargetKey` to `BoxAt`'s key only when it's in a chain, and redraws) and `ClearDropTarget()`; call the first from `OnDragOver` for palette items, and the second from a new `DragDrop.DragLeaveEvent` handler and from `OnDrop`. Draw the drop target's label line in the `BoxLook.Target` look in `DrawLabelLines`.
- [x] T062 [A3] REFACTOR: Re-run `FoldTests` and the UI suite's palette tests; tidy if needed.

## Phase 9: A6. A selection box around a folded box (request 6)

**Goal:** a CTRL+drag selection box around a folded box selects every level and its contents.
**Test on its own:** CTRL+drag around the Core chain's box; all five keys are selected.

- [x] T063 [A6] RED: Headless UI, guard test, `FoldTests.SelectionBoxAroundAFoldedBox_SelectsEveryLevelAndItsContents` in `tests/Apps/VizArchitect.App.Desktop.UiTests/FoldTests.cs`: CTRL+drag from empty space around Storage's spot; the selection holds Core, MiRead, Storage, MiReadContext and User. Passes once A1 is done (D2: every level is a spot inside the area). No GREEN needed.

## Phase 10: Polish

- [x] T064 Update `docs/architecture/services.md`, `docs/architecture/components/vizarchitect-app-desktop/conventions.md` and `docs/architecture/components/vizarchitect-app-desktop/components.md` as `specs/018-fold-single-child-boxes/architecture/doc-changes.md` says.
  - *Changed while building:* left out "lays out again when the lines change" (see T046); folds are worked out each time a level is laid out. Named the `MapCanvas.Folds.cs` partial file and the drop-target members (`ShowDropTargetAt`, `DropTargetKey`, `ClearDropTarget`). Only `Move` redirects to the chain top; `MoveAll` goes through it.
- [x] T065 Run `/mich-docs-init-domain-concept "Folded Box" Map/Code`, then apply the Namespace change from `request.md` **Domain changes** to `docs/domain/map/code/namespace.md`.
  - *Changed while building:* Confluence was skipped: no project space is recorded and earlier concept docs cite none. The inverse "can be drawn in" / "keeps apart" lines were added to Code Folder, Code File, Type, Build Unit, External Package and Integration.
- [x] T066 Run `dotnet test VizArchitect.sln`; every test passes, apart from any noted as already failing in T001.
- [x] T067 Launch the desktop app (the `run` skill) on a system in `sample_systems/`, expand a namespace chain, and check by eye: the folded header, the indents, the gap under every header, and a right-click on a label line.
  - *Changed while building:* no screen or click tool was available, so the real app (real Core, `sample_systems/MiRead` copied to a scratch folder) was driven headless with Skia drawing and screenshotted. On the `MiRead.Data.Storage` build unit, MiRead › Data › Storage folds into one box, indented one step per level, with the gap under the header; right-clicking MiRead's line selects MiRead and opens its menu with Collapse. Seen too: neighbouring top boxes keep their spots and overlap the large expanded box.

## Dependencies

```text
T001
 ├─ A7 (T002–T007)                       independent
 └─ A1 (T008–T035)
     ├─ A2 (T036–T042)
     │   └─ A3 (T057–T062)               uses DrawLabelLines for the highlight
     ├─ A5 (T043–T047)
     ├─ A4 (T048–T056)
     └─ A6 (T063)
Polish (T064–T067) after every action
```

A2, A4, A5 and A6 can go in any order once A1 is done. A3 needs A2's `DrawLabelLines`.

## Parallel examples

- **A7:** T002 and T003 share a file; T004 can be written alongside them.
- **A1:** T008 and T009 in parallel; `BoxFoldingTests` (T012–T018) alongside the `FoldsBoxes`
  tasks (different files); `NestedBoxLayout` (T021–T026) and `BoxPlacements` (T027–T031) in that
  order, since `BoxPlacements` uses the chain layout.
- **After A1:** A4's unit tasks (T052, T053) in `BoxPlacementsTests` alongside A2's UI work in
  `MapCanvas`; A5 (one line in `OnLinesChanged`) alongside either.
- **A3:** T058 and T059 together; T057 and T060 are guard tests that can be written any time
  after A1.

## Implementation strategy

1. **First increment: A7 (header gap).** Small, on its own, visible on every level, and it
   settles the box geometry before the fold work builds on it.
2. **A1 (fold and lay out).** The core of the feature. After it, folded boxes are laid out right
   and clicks, menus, Find and the selection box already work (A4 and A6 guard tests).
3. **A2 (drawing)**, so folded boxes look right: label lines, plan looks, toggles.
4. **A5 (lines)**, so folds follow lines being hidden and shown.
5. **A4 (dragging)**, then **A3 (palette drop highlight)**, then **A6 (guard)**.
6. **Polish:** docs, domain doc, full suite, a look in the real app.

## Summary

| Action | Tasks |
|---|---|
| Setup | 1 |
| A7 Header gap | 6 |
| A1 Fold and lay out | 28 |
| A2 Draw | 7 |
| A5 Line change | 5 |
| A4 Work with a level | 9 |
| A3 Palette drop | 6 |
| A6 Selection box | 1 |
| Polish | 4 |
| **Total** | **67** |

Every test suite has a **When to use** section; none is missing or `TBD`.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking:

- Added T039 and T041 (no hover icons on label lines) and T059 (`DragLeave` clears the
  highlight), which the design's class diagram has but the first draft missed (C2).
- Added T052 and T053 (unit tests for moving a chain), since the move rule is logic in a single
  `Map/` class and the unit suite covers those, not only the UI test (C5).
- Added T033 as a guard test, so the "code levels only" answer has a test (C3, C4).

Rechecked by `/mich-implement` against the task list as built: all five still pass. The tasks
changed while building (T034, T042, T043, T044, T046, T047, T053, T055, T064, T065, T067) each
keep their trace to the design. T046 was dropped because the behavior it would add already holds
(guarded by T043 and T044), and T053 became a guard test ahead of T055. Nothing needed adding.
