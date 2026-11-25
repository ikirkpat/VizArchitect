# Tasks: Map shortcuts and right-click menus

From [request.md](request.md) and [architecture/](architecture/system-architecture.md).

## Test commands

| What | Command |
|---|---|
| Focused test | `dotnet test <test project path> --filter "FullyQualifiedName~<TestClass>.<TestMethod>"` |
| One suite | `dotnet test <test project path>` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Test suites

| Suite | Project(s) | Used here for |
|---|---|---|
| Unit | `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests` | Core's `Changed` event args and `EditComponentChange` IDs; view models; the plain `Map/` classes `MapViewport` and `BoxPlacements` (next to the existing `Map/BoxLayoutTests.cs`) |
| Integration | `tests/Core/VizArchitect.Core.IntegrationTests` | Not used: nothing in Core's `Storage` or `Settings` changes |
| Headless UI | `tests/Apps/VizArchitect.App.Desktop.UiTests` | One main-path test per user action: pan, zoom, drag, right-click menus, Rename dialog, Delete/Backspace, File shortcuts |

Paths below are short: `Desktop/` = `src/Apps/VizArchitect.App.Desktop/`, `Core/` =
`src/Core/VizArchitect.Core/`, `DesktopTests/` = `tests/Apps/VizArchitect.App.Desktop.Tests/`,
`UiTests/` = `tests/Apps/VizArchitect.App.Desktop.UiTests/`, `CoreTests/` =
`tests/Core/VizArchitect.Core.Tests/`.

Before writing code, invoke the `mich-write-code` skill (AGENTS.md).

## Phase 1: Setup

- [ ] T001 Run `dotnet test VizArchitect.sln` and record that every existing test passes before any change.

## Phase 2: Foundational (map draws through a viewport, no scroll bars)

Every map action converts pointer positions to map positions, so this comes first. At the starting
view (zoom 1, no pan) nothing the user sees changes.

- [ ] T002 [P] RED: Unit — `DesktopTests/Map/MapViewportTests.cs` `ToMapPoint_AtTheStartingView_IsTheSamePoint` and `ToScreenPoint_UndoesToMapPoint` (zoom 2, pan (10, 20)). Fails today: `MapViewport` doesn't exist (compile error).
- [ ] T003 [P] RED: Unit — `DesktopTests/Map/MapViewportTests.cs` `Reset_GoesBackToZoomOneAndNoPan`. Fails today: `MapViewport` doesn't exist.
- [ ] T004 GREEN: Create `Desktop/Map/MapViewport.cs` with `Zoom` (starts 1), `Pan` (starts zero), `ToMapPoint(screen)`, `ToScreenPoint(map)`, `Reset()`, and a `Transform` matrix for drawing. Makes T002–T003 pass.
- [ ] T005 RED: Headless UI — `UiTests/MapNavigationTests.cs` `Map_HasNoScrollBarsAndFillsTheMapArea`: open a new system with one component; assert no `ScrollViewer` is an ancestor of the canvas and the canvas's bounds match the map area. Fails today: the canvas sits in a `ScrollViewer` (`Desktop/Views/SystemMapView.axaml:33`).
- [ ] T006 GREEN: In `Desktop/Views/SystemMapView.axaml` remove the `ScrollViewer` and set `ClipToBounds="True"` on the canvas. In `Desktop/Map/MapCanvas.cs`: own a `MapViewport` (exposed read-only as `Viewport` for the UI tests), make `MeasureOverride` take the available size, draw through `context.PushTransform(Viewport.Transform)` in `Render`, hit-test with `Viewport.ToMapPoint` in `OnPointerPressed`, set `Focusable = true` and call `Focus()` on press, and reset the viewport when `Boxes` is set to a new collection. Makes T005 pass.
- [ ] T007 Guard test: Headless UI — run the existing `UiTests/ComponentTests.cs` `AddComponent_ShowsItsBoxOnTheMap` (click on a box still selects it at the starting view). Should pass unchanged.
- [ ] T008 REFACTOR: Tidy `Desktop/Map/MapCanvas.cs` (pointer-to-map conversion in one private method) and `MapViewport.cs`; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`.

## Phase 3: A1 Pan the map ([flow](architecture/vizarchitect-app-desktop/flows/pan-map.md), request 1)

**Goal:** dragging on empty space moves the view; a click that doesn't move only clears the
selection. **Test on its own:** open a system with one box, drag on empty space, check the box's
screen position moved by the drag and nothing became unsaved.

- [ ] T009 [P] [A1] RED: Unit — `DesktopTests/Map/MapViewportTests.cs` `PanBy_MovesTheViewByTheScreenDistance` (at zoom 2, `PanBy((30, 0))` moves a map point's screen position 30 right). Fails today: `PanBy` doesn't exist.
- [ ] T010 [A1] GREEN: Add `PanBy(Vector screenDelta)` to `Desktop/Map/MapViewport.cs`. Makes T009 pass.
- [ ] T011 [A1] RED: Headless UI — `UiTests/MapNavigationTests.cs` `DragOnEmptySpace_PansTheMapAndClearsTheSelection`: select a box, press on empty space, move 50 px right, release; assert the box's screen position (via `canvas.Viewport.ToScreenPoint`) moved 50 px, `SelectedBox` is null, and the title has no new `*`. Fails today: the canvas has no `OnPointerMoved`, so nothing moves.
- [ ] T012 [A1] GREEN: In `Desktop/Map/MapCanvas.cs` start a pan on a left press over empty space (after clearing `SelectedBox`), call `Viewport.PanBy` in `OnPointerMoved` while pressed, stop in `OnPointerReleased`, capture the pointer while panning, and `InvalidateVisual()`. Makes T011 pass.
- [ ] T013 [A1] REFACTOR: Keep the press/move/release state in one small private "drag mode" field in `MapCanvas.cs`; run the desktop unit and UI suites.

## Phase 4: A2 Zoom the map ([flow](architecture/vizarchitect-app-desktop/flows/zoom-map.md), request 3)

**Goal:** the mouse wheel zooms around the pointer between 0.25 and 4; the view stays through map
changes and resets for a new system. **Test on its own:** scroll over a box; the point under the
pointer stays put and the box gets bigger.

- [ ] T014 [P] [A2] RED: Unit — `DesktopTests/Map/MapViewportTests.cs` `ZoomAt_KeepsTheMapPointUnderThePointerInPlace`. Fails today: `ZoomAt` doesn't exist.
- [ ] T015 [P] [A2] RED: Unit — `DesktopTests/Map/MapViewportTests.cs` `ZoomAt_StopsAtTheClosestAndFarthestLimits` (many steps in clamp to 4, many out clamp to 0.25). Fails today: `ZoomAt` doesn't exist.
- [ ] T016 [A2] GREEN: Add `ZoomAt(Point screen, double steps)` to `Desktop/Map/MapViewport.cs`: multiply zoom per step, clamp to [0.25, 4], then adjust `Pan` so `ToMapPoint(screen)` is unchanged. Makes T014–T015 pass.
- [ ] T017 [A2] RED: Headless UI — `UiTests/MapNavigationTests.cs` `MouseWheel_ZoomsAroundThePointer`: wheel up over a box's center; assert `canvas.Viewport.Zoom > 1` and the box center's screen point is unchanged. Fails today: the canvas doesn't handle the wheel.
- [ ] T018 [A2] RED: Headless UI — `UiTests/MapNavigationTests.cs` `Zoom_StaysWhenTheMapChangesAndResetsForAnotherSystem`: zoom in, add a component (through the view model's `AddComponentCommand`), assert zoom unchanged; then File → New system, assert zoom is 1. Fails today: the canvas doesn't zoom, so there is no zoom to keep.
- [ ] T019 [A2] GREEN: Override `OnPointerWheelChanged` in `Desktop/Map/MapCanvas.cs` to call `Viewport.ZoomAt(pointer, args.Delta.Y)` and redraw; mark the event handled. Makes T017–T018 pass.
- [ ] T020 [A2] REFACTOR: Name the zoom step and limits as constants in `MapViewport.cs`; run the desktop unit and UI suites.

## Phase 5: A3 Move a component's box ([flow](architecture/vizarchitect-app-desktop/flows/move-box.md), request 2; D1)

**Goal:** dragging a box moves it; boxes keep their spots through map changes; a new system lays
out all boxes again. **Test on its own:** drag a box, add another component, the dragged box is
still where it was dropped.

- [ ] T021 [P] [A3] RED: Unit — `DesktopTests/Map/BoxPlacementsTests.cs` `Sync_WithNoSpotsYet_LaysOutEveryBoxWithBoxLayout` (positions match `BoxLayout`, offset by the map margin). Fails today: `BoxPlacements` doesn't exist.
- [ ] T022 [P] [A3] RED: Unit — `DesktopTests/Map/BoxPlacementsTests.cs` `Sync_KeepsKnownBoxesWhereTheyAre` (after `Move`, a second `Sync` with an extra key leaves the moved box's bounds unchanged). Fails today: `BoxPlacements` doesn't exist.
- [ ] T023 [P] [A3] RED: Unit — `DesktopTests/Map/BoxPlacementsTests.cs` `Sync_ForgetsBoxesThatAreGone` and `BoxAt_FindsTheBoxUnderAMapPoint`. Fails today: `BoxPlacements` doesn't exist.
- [ ] T024 [P] [A3] RED: Unit — `DesktopTests/Map/BoxPlacementsTests.cs` `Sync_PlacesBoxesWithoutASpotBelowTheOthers` (some keys placed, one new key with no right-click spot or previous key: it's laid out and put below the placed boxes, not overlapping). Fails today: `BoxPlacements` doesn't exist.
- [ ] T025 [A3] GREEN: Create `Desktop/Map/BoxPlacements.cs` with `Sync(IReadOnlyList<ComponentBoxViewModel>)`, `Move(key, topLeft)`, `BoundsOf(key)`, `BoxAt(mapPoint)`, `Clear()`, and `All` (key → `Rect`), using `BoxLayout` for boxes without a spot. Makes T021–T024 pass.
- [ ] T026 [A3] RED: Headless UI — `UiTests/MapNavigationTests.cs` `DragABox_MovesItAndItStaysWhenAnotherComponentIsAdded`: drag a box 80 px right; assert it's selected and its `LaidOutBoxes` bounds moved 80 map units; add a component; assert the dragged box's bounds are unchanged and the title's `*` came only from the add. Fails today: a drag on a box does nothing and every change re-runs the layout (`Desktop/Map/MapCanvas.cs:152`).
- [ ] T027 [A3] GREEN: In `Desktop/Map/MapCanvas.cs` replace `LayOutBoxes` with a `BoxPlacements`: on a `Boxes` collection change mark placements stale and sync once before the next measure/render (so `ReloadBoxes`' clear-and-refill syncs once); a new `Boxes` collection calls `Clear()`; `LaidOutBoxes` returns `placements.All`; a left press on a box selects it and starts a box drag, which calls `placements.Move` once the pointer has moved past a few pixels. Makes T026 pass.
- [ ] T028 [A3] Guard test: Headless UI — run `UiTests/MapNavigationTests.cs` `DragOnEmptySpace_PansTheMapAndClearsTheSelection` and `UiTests/ComponentTests.cs` `AddComponent_ShowsItsBoxOnTheMap`; both still pass.
- [ ] T029 [A3] REFACTOR: Remove dead layout code from `MapCanvas.cs`; keep drawing, input and placement calls in separate private methods; run the desktop unit and UI suites.

## Phase 6: A4 Right-click empty space → Add component ([flow](architecture/vizarchitect-app-desktop/flows/map-right-click-add-component.md), request 7)

**Goal:** right-clicking empty space clears the selection and opens a menu with only Add
component; the new box appears at the right-click spot; the Add component button is gone.
**Test on its own:** right-click empty space, pick Add component, confirm the dialog, find the new
box's top-left at the right-click map point.

- [ ] T030 [P] [A4] RED: Unit — `DesktopTests/Map/BoxPlacementsTests.cs` `Sync_PutsTheFirstNewBoxAtTheRightClickSpot` (and the spot is used once: a second new key gets the "below the others" placement). Fails today: `PlaceNextNewAt` doesn't exist.
- [ ] T031 [P] [A4] RED: Unit — `DesktopTests/Map/BoxPlacementsTests.cs` `ForgetRightClickSpot_StopsTheNextNewBoxUsingIt`. Fails today: `ForgetRightClickSpot` doesn't exist.
- [ ] T032 [A4] GREEN: Add `PlaceNextNewAt(mapPoint)` and `ForgetRightClickSpot()` to `Desktop/Map/BoxPlacements.cs` and use the spot in `Sync` for the first new key. Makes T030–T031 pass.
- [ ] T033 [A4] RED: Headless UI — `UiTests/MapMenuTests.cs` `RightClickEmptySpace_AddComponent_PutsTheBoxWhereYouClicked`: select a box, right-click empty space; assert `SelectedBox` is null and the map menu is open with exactly one item, Add component; click it, answer the scripted `ComponentDialogViewModel`; assert the new box's top-left in `LaidOutBoxes` is the right-click map point. Fails today: right-click only selects/clears and no menu exists.
- [ ] T034 [A4] GREEN: Add `MapMenu` (`ContextMenu?`) styled property to `Desktop/Map/MapCanvas.cs`; on a right press over empty space clear `SelectedBox`, call `placements.PlaceNextNewAt(Viewport.ToMapPoint(p))` and open `MapMenu`; on any later left press call `ForgetRightClickSpot()`. In `Desktop/Views/SystemMapView.axaml` set `MapMenu` with one `MenuItem` (`x:Name="AddComponentMenuItem"`, `MapText.AddComponent`, `AddComponentCommand`) and expose the menu item name as a constant in `SystemMapView.axaml.cs`. Makes T033 pass.
- [ ] T035 [A4] Remove the Add component button from `Desktop/Views/SystemMapView.axaml` and `AddComponentButtonName` from `SystemMapView.axaml.cs`; update every UI test that used that button (`UiTests/ComponentTests.cs` and any other file found by `grep -rn AddComponentButtonName tests`) to add components through `MapMenu` or the view model command; run the UI suite.
- [ ] T036 [A4] REFACTOR: Share a "right-click at a map point" helper inside `UiTests/MapMenuTests.cs`; tidy right-press handling in `MapCanvas.cs`; run the desktop unit and UI suites.

## Phase 7: A5 Right-click a component → Edit, Rename, Remove ([flow](architecture/vizarchitect-app-desktop/flows/component-right-click-menu.md), request 8; D2, D4)

**Goal:** right-clicking a box selects it and opens Edit, Rename and Remove; Rename opens an ID
and name dialog; a box keeps its spot when its ID changes; the Edit and Remove component buttons
are gone. **Test on its own:** right-click a box, Rename it with a new ID, the box keeps its spot
and the title gets `*`.

Core: the `Changed` event says what changed (D2).

- [ ] T037 [P] [A5] RED: Unit — `CoreTests/Editing/OpenSystemTests.cs` `Apply_RaisesChangedWithTheAppliedChange`. Fails today: `Changed` is a plain `EventHandler` with `EventArgs.Empty` (`Core/Editing/OpenSystem.cs:49`, `:146`).
- [ ] T038 [P] [A5] RED: Unit — `CoreTests/Editing/OpenSystemTests.cs` `Save_RaisesChangedWithNoChange` and `SetMachineCodeLocation_RaisesChangedWithNoChange`. Fails today: `SystemChangedEventArgs` doesn't exist.
- [ ] T039 [P] [A5] RED: Unit — `CoreTests/Editing/Changes/ComponentChangeTests.cs` `EditComponentChange_ExposesItsCurrentAndNewId`. Fails today: `CurrentId` and `Id` are private fields.
- [ ] T040 [A5] GREEN: Add `Core/Editing/SystemChangedEventArgs.cs` (`Change: ISystemChange?`); change `OpenSystem.Changed` to `EventHandler<SystemChangedEventArgs>` and pass the change from `Apply` and null from `Save` and the code location methods; expose `CurrentId` and `Id` on `Core/Editing/Changes/EditComponentChange.cs`; update the handlers in `Desktop/ViewModels/MainWindowViewModel.cs` and `SystemMapViewModel.cs` to the new signature. Makes T037–T039 pass.
- [ ] T041 [A5] REFACTOR: Tidy `OpenSystem.cs` (one private `RaiseChanged(change)`); run `dotnet test tests/Core/VizArchitect.Core.Tests` and the desktop unit suite.

View models: the new box's `PreviousKey` and the Rename dialog (D4).

- [ ] T042 [P] [A5] RED: Unit — `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `EditComponent_ThatChangesTheId_GivesTheNewBoxThePreviousKey` (and a box whose ID didn't change has a null `PreviousKey`). Fails today: `ComponentBoxViewModel` has no `PreviousKey`.
- [ ] T043 [P] [A5] RED: Unit — `DesktopTests/ViewModels/RenameComponentDialogViewModelTests.cs` `Confirm_ChangesTheIdAndNameAndKeepsTheDescription`. Fails today: `RenameComponentDialogViewModel` doesn't exist.
- [ ] T044 [P] [A5] RED: Unit — `DesktopTests/ViewModels/RenameComponentDialogViewModelTests.cs` `Confirm_WithATakenNameOrBadId_StaysOpenWithTheReason` and `Fields_StartWithTheComponentsIdAndName`. Fails today: `RenameComponentDialogViewModel` doesn't exist.
- [ ] T045 [P] [A5] RED: Unit — `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `RenameComponent_OpensTheRenameDialogForTheSelectedBox` and `RenameComponent_IsDisabledWithNothingSelected`. Fails today: `RenameComponentCommand` doesn't exist.
- [ ] T046 [A5] GREEN: Add `PreviousKey` (constructor parameter, default null) to `Desktop/ViewModels/ComponentBoxViewModel.cs`; in `SystemMapViewModel.ReloadBoxes` read `args.Change as EditComponentChange` and set `PreviousKey = CurrentId.Value` on the box for `Id` when the two differ. Makes T042 pass.
- [ ] T047 [A5] GREEN: Create `Desktop/ViewModels/RenameComponentDialogViewModel.cs` deriving `RuleCheckedDialogViewModel` with `Title` (`DialogText.RenameComponentTitle`), `[ObservableProperty]` `IdText` and `Name`, and `Accept()` applying `EditComponentChange(currentId, ItemId.Parse(IdText), Name, currentDescription)`; add `DialogText.RenameComponentTitle` = "Rename component" to `Desktop/Text/DialogText.cs`. Makes T043–T044 pass.
- [ ] T048 [A5] GREEN: Add `[RelayCommand(CanExecute = nameof(HasSelectedBox))] RenameComponent` to `Desktop/ViewModels/SystemMapViewModel.cs` that shows a `RenameComponentDialogViewModel` for the selected component; add `[NotifyCanExecuteChangedFor(nameof(RenameComponentCommand))]` on `selectedBox`. Makes T045 pass.
- [ ] T049 [A5] REFACTOR: Share the "selected component" lookup between Edit, Rename and Remove in `SystemMapViewModel.cs`; run the desktop unit suite.

Map and window: the box keeps its spot, the menu and the dialog window.

- [ ] T050 [P] [A5] RED: Unit — `DesktopTests/Map/BoxPlacementsTests.cs` `Sync_GivesABoxWithAPreviousKeyThatKeysSpot`. Fails today: `Sync` ignores `PreviousKey`.
- [ ] T051 [A5] GREEN: In `Desktop/Map/BoxPlacements.cs` `Sync`, before other rules, give a new key whose `PreviousKey` has a spot that spot. Makes T050 pass.
- [ ] T052 [A5] RED: Headless UI — `UiTests/ComponentMenuTests.cs` `RightClickABox_Rename_ChangesIdAndNameAndKeepsItsSpot`: drag a box somewhere, right-click it; assert it's selected and the box menu shows Edit, Rename, Remove; click Rename, answer the scripted `RenameComponentDialogViewModel` with a new ID and name; assert the box with the new key has the dragged spot and the new name, and the title starts with `*`. Fails today: no box menu, no rename dialog, and `AvaloniaDialogService` has no window for it.
- [ ] T053 [A5] RED: Headless UI — `UiTests/ComponentMenuTests.cs` `RightClickABox_Edit_OpensTheEditDialog` and `RightClickABox_Remove_AsksThenRemovesTheBox`. Fails today: no box menu.
- [ ] T054 [A5] RED: Headless UI — `UiTests/ComponentMenuTests.cs` `RenameDialog_ShowsOnlyIdAndName`: show the real `RenameDialog` through `AvaloniaDialogService`; assert it has two text boxes and the title "Rename component". Fails today: `RenameDialog` doesn't exist.
- [ ] T055 [A5] GREEN: Create `Desktop/Views/RenameDialog.axaml(.cs)` inheriting `RuleCheckedDialog` (ID and name boxes, error text, OK/Cancel, same layout as `ItemDetailsDialog`); add the `RenameComponentDialogViewModel` → `RenameDialog` branch in `Desktop/Dialogs/AvaloniaDialogService.cs` `CreateDialogFor`. Makes T054 pass.
- [ ] T056 [A5] GREEN: Add `BoxMenu` (`ContextMenu?`) styled property to `Desktop/Map/MapCanvas.cs`; on a right press over a box set `SelectedBox` to it and open `BoxMenu`. In `Desktop/Views/SystemMapView.axaml` set `BoxMenu` with Edit, Rename, Remove items (named, constants in `SystemMapView.axaml.cs`) bound to `EditComponentCommand`, `RenameComponentCommand`, `RemoveComponentCommand`; in `Desktop/Text/MapText.cs` add `RenameComponent` = "Rename" and change `EditComponent` to "Edit" and `RemoveComponent` to "Remove". Makes T052–T053 pass.
- [ ] T057 [A5] Remove the Edit component and Remove component buttons from `Desktop/Views/SystemMapView.axaml` and `EditComponentButtonName`/`RemoveComponentButtonName` from `SystemMapView.axaml.cs`; move every UI test that used them (`grep -rn "EditComponentButtonName\|RemoveComponentButtonName" tests`) to the box menu; run the UI suite.
- [ ] T058 [A5] REFACTOR: Share right-press hit-testing between the two menus in `MapCanvas.cs`; share window setup helpers within `UiTests/ComponentMenuTests.cs`; run the desktop unit and UI suites.

## Phase 8: A6 Remove with Delete or Backspace ([flow](architecture/vizarchitect-app-desktop/flows/keyboard-remove.md), request 9)

**Goal:** with a box selected, Delete or Backspace asks, then removes it; with nothing selected,
nothing happens. **Test on its own:** click a box, press Delete, confirm, the box is gone.

- [ ] T059 [A6] RED: Headless UI — `UiTests/KeyboardTests.cs` `DeleteKey_OnASelectedBox_AsksThenRemovesIt` and `BackspaceKey_OnASelectedBox_AsksThenRemovesIt` (queue a "confirm" answer in `ScriptedDialogService`; click the box, `window.KeyPress(Key.Delete …)`; assert the box is gone and the question named it). Fails today: no key bindings on the map.
- [ ] T060 [A6] RED: Headless UI — `UiTests/KeyboardTests.cs` `DeleteKey_WithNothingSelected_DoesNothing` (no question asked, boxes unchanged). Guard test once T061 lands; today it passes because no binding exists, so mark it a **guard test**.
- [ ] T061 [A6] GREEN: Add `UserControl.KeyBindings` to `Desktop/Views/SystemMapView.axaml`: `Delete` and `Back` → `RemoveComponentCommand`. Makes T059 pass and T060 still pass.
- [ ] T062 [A6] REFACTOR: Tidy `UiTests/KeyboardTests.cs` setup; run the UI suite.

## Phase 9: A7 New, Open, Save with the keyboard ([flow](architecture/vizarchitect-app-desktop/flows/keyboard-file-shortcuts.md), request 4, 5, 6)

**Goal:** Ctrl (Cmd on macOS) + N, O, S do what their File items do, and the menu shows them.
**Test on its own:** with unsaved work, press Ctrl+S; the scripted folder picker is asked and the
title loses `*`.

- [ ] T063 [P] [A7] RED: Headless UI — `UiTests/KeyboardTests.cs` `CommandS_SavesLikeFileSave` (new system, queue a save folder, press the platform command key + S, assert title has no `*`) and `CommandS_WithNothingToSave_DoesNothing` (no picker asked). Fails today: no hot keys.
- [ ] T064 [P] [A7] RED: Headless UI — `UiTests/KeyboardTests.cs` `CommandO_OpensLikeFileOpen` and `CommandN_StartsANewSystemLikeFileNew` (each with unsaved work asks Save/Discard/Cancel first). Fails today: no hot keys.
- [ ] T065 [P] [A7] RED: Headless UI — `UiTests/MainWindowTests.cs` `FileMenu_ShowsTheShortcutsOnNewOpenAndSave` (each item's `InputGesture` uses the platform command modifier with N, O, S). Fails today: no gestures set.
- [ ] T066 [A7] GREEN: In `Desktop/Views/MainWindow.axaml.cs` constructor, read `PlatformSettings?.HotkeyConfiguration.CommandModifiers` (fallback `KeyModifiers.Control`) and set `HotKey` and `InputGesture` on the New system, Open system and Save menu items to that modifier + N, O, S. Makes T063–T065 pass.
- [ ] T067 [A7] REFACTOR: Move the gesture setup into one private method in `MainWindow.axaml.cs`; run the UI suite.

## Phase 10: A8 Edit system and Code location buttons stay ([flow](architecture/vizarchitect-app-desktop/flows/system-buttons.md), request 10)

**Goal:** only the component buttons went away. **Test on its own:** the two system buttons are
still there and work.

- [ ] T068 [A8] Guard test: Headless UI — run the existing `UiTests/SystemDetailsTests.cs` and `UiTests/CodeLocationTests.cs`; they should pass unchanged. Then add `UiTests/MapMenuTests.cs` `ButtonRow_HasOnlyEditSystemAndCodeLocation` (**guard test**: passes once T035 and T057 removed the other buttons).

## Phase 11: Polish

- [ ] T069 [P] Apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, `components.md`, `component-diagram.md`, `README.md`.
- [ ] T070 [P] Apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/modules/VizArchitect.Core.md`.
- [ ] T071 [P] Update the **UI** bullet of `docs/domain/map/component.md` ("In code") to name the right-click menus, `RenameComponentDialogViewModel` and `RenameDialog`, and `MapCanvas`/`BoxPlacements`; no rule changes.
- [ ] T072 Remove any `MapText` constant or `SystemMapView` name constant no longer used (`grep` each); run `dotnet build VizArchitect.sln` with warnings as errors as the project already does.
- [ ] T073 Run `dotnet test VizArchitect.sln`; every suite passes.
- [ ] T074 Run the app (`/run`) and check by hand: pan, zoom around the pointer, drag a box, right-click menus, Rename, Delete/Backspace, Ctrl/Cmd+N/O/S, scroll bars gone.

## Dependencies

```text
Setup → Foundational → A1 Pan → A2 Zoom → A3 Move box → A4 Map menu → A5 Component menu
                     ↘ A6 Delete/Backspace (needs Foundational's canvas focus; tests use
                        the view model to add boxes until A4 lands)
                     ↘ A7 File shortcuts (independent of the map)
A4 + A5 → A8 (guard on the button row) → Polish
```

- A1 before A2 and A3: they share the canvas's press/move/release handling.
- A3 before A4 and A5: both rely on `BoxPlacements`.
- A5's Core part (T037–T041) can start any time after Setup.

## Parallel examples

- **Foundational:** T002 and T003 (same new test file, written together), then T005 while T004 is
  built.
- **A1:** T009 while T011 is written.
- **A2:** T014 and T015 together.
- **A3:** T021–T024 together (one test file).
- **A4:** T030 and T031 together.
- **A5:** T037, T038, T039 (Core), T042–T045 (desktop view models) and T050 (map) are all
  independent RED tasks.
- **A7:** T063–T065 together; A7 as a whole can run alongside A1–A5.
- **Polish:** T069, T070, T071 together.

## Implementation strategy

1. **Smallest useful increment:** Setup, Foundational, A7 (File shortcuts). Shippable on its own
   and touches nothing in the map's input handling.
2. Then A1 and A2: the map can be moved around and zoomed.
3. Then A3: boxes can be arranged and stay put.
4. Then A4 and A5 together with the toolbar removal: the right-click menus replace the buttons.
   Don't ship A4 without A5, or Edit/Remove would only be reachable through buttons that A5
   removes in the same release.
5. Then A6, A8, Polish.

## Summary

| Action | Tasks |
|---|---|
| Setup | 1 |
| Foundational | 7 |
| A1 Pan | 5 |
| A2 Zoom | 7 |
| A3 Move box | 9 |
| A4 Map menu | 7 |
| A5 Component menu | 22 |
| A6 Delete/Backspace | 4 |
| A7 File shortcuts | 5 |
| A8 System buttons | 1 |
| Polish | 6 |
| **Total** | **74** |

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking:**
- C2: `MapViewport.ToScreenPoint` and `MapCanvas.Viewport` weren't in the class diagram but the UI
  tests need them to find a box's screen spot after pan or zoom; added them in T002/T004/T006 as
  test-facing additions of the D3 option.
- C2: `BoxPlacements.ForgetRightClickSpot` added (T031–T032) so a cancelled Add doesn't leave a
  stale spot, as the architecture's add flow says ("next press forgets the spot").
- C4: removing the toolbar buttons (T035, T057) breaks existing UI tests that used them; added the
  test migration to those tasks rather than leaving the suite red.
- C5: A6's "nothing selected" test passes today; marked it a guard test (T060). A8 is guard-only.
- C5: the Unit suite's When to use names Core classes and view models but not the plain `Map/`
  classes; following the existing `Map/BoxLayoutTests.cs`, `MapViewport` and `BoxPlacements` get
  unit tests there.
