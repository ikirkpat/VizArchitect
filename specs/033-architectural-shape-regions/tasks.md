# Tasks: Organize the map by architectural shape, with regions

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (decisions D1–D8).

**Test commands**

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test <project> --filter "FullyQualifiedName~<Class>.<Test>"` |
| One project | `dotnet test tests/Core/VizArchitect.Core.Tests` (the others are below) |
| Performance (Release, on demand) | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites, from each suite's **When to use**: **unit** (logic in one Core, Domain.Common, desktop or
command-line class), **integration** (Core `Storage/`), **UI** (each user action that changes a menu, a
dialog or what the map shows) and **performance** (operations that could slow large systems). The
**release** suite isn't needed: the new package is packaged normally by `dotnet build`. Test names follow
`Method_WhatHappens` with `// Given / // When / // Then`. A test class or file that doesn't exist yet is
created by the first task that names it.

| Short name | Path |
|---|---|
| **Core**, **Api**, **Common** | `src/Core/VizArchitect.Core/`, `src/Core/VizArchitect.Core.Api/`, `src/Core/VizArchitect.Domain.Common/` |
| **Desktop**, **Cli** | `src/Apps/VizArchitect.App.Desktop/`, `src/Apps/VizArchitect.App.Cli/` |
| **CoreTests**, **CoreIT** | `tests/Core/VizArchitect.Core.Tests/`, `tests/Core/VizArchitect.Core.IntegrationTests/` |
| **DeskTests**, **UiTests** | `tests/Apps/VizArchitect.App.Desktop.Tests/`, `tests/Apps/VizArchitect.App.Desktop.UiTests/` |
| **CliTests**, **Fakes** | `tests/Apps/VizArchitect.App.Cli.Tests/`, `tests/Apps/VizArchitect.App.Fakes/` |

In a task, a file with no folder is in the folder named just before it, or the one it already lives in.
Every GREEN task that adds an `IOpenSystem` member also documents its exceptions.

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` and note any test already failing, so later RED tasks aren't confused with old failures.
- [x] T002 Add `Avalonia.Controls.ColorPicker` (the same version as `Avalonia`, 12.2.0) to `Directory.Packages.props` and `Desktop/VizArchitect.App.Desktop.csproj`, and its Fluent styles to `Desktop/App.axaml` (D4). If that version doesn't exist or doesn't start, stop and ask. Run `dotnet build VizArchitect.sln` and `UiTests`.
- [x] T003 Add the shared names, documented, no behavior: `Common/RegionShape.cs` (`Rectangle, Circle, Oval, Triangle, Hexagon, Octagon`); `Region` and `RegionPlacement` in `Common/ItemKind.cs`; `PlacedInRegion, TakenOutOfRegion, PutInMiddle, TakenOutOfMiddle, MadeSubRegion, Reordered, SharedEqually, Arranged, LayoutReset` in `Common/ChangeAction.cs`; `DependsOn, ResultsInCalls` in `Common/IntegrationIcon.cs`. Fix every `switch` the build flags without changing what it does. Run the full suite.
- [x] T004 Pure refactor: rename `Core/Systems/GroupHome.cs` to `MapLevelKey.cs` and `Core/Storage/GroupHomeFileDocument.cs` to `MapLevelKeyFileDocument.cs`, keeping the JSON the same, and update every use. Run `CoreTests` and `CoreIT`.

## Phase 2: Foundational

Two independent tracks. **Track M (map math)** needs only `RegionShape` and carries the biggest risk, so do it
first and look at the result (T039) before building on it. **Track C (Core)** gives every action the
region itself.


### Track M: outlines, onions and slices

- [x] T005 RED (unit): `RegionOutlineTests.Contains_ForEachShape_IsTrueInsideAndFalseInTheCornersItLeavesOut` in `DeskTests/Map/RegionOutlineTests.cs`. Fails: no `RegionOutline`.
- [x] T006 RED (unit): `RegionOutlineTests.Contains_InAHollowRegionsMiddle_IsFalse` in `DeskTests/Map/RegionOutlineTests.cs`. Fails: no `RegionOutline`.
- [x] T007 RED (unit): `RegionOutlineTests.SmallestAround_ForEachShape_HoldsAllItsContents` in `DeskTests/Map/RegionOutlineTests.cs`. Fails: no `RegionOutline`.
- [x] T008 RED (unit): `RegionOutlineTests.EdgeToward_ASpotOutside_IsOnTheOutline` in `DeskTests/Map/RegionOutlineTests.cs`. Fails: no `RegionOutline`.
- [x] T009 RED (unit): `RegionOutlineTests.Circle_WithDifferentWidthAndHeight_UsesTheLarger` in `DeskTests/Map/RegionOutlineTests.cs`. Fails: no `RegionOutline`.
- [x] T010 GREEN: Add `Desktop/Map/RegionOutline.cs`: a closed outline for the six shapes, solid or hollow (its middle may have another shape and angle), with `Contains`, `SmallestAround`, `EdgeToward` and `NameSpot`. Map units, no controls.
- [x] T011 REFACTOR: Keep one description per shape, with no `switch` repeated per method. Re-run `DeskTests`.
- [x] T012 RED (unit): `RegionGeometryTests.PlaceOnMap_InATurnedParent_AddsOffsetsOuterToInner` in `DeskTests/Map/RegionGeometryTests.cs`. Fails: no `RegionGeometry` (D3: (100, 0) in a parent at (400, 300) turned 90° is (400, 400)).
- [x] T013 RED (unit): `RegionGeometryTests.OffsetFrom_UndoesPlaceOnMap` in `DeskTests/Map/RegionGeometryTests.cs`. Fails: no `RegionGeometry`.
- [x] T014 GREEN: Add `Desktop/Map/RegionGeometry.cs` with `PlaceOnMap`, `OffsetFrom` and `Turn` (degrees, clockwise).
- [x] T015 REFACTOR: Re-run `DeskTests`.
- [x] T016 RED (unit): `RegionSlicerTests.SlicesOf_EqualShares_HaveEqualAreaInALongRectangle` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T017 RED (unit): `RegionSlicerTests.SlicesOf_StartAtTheTopAndGoClockwiseInOrder` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T018 RED (unit): `RegionSlicerTests.SlicesOf_AHollowRegion_LeavesTheMiddleOut` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T019 RED (unit): `RegionSlicerTests.SlicesOf_WithNoShare_TakesOnlyWhatItNeedsAndLeavesFreeSpaceLast` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T020 RED (unit): `RegionSlicerTests.SlicesOf_WhenAShareIsTooSmallForItsNeeds_GrowsSoSharesKeepTheirProportions` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T021 RED (unit): `RegionSlicerTests.SlicesOf_WhenNeedsDontFit_SaysHowMuchTheRegionMustGrow` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T022 RED (unit): `RegionSlicerTests.SlicesOf_ASlice_CutsItIntoNarrowerSlices` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T023 RED (unit): `RegionSlicerTests.ShareAt_ABorderDraggedPastItsNeeds_StopsThere` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: no `RegionSlicer`.
- [x] T024 GREEN: Add `Desktop/Map/RegionSlicer.cs`: `SlicesOf(outline, order, shares, needs)` cuts by area from the center; `ShareAt(border, pointer)`. Let `RegionOutline` describe a slice too.
- [x] T025 REFACTOR: Name each step of the share rules. Re-run `DeskTests`.
- [x] T026 RED (unit): `OnionLayoutTests.SizeLayers_GivesTouchingLayersOneSharedEdge` in `DeskTests/Map/OnionLayoutTests.cs`. Fails: no `OnionLayout`.
- [x] T027 RED (unit): `OnionLayoutTests.SizeLayers_WhenABandIsTooThin_MovesItsOuterEdgeAndTheLayersAroundIt` in `DeskTests/Map/OnionLayoutTests.cs`. Fails: no `OnionLayout`.
- [x] T028 RED (unit): `OnionLayoutTests.SizeLayers_WithACircleInAHexagon_GivesTheMiddleTheCirclesShape` in `DeskTests/Map/OnionLayoutTests.cs`. Fails: no `OnionLayout`.
- [x] T029 GREEN: Add `Desktop/Map/OnionLayout.cs` with `SizeLayers`, from the inside out.
- [x] T030 REFACTOR: Re-run `DeskTests`.
- [x] T031 RED (unit): `RegionLayoutTests.PlaceContents_InABand_KeepsEveryBoxInsideItWithNoOverlaps` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: no `RegionLayout`.
- [x] T032 RED (unit): `RegionLayoutTests.PlaceContents_InASlice_KeepsEveryBoxInsideItWithNoOverlaps` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: no `RegionLayout`.
- [x] T033 RED (unit): `RegionLayoutTests.FittedSize_OnceTurned_IsTheSameAtEveryAngle` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: no `RegionLayout`.
- [x] T034 RED (unit): `RegionLayoutTests.PlaceContents_WhenTurned_TurnsPlacesButKeepsBoxesUpright` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: no `RegionLayout`.
- [x] T035 RED (unit): `RegionLayoutTests.PlaceContents_WithSubRegions_PutsPlacedNodesAndFreeRegionsInTheFreeSpace` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: no `RegionLayout`.
- [x] T036 RED (unit): `RegionLayoutTests.FittedSize_IsNeverSmallerThanTheContentsWhateverSizeWasSaved` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: no `RegionLayout`.
- [x] T037 GREEN: Add `Desktop/Map/RegionLayout.cs`: `PlaceContents` and `FittedSize`, measuring each box by the circle around it; rows that follow the curve in a band, wide end first in a slice; uses `OnionLayout` and `RegionSlicer`.
- [x] T038 REFACTOR: Keep solid, band and slice placement in separate methods. Re-run `DeskTests`.
- [x] T039 Look before going on: draw a hollow circle with eight sub-regions of one to six boxes, the same as a long rectangle, and a three-layer onion, to PNG files in the scratch folder with a throwaway headless script (not committed). Show them to the user and get an OK on how they look. Fix `RegionSlicer` and `RegionLayout` test-first if it isn't good enough.
  - **Changed after the first look** (Q39 to Q42): solid rectangles are cut into rectangles, solid regions pack
    tightly until they're turned, shares always keep their proportions, and fills are very light. Also found
    in the pictures and fixed: speed, names at the bottom of a band, a tiny empty middle, and a low wide layer
    that grew both ways. T020 and T033 were renamed to match.
- [x] T039a RED (unit): `RegionSlicerTests.SlicesOf_ASolidRectangle_CutsItAcrossItsLongerSide` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: rectangles are cut from the center.
- [x] T039b RED (unit): `RegionLayoutTests.FittedSize_OfASolidRegionThatIsntTurned_IsTighterThanATurnedOne` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: room is always measured with circles.
- [x] T039c RED (unit): `RegionLayoutTests.PlaceContents_WithEqualShares_MakesEveryPartEqual` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: fuller sub-regions take room from emptier ones.
- [x] T039d GREEN: Change `RegionOutline.cs`, `RegionSlicer.cs` and `RegionLayout.cs` to pass T039a to T039c.
- [x] T039e REFACTOR: Remove what the old share rule leaves unused. Re-run `DeskTests`, then draw the pictures again.
  - **Changed after the second look:** rectangles go left to right with a new line after every three, whichever
    side is longer, and fills are lighter still. T039a was replaced by T039f.
- [x] T039f RED (unit): `RegionSlicerTests.SlicesOf_ASolidRectangle_PutsThreeInALineThenStartsANewOne`, `SlicesOf_ASolidRectangle_PutsFreeSpaceAfterTheLastOne` and `ShareAt_TheBorderBetweenTwoLines_ResizesBothLinesAndKeepsTheirProportions` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: rectangles are cut across their longer side, in one line.
- [x] T039g GREEN: Cut solid rectangles in lines of three in `RegionSlicer.cs`, `RegionOutline.cs` and `RegionLayout.cs`.
- [x] T039h REFACTOR: Re-run `DeskTests`, then draw the pictures again.


### Track C: the region in Core

- [x] T040 RED (unit): `RegionColorTests.Parse_TakesSixHexDigitsAndRefusesAnythingElse` in `CoreTests/Systems/RegionColorTests.cs`. Fails: no `RegionColor`.
- [x] T041 GREEN: Add `Common/RegionColor.cs`: a `sealed record` with `Parse("#RRGGBB")`, throwing `DomainRuleException`.
- [x] T042 REFACTOR: Re-run `CoreTests`.
- [x] T043 [P] RED (unit): `CodeOwnerTests.ForRegion_IsARegionAndNothingElse` in `CoreTests/Systems/CodeOwnerTests.cs`. Fails: no `ForRegion`.
- [x] T044 [P] RED (unit): `PlacedNodeTests.ForPackage_IsTheSameForEveryVersion` in `CoreTests/Systems/PlacedNodeTests.cs`. Fails: no `PlacedNode`.
- [x] T045 GREEN: Add `ForRegion`, `ForExternalSystem` and `ForSystem` to `Core/Systems/CodeOwner.cs`, `ForRegion` to `Core/Systems/LinkEnd.cs`, and `ForWorld` to `Core/Systems/MapLevelKey.cs`. Add `Core/Systems/PlacedNode.cs` (component, build unit, external system, package by name, package group, code item).
- [x] T046 REFACTOR: Check every `CodeOwner` and `LinkEnd` branch still reads clearly. Re-run `CoreTests`.
- [x] T047 [P] RED (unit): `SoftwareSystemRegionTests.AddRegion_WithIdNameShapeAndColor_HoldsTheRegionAndItsHomeLevel` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `AddRegion`.
- [x] T048 RED (unit): `SoftwareSystemRegionTests.AddRegion_WithATakenIdOrNameIgnoringCase_Throws` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `AddRegion`.
- [x] T049 RED (unit): `SoftwareSystemRegionTests.AddRegion_WithABlankName_Throws` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `AddRegion`.
- [x] T050 RED (unit): `SoftwareSystemRegionTests.AddRegion_InsideAnother_SetsItsParent` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `AddRegion`.
- [x] T051 [P] RED (unit): `SoftwareSystemCopyTests.Copy_KeepsRegions` in `CoreTests/Systems/SoftwareSystemCopyTests.cs`. Fails: `Copy` has no regions.
- [x] T052 [P] RED (unit): `SoftwareSystemTests.Restore_WithRegions_GoesThroughTheSameRules` in `CoreTests/Systems/SoftwareSystemTests.cs`. Fails: `Restore` takes no regions.
- [x] T053 GREEN: Add `Core/Systems/Region.cs` (ID, name, description, shape, `IsHollow`, color, `ParentId`, `MiddleRegionId`, `SubRegionNumber`, nodes, arrangements, home), `Core/Systems/RegionArrangement.cs` (level, center, rotation, size, middle size, place, share; all optional but the level) and `Core/Systems/SoftwareSystem.Regions.cs` with `Regions` and `AddRegion`. Add regions to `Copy` and `Restore` in `SoftwareSystem.cs`.
- [x] T054 REFACTOR: Share the unique ID and name checks with package groups if they repeat. Re-run `CoreTests`.
- [x] T055 Add the Api types, documented, no behavior: `Api/RegionDto.cs`, `RegionPlacementOnLevelDto.cs`, `RegionArrangementDto.cs`, `RegionPlaceDto.cs`, `PlacementDto.cs`, `MoveToRegionCheckDto.cs`, `RegionTargetsDto.cs`, `RegionRemovalCheckDto.cs`, `RegionLookDto.cs`; `Regions` on `SystemDto.cs`; `Region` on `CodeBoxDto.cs`; `ShowsRegions` (off) on `CodeMapRequest.cs` and `FindRequest.cs`; `World` on `CodeScopeRef.cs`; `ForRegion`, `ForExternalSystem`, `ForSystem` on `CodeOwnerRef.cs`; `ForRegion` on `LinkEndRef.cs`; `ForRegion` and `ForRegionPlacement` on `PlanItemRef.cs`. Give `Fakes/FakeOpenSystem.cs` empty regions. Run the full suite.
  - **Added:** `SystemMapper.cs` maps the new owners, region link ends and the world level both ways, tested by
    `SystemMapperTests.ToRef_ARegionOrSystemOwner_NamesItAndComesBackTheSame`. Without it a region would be read
    as a package. The world level is `CodeScopeRef.ForWorld()`, like its other factories.

## Phase 3: A1 — Save and open regions (request 14; flow save-load-regions)

**Goal:** regions live in `regions/<id>.json`, always in the system folder. **Test on its own:** `CoreIT` saves and opens a system with regions.

- [x] T056 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.SaveThenLoad_KeepsEveryFieldOfARegion` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't written.
- [x] T057 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Save_WithCodeArtifactsOnThisMachine_StillPutsRegionsInTheSystemFolder` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't written.
- [x] T058 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Load_AVersion11Folder_OpensWithNoRegions` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. **Guard test**: an older folder opens today; it must keep opening after the version changes.
- [x] T059 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Load_WithAPlacedCodeItemThatIsntHere_KeepsThePlacement` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't read.
- [x] T060 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Load_NamingAMissingComponentParentOrMiddle_ThrowsNamingTheFile` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't read.
- [x] T061 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Load_NestedOrSurroundedInACircle_ThrowsNamingTheFile` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't read.
- [x] T062 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Load_WithANodeOrMiddleRegionInTwoRegions_ThrowsNamingTheFile` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't read.
- [x] T063 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Load_WithAMiddleOnASolidRegionOrABadSubRegion_ThrowsNamingTheFile` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't read (a bad sub-region is hollow or has no parent).
- [x] T064 [A1] RED (integration): `JsonSystemFolderStoreRegionTests.Load_WithTwoSubRegionsInTheSamePlace_Opens` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: regions aren't read.
- [x] T065 [A1] GREEN: Add `Core/Storage/RegionFileDocument.cs` and `RegionFiles.cs` (layout in the flow, links by source region included); `ForRegion` on `ItemRef.cs`; read and write `regions/` in `JsonSystemFolderStore.cs` through `SystemPlaces.SystemFolder`, indented; `FormatVersion = 12`. Bad files become `SystemFolderException`.
  - **Changed:** region connections are saved in A5 (T139), since the patterns they need don't exist until then.
    `Save_WithARegionRemoved_DeletesItsFile` and `Load_AMisnamedFileOrABadColor_ThrowsNamingTheFile` were added.
    Restoring checks the rules, and `SavedRegionException` says which region's file is at fault.
- [x] T066 [A1] REFACTOR: Share level-key and link documents with package groups and other items. Re-run `CoreIT` and `CoreTests`.

## Phase 4: A2 — Add a region (request 1; flows add-region)

**Goal:** both apps add a region with a color nothing else on the level uses. **Test on its own:** Core Api tests, the dialog's view model tests, a UI test that adds one from the map menu, and `region add`. It isn't drawn until A3.

Until A13, a region write with a plan open throws `DomainRuleException` rather than changing the actual state.

- [x] T067 [A2] RED (unit): `RegionPastelPickerTests.PickFor_WithSomeUsed_PicksAnUnusedPastel` in `CoreTests/Systems/RegionPastelPickerTests.cs`. Fails: no `RegionPastelPicker`.
- [x] T068 [A2] RED (unit): `RegionPastelPickerTests.PickFor_WithAllUsed_PicksAnyPastel` in `CoreTests/Systems/RegionPastelPickerTests.cs`. Fails: no `RegionPastelPicker`.
- [x] T069 [A2] GREEN: Add `Core/Systems/RegionPastelPicker.cs`; its source of random numbers comes in through the constructor.
- [x] T070 [A2] REFACTOR: Re-run `CoreTests`.
- [x] T071 [P] [A2] RED (unit): `OpenSystemApiRegionTests.AddRegion_WithNoColor_PicksOneUnusedOnThatLevel` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no `AddRegion` on the Api.
- [x] T072 [A2] RED (unit): `OpenSystemApiRegionTests.AddRegion_RaisesChangedWithAnAddedSummary` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no `AddRegion` on the Api.
- [x] T073 [A2] RED (unit): `OpenSystemApiRegionTests.AddRegion_WithoutTheEditLock_ThrowsAndChangesNothing` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no `AddRegion` on the Api.
- [x] T074 [P] [A2] RED (unit): `SystemMapperTests.ToDto_MapsRegionsWithTheirLevelsAndPlacements` in `CoreTests/ApiAdapters/SystemMapperTests.cs`. Fails: `SystemDto.Regions` is always empty.
- [x] T075 [A2] GREEN: Add `AddRegion`, `RegionColorFor` and `RegionPastels` to `Api/IOpenSystem.cs`; `Core/ApiAdapters/OpenSystemApi.Regions.cs`; `Core/Editing/Changes/AddRegionChange.cs`; the region mapping in `SystemMapper.cs`, so `Current` has regions. Add them to `Fakes/FakeOpenSystem.Regions.cs` [NEW], and a sample to `ChangeSummaryCoverageTests`.
  - Changed: the region mapping is in its own `Core/ApiAdapters/RegionMapper.cs`. `AddRegion` refuses while a plan is open, until A13. `surroundedById` is accepted but not used until A8.
- [x] T076 [A2] REFACTOR: Re-run `CoreTests`.
- [x] T077 [P] [A2] RED (unit): `RegionColorFieldViewModelTests.PickingAPastel_SetsTheColor` in `DeskTests/ViewModels/RegionColorFieldViewModelTests.cs`. Fails: no `RegionColorFieldViewModel`.
- [x] T078 [P] [A2] RED (unit): `RegionDialogViewModelTests.ForAdd_StartsAsASolidRectangleInTheSuggestedColor` in `DeskTests/ViewModels/RegionDialogViewModelTests.cs`. Fails: no `RegionDialogViewModel`.
- [x] T079 [A2] RED (unit): `RegionDialogViewModelTests.Accept_WhenCoreRefuses_ShowsTheReasonAndStaysOpen` in `DeskTests/ViewModels/RegionDialogViewModelTests.cs`. Fails: no `RegionDialogViewModel`.
- [x] T080 [P] [A2] RED (unit): `RegionMenuTests.MapItems_HaveAddRegion_AndNotWhileReadOnly` in `DeskTests/ViewModels/RegionMenuTests.cs`. Fails: no `RegionMenu`.
  - Changed: Add Region is shown but off while read-only, like the other add items.
- [x] T080a [A2] RED (unit): `RegionMenuTests.MapItems_AfterTheMapWasBusy_TellTheMenuAddRegionIsOnAgain`. Failed: the menu item was never told the map was idle again. Fixed in `RegionMenu.cs` and `MapLevelViewModel.cs`. Added while doing T082.
- [x] T081 [P] [A2] RED (unit): `ToastWordingTests.TextOf_ARegionAdded_NamesIt` in `DeskTests/ViewModels/ToastWordingTests.cs`. Fails: no wording for regions.
  - **Guard test**: toasts already name any kind of item, so it passed at once.
- [x] T082 [A2] GREEN: Add `Desktop/ViewModels/RegionColorFieldViewModel.cs`, `RegionDialogViewModel.cs` (`ForAdd`: ID, name, description, six shapes, Hollow, color) and `RegionMenu.cs` (`MapItems`), used by `MapLevelViewModel.cs`; text in `Text/MapText.cs`, `DialogText.cs`, `ToastText.cs`.
  - Changed: `ScopeRef` on `MapLevelViewModel.cs` was added here, not in T112, since the menu needs it.
- [x] T083 [A2] GREEN: Add `Desktop/Views/RegionColorField.axaml(.cs)` (pastels, `ColorSpectrum` ring, `ColorSlider` for brightness; turns Avalonia's color into `RegionColor`) and `RegionDialog.axaml(.cs)`; show it from `Dialogs/AvaloniaDialogService.cs`.
- [x] T084 [A2] REFACTOR: Re-run `DeskTests`.
- [x] T085 [A2] RED (UI): `RegionTests.AddRegionFromTheMapMenu_AsksForItsDetailsAndAddsIt` in `UiTests/RegionTests.cs`. Fails: written before the menu is wired to the canvas's right-click spot; the item isn't there.
- [x] T086 [A2] GREEN: Give the menu and drop spot to `RegionMenu` through `Desktop/ViewModels/MapDropSpot.cs`, measured from the region around it with `RegionGeometry.OffsetFrom` in `Desktop/Map/MapCanvas.cs`.
  - Changed: only empty space is wired, since no region is drawn yet to measure from. The rest is T117a.
- [x] T087 [A2] REFACTOR: Re-run `UiTests`.
- [x] T088 [P] [A2] RED (unit): `RegionCommandsTests.Add_PrintsTheRegionWithItsPickedColor` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `region` command.
- [x] T089 [A2] RED (unit): `RegionCommandsTests.List_AndShow_PrintEveryField` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `region` command.
- [x] T090 [A2] RED (unit): `RegionCommandsTests.Show_AnUnknownRegion_FailsWithRule` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `region` command.
- [x] T091 [P] [A2] RED (unit): `DescribeCommandTests.Describe_ListsTheRegionGroup` in `CliTests/Commands/DescribeCommandTests.cs`. Fails: no `region` command.
- [x] T092 [A2] GREEN: Add `Cli/Commands/RegionCommands.cs` (`list`, `show`, `add` with `--name`, `--description`, `--shape`, `--hollow`, `--color`, `--parent`, `--level`) to `CommandTree.cs`; `Output/RegionOutput.cs`, `RegionListOutput.cs`, `SingleRegionOutput.cs`; `OutputMapper.RegionOf`; names in `CommandNames.cs`, `OptionNames.cs`, `ResultFields.cs`, text in `CliText.cs`; `world` and `region:<id>` scopes in `Running/ScopeText.cs`.
  - Added tests: `ScopeTextTests.Parse_ReadsTheWorldAndARegion_AndWritesThemBack` and `RegionCommandsTests.Add_WithOnlyAName_IsASolidRectangleOnTheSystemLevel`. `ScopeText` also writes external system and system boxes and region link ends, since a region's output needs them.
- [x] T093 [A2] REFACTOR: Re-run `CliTests`.

## Phase 5: A3 — Show regions on a level (request 2, 15; flows show-regions)

**Goal:** a level shows its regions as dashed shapes with their nodes inside; asking without regions gives today's map. **Test on its own:** `CodeMapBuilder` tests on systems restored with regions, headless UI tests of the drawing, and `map show`.

- [x] T094 [A3] RED (unit): `CodeMapBuilderRegionTests.Build_WithoutShowsRegions_IsTodaysMap` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. **Guard test**: with regions in the system, the map without them must stay as it is.
- [x] T095 [A3] RED (unit): `CodeMapBuilderRegionTests.Build_PutsAPlacedNodeInItsRegionInsteadOfItsParentBox` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: regions aren't in the map.
- [x] T096 [A3] RED (unit): `CodeMapBuilderRegionTests.Build_LeavesOutARegionWhoseNodesAreOnlyImplicitlyHere` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: regions aren't in the map.
- [x] T097 [A3] RED (unit): `CodeMapBuilderRegionTests.Build_ShowsARegionWhereverOneNestedInItShows` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: regions aren't in the map.
- [x] T098 [A3] RED (unit): `CodeMapBuilderRegionTests.Build_ShowsAnEmptyRegionOnItsHomeLevel` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: regions aren't in the map.
- [x] T099 [A3] RED (unit): `CodeMapBuilderRegionTests.Build_ShowsEveryLayerOfAnOnionIfOneShows` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: regions aren't in the map.
- [x] T100 [A3] RED (unit): `CodeMapBuilderRegionTests.Build_ShowsOnlySubRegionsWithSomethingToShowInOrder` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: regions aren't in the map.
- [x] T101 [A3] RED (unit): `CodeMapBuilderRegionTests.BuildWorldLevel_HoldsTheSystemsAndTheirRegions` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: there's no world scope.
- [x] T102 [A3] GREEN: Add `Core/CodeMaps/RegionPlacer.cs` (`ShownOn`, `InRegions`), `ShowsRegions` on `CodeMapQuery.cs`, `ForWorld` on `CodeScope.cs`, `BuildWorldLevel` in `CodeMapBuilder.cs`, `Core/Systems/RegionSurrounding.cs` (`OuterOf`, `LayersOf`) and `Core/Systems/RegionDivision.cs` (`OrderOn`); map the look and scopes in `ApiAdapters/CodeMapMapper.cs`.
- [x] T103 [A3] REFACTOR: Keep region work out of the builder's existing paths. Re-run `CoreTests`.
  - Added: `CodeMaps/RegionLook.cs`; `RegionOf` a box around the scope is left alone (Q18); a context box with nothing left in it isn't drawn; `ForRegion` on Core's `PlanItemRef`; sub-region order in `RegionMapper.cs`. `RegionNesting` now reads surrounding from `RegionSurrounding`. T096 passed at once, since no regions were drawn yet.
- [x] T104 [P] [A3] RED (unit): `MapBoxViewModelTests.ARegionBox_CarriesItsLookAndIsARegion` in `DeskTests/ViewModels/MapBoxViewModelTests.cs`. Fails: no `IsRegion`.
- [x] T105 [P] [A3] RED (unit): `SystemLevelViewModelTests.Boxes_WithRegions_ComeFromTheCodeMap` in `DeskTests/ViewModels/SystemLevelViewModelTests.cs`. Fails: the System level doesn't read the code map.
- [x] T106 [P] [A3] RED (unit): `WorldLevelViewModelTests.Boxes_WithRegions_ComeFromTheCodeMap` in `DeskTests/ViewModels/WorldLevelViewModelTests.cs`. Fails: the world view doesn't read the code map.
- [x] T107 [P] [A3] RED (unit): `RegionTonesTests.BorderOnFill_AlwaysHasAContrastOfAtLeastFourAndAHalf` in `DeskTests/Map/RegionTonesTests.cs`. Fails: no `RegionTones`.
- [x] T108 [P] [A3] RED (unit): `BoxPlacementsTests.Sync_KeepsASavedRegionAtItsSpotAndLaysTheRestAroundIt` in `DeskTests/Map/BoxPlacementsTests.cs`. Fails: `BoxPlacements` doesn't know regions.
- [x] T109 [A3] RED (unit): `BoxPlacementsTests.BoxAt_InAnOnionsMiddle_IsTheInnerLayer` in `DeskTests/Map/BoxPlacementsTests.cs`. Fails: `BoxAt` uses rectangles.
- [x] T110 [P] [A3] RED (unit): `LinkGeometryTests.LineEnds_AtARegion_MeetItsOutline` in `DeskTests/Map/LinkGeometryTests.cs`. Fails: line ends use rectangles.
- [x] T111 [A3] RED (unit): `LinkGeometryTests.LineEnds_BetweenTouchingLayers_RunBetweenTheirNames` in `DeskTests/Map/LinkGeometryTests.cs`. Fails: line ends use rectangles.
- [x] T112 [A3] GREEN: Add `IsRegion`, `RegionId` and `RegionLook` to `MapBoxViewModel.cs`; `ShowsRegions` to `CodeShowOptions.cs`; `ScopeRef` to `MapLevelViewModel.cs`; make `SystemLevelViewModel.cs` and `WorldLevelViewModel.cs` read `CodeMapFor` while regions show, and `ComponentLevelViewModel.cs` and `CodeLevelViewModel.cs` ask theirs with regions.
- [x] T113 [A3] GREEN: Add `Desktop/Map/RegionTones.cs` (a very light tint for the fill, Q42); place regions with `RegionLayout` in `BoxPlacements.cs`, using outlines in `BoxAt` and `BoxesInside`; end lines on outlines in `LinkGeometry.cs`.
- [x] T114 [A3] REFACTOR: Re-run `DeskTests`.
  - Built a little differently from the task: `Map/RegionSpots.cs` holds the region part of `BoxPlacements`, and `Map/LinkSpot.cs` is what a line starts or ends at (a box or a region). Regions have no box menu, open, toggle or source points until their own actions add them. They never fold and aren't a drop target for code. `ScopeRef` already existed.
- [x] T115 [A3] RED (UI): `RegionTests.ARegion_IsDrawnDashedWithItsNodesInside` in `UiTests/RegionTests.cs`. Fails: nothing draws regions.
- [x] T116 [A3] RED (UI): `RegionTests.AnOnionAndADividedRing_ClickFindsTheRightRegion` in `UiTests/RegionTests.cs`. Fails: nothing draws regions.
- [x] T117 [A3] GREEN: Add `Desktop/Map/MapCanvas.Regions.cs`: draw fill, dashed border and name for each outline.
- [x] T117a [A3] RED (UI), then GREEN: right-clicking inside a drawn region and picking Add Region nests the new one in it, at the spot measured from that region with `RegionGeometry.OffsetFrom`. Moved here from T086. Test in `UiTests/RegionTests.cs`; code in `MapDropSpot.cs`, `RegionMenu.cs`, `RegionDialogViewModel.cs` and `MapCanvas.cs`.
- [x] T118 [A3] REFACTOR: Re-run `UiTests`.
- [x] T119 [A3] RED (unit): `MapCommandsTests.Show_PrintsRegionBoxesWithTheirLook` in `CliTests/Commands/MapCommandsTests.cs`. Fails: boxes have no region.
- [x] T120 [A3] RED (unit): `MapCommandsTests.Show_WithScopeWorld_PrintsTheWorldView` in `CliTests/Commands/MapCommandsTests.cs`. Fails: `world` isn't a scope.
  - Passed at once: A2 already taught `ScopeText` about `world`. Kept as a guard.
- [x] T121 [A3] GREEN: In `Cli/Commands/MapCommands.cs` ask with `ShowsRegions`; add the region look to `Output/BoxOutput.cs`; read and write `external-system:<id>` as a box in `ScopeText.cs`.
  - An external system is a box but not a scope, so `ParseScope` turns it down.
- [x] T122 [A3] REFACTOR: Re-run `CliTests`.
- [x] T123 [A3] RED (performance): `MapActionTimingTests.CodeMap_WithManyRegions_StaysWithinTheMapTarget` in `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs`. Fails: the test needs a region level, and any repeated scan in `RegionPlacer` shows here. If it passes at once, keep it as a guard test.
  - Passed at once, kept as a guard. The regions are written to the copied sample's files, since nothing places nodes through the API yet.
- [x] T124 [A3] GREEN: Look placements up by key once per map in `RegionPlacer.cs`, so the time grows with boxes shown, not boxes times regions.
- [x] T125 [A3] REFACTOR: Re-run `CoreTests` and the performance test.

## Phase 6: A4 — Turn the Architectural Shape View on and off (request 3; flow toggle-view)

**Goal:** a per-window check item in the View menu. **Test on its own:** view model tests and a View menu UI test.

- [x] T126 [P] [A4] RED (unit): `SystemMapViewModelTests.IsShowingRegions_StartsOnAndReloadsTheLevelWhenChanged` in `DeskTests/ViewModels/SystemMapViewModelTests.cs`. Fails: no `IsShowingRegions`.
- [x] T127 [A4] RED (unit): `SystemMapViewModelTests.ASplitWindow_CopiesIsShowingRegions` in `DeskTests/ViewModels/SystemMapViewModelTests.cs`. Fails: `MapViewState` doesn't carry it.
- [x] T128 [P] [A4] RED (unit): `MainWindowViewModelTests.ToggleRegions_WorksWhileReadOnlyAndIsNeverUnsavedWork` in `DeskTests/ViewModels/MainWindowViewModelTests.cs`. Fails: no `ToggleRegionsCommand`.
- [x] T129 [P] [A4] RED (UI): `ViewMenuTests.ArchitecturalShapeView_TurnedOff_PutsNodesBackInTheirParents` in `UiTests/ViewMenuTests.cs`. Fails: no such item.
- [x] T130 [A4] GREEN: Add `IsShowingRegions` to `SystemMapViewModel.cs` and `MapViewState.cs`, `ToggleRegionsCommand` to `MainWindowViewModel.cs`, and the check item to `Views/MainWindow.axaml` with text in `WindowText.cs`.
- [x] T131 [A4] REFACTOR: Re-run `DeskTests` and `UiTests`.

## Phase 7: A5 — Connect regions (request 6; flows connect-regions; D5)

**Goal:** "depends on" and "results in calls to" by hand, in both apps. **Test on its own:** catalog and link rule tests, a UI link, and `link add`.

- [x] T132 [P] [A5] RED (unit): `IntegrationCatalogTests.RegionPatterns_AreOnRegionsOnly` in `CoreTests/Systems/Integrations/IntegrationCatalogTests.cs`. Fails: the patterns don't exist.
- [x] T133 [P] [A5] RED (unit): `RegionNestingTests.IsInside_ThroughSeveralRegions_IsTrue` in `CoreTests/Systems/RegionNestingTests.cs`. Fails: no `RegionNesting`.
- [x] T134 [A5] RED (unit): `RegionNestingTests.ParentOf_ASurroundedRegion_IsTheOuterOnesParent` in `CoreTests/Systems/RegionNestingTests.cs`. Fails: no `RegionNesting`.
- [x] T135 [P] [A5] RED (unit): `SoftwareSystemIntegrationTests.AddIntegration_DependsOnThatMakesALoop_Throws` in `CoreTests/Systems/SoftwareSystemIntegrationTests.cs`. Fails: regions have no points.
- [x] T136 [A5] RED (unit): `SoftwareSystemIntegrationTests.AddIntegration_ResultsInCallsToThatLoops_IsAllowed` in `CoreTests/Systems/SoftwareSystemIntegrationTests.cs`. Fails: regions have no points.
- [x] T137 [A5] RED (unit): `SoftwareSystemIntegrationTests.AddIntegration_BetweenARegionAndOneInsideIt_Throws` in `CoreTests/Systems/SoftwareSystemIntegrationTests.cs`. Fails: regions have no points.
- [x] T138 [A5] RED (unit): `SoftwareSystemIntegrationTests.AddIntegration_BetweenLayersOfAnOnion_IsAllowed` in `CoreTests/Systems/SoftwareSystemIntegrationTests.cs`. Fails: regions have no points.
- [x] T139 [P] [A5] RED (integration): `JsonSystemFolderStoreRegionTests.SaveThenLoad_KeepsRegionConnections` in `CoreIT/Storage/JsonSystemFolderStoreRegionTests.cs`. Fails: region connections can't be made, so can't be saved.
- [x] T140 [P] [A5] RED (unit): `IntegrationChangeTests.AddIntegration_BetweenRegions_WritesTheSourceRegionsFile` in `CoreTests/Editing/Changes/IntegrationChangeTests.cs`. Fails: the change doesn't know region files.
- [x] T141 [A5] GREEN: Add `Core/Systems/RegionNesting.cs` (`IsInside`, `ParentOf`); the `depends-on` and `results-in-calls-to` patterns and their four points in `Core/Systems/Integrations/IntegrationCatalog.cs`; region ends and the "one inside the other" rule in `SoftwareSystem.Integrations.cs`; region files in `Core/Editing/Changes/LinkFiles.cs`; region ends in the Api's `SourcePointsOn`, `LinkTargetsFor`, `AddIntegration` and `RemoveIntegration`.
- [x] T141a [A5] RED (unit), then GREEN: `CodeMapBuilderRegionTests.Build_ConnectedRegionsShownHere_HaveALineBetweenThem` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`; add saved links between shown regions as saved lines in `CodeMapBuilder.cs`. Added while doing A3: no task drew region connections.
- [x] T142 [A5] REFACTOR: Re-run `CoreTests` and `CoreIT`.
- [x] T143 [P] [A5] RED (unit): `MapLevelViewModelTests.LinkEndOf_ARegionBox_IsTheRegion` in `DeskTests/ViewModels/MapLevelViewModelTests.cs`. Fails: no region end.
- [x] T144 [P] [A5] RED (UI): `LinkTests.DraggingFromARegionsIcon_ConnectsTwoRegions` in `UiTests/LinkTests.cs`. Fails: regions show no icons.
- [x] T145 [A5] GREEN: Return `LinkEndRef.ForRegion` from `LinkEndOf` in `MapLevelViewModel.cs`; add the two icons to `Desktop/Map/IntegrationIcons.cs`; cancel on empty space for a region link.
- [x] T146 [A5] REFACTOR: Re-run `DeskTests` and `UiTests`.
- [x] T147 [P] [A5] RED (unit): `LinkCommandsTests.Add_BetweenRegions_PrintsTheLink` in `CliTests/Commands/LinkCommandsTests.cs`. Fails: `region:<id>` isn't a link end.
- [x] T148 [P] [A5] RED (unit): `ScopeTextTests.RegionLinkEnd_ReadsAndWritesTheSameText` in `CliTests/Running/ScopeTextTests.cs`. Fails: `region:<id>` isn't a link end.
- [x] T149 [A5] GREEN: Read and write region ends in `Cli/Running/ScopeText.cs` and `LinkText.cs`; show links in `RegionOutput.cs`.
- [x] T150 [A5] REFACTOR: Re-run `CliTests`.

## Phase 8: A6 — Place nodes and nest regions (request 4, 5; flows move-to-region)

**Goal:** nodes and regions go in and out by menu, drag and command, asking before anything is dropped. **Test on its own:** Core rule tests, drop tests, a UI drag test, and `region place` / `take-out`.

- [x] T151 [P] [A6] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_ANodeInAnother_TakesItOutOfTheFirst` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveToRegion`.
- [x] T152 [A6] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_SomethingInsideAPlacedNode_ThrowsNamingTheNode` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveToRegion`.
- [x] T153 [A6] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_ANodeInAPlacedFolderOrNamespace_Throws` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveToRegion`.
- [x] T154 [A6] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_ANodeHoldingPlacedNodes_DropsTheirPlacements` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveToRegion`.
- [x] T155 [A6] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_TheOpenSystem_Throws` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveToRegion`.
- [x] T156 [A6] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_NeverChangesTheNodesOwnParent` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveToRegion`.
- [x] T157 [A6] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_ARegion_ClearsItsSavedArrangements` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveToRegion`.
- [x] T158 [A6] RED (unit): `SoftwareSystemRegionTests.WhatMoveDrops_ListsExactlyWhatMoveToRegionDrops` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `WhatMoveDrops`.
- [x] T159 [P] [A6] RED (unit): `RegionNestingTests.ConnectionsBrokenBy_AMove_IncludesThoseOfRegionsNestedFurther` in `CoreTests/Systems/RegionNestingTests.cs`. Fails: no `ConnectionsBrokenBy`.
- [x] T160 [A6] GREEN: Add `ConnectionsBrokenBy` to `Core/Systems/RegionNesting.cs`, and `MoveToRegion` and `WhatMoveDrops` in `SoftwareSystem.Regions.cs`: refuses circles, drops placements and broken connections. Both use one rule.
- [x] T161 [A6] REFACTOR: Re-run `CoreTests`.
- [x] T162 [A6] RED (unit): `OpenSystemApiRegionTests.MoveToRegionCheckFor_GivesTheReasonOrWhatWouldBeDropped` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no such read.
- [x] T163 [A6] RED (unit): `OpenSystemApiRegionTests.RegionTargetsFor_GivesAReasonOrNoneForEveryRegion` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no such read.
- [x] T164 [A6] RED (unit): `OpenSystemApiRegionTests.MoveToRegion_SeveralItems_IsOneChange` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no such write.
- [x] T165 [A6] RED (unit): `OpenSystemApiRegionTests.MovingAPlacedNodeIntoAParentInARegion_DropsWhatPlacementsDroppedByMoveListed` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no `PlacementsDroppedByMove`.
- [x] T166 [A6] GREEN: Add `MoveToRegion`, `MoveToRegionCheckFor`, `RegionTargetsFor` and `PlacementsDroppedByMove` to `IOpenSystem.cs`, `OpenSystemApi.Regions.cs` and `FakeOpenSystem.Regions.cs`; add `Core/Editing/Changes/MoveToRegionChange.cs`; drop inner placements in the existing code, build unit and package group moves.
- [x] T167 [A6] REFACTOR: Re-run `CoreTests`.
- [x] T168 [P] [A6] RED (unit): `RegionDropTests.TargetOf_WithNestedRegions_IsTheInnermostUnderThePointer` in `DeskTests/Map/RegionDropTests.cs`. Fails: no `RegionDrop`.
- [x] T169 [A6] RED (unit): `RegionDropTests.TargetOf_ANodeOverAMiddle_IsNoRegion` in `DeskTests/Map/RegionDropTests.cs`. Fails: no `RegionDrop`.
- [x] T170 [A6] RED (unit): `RegionDropTests.TargetOf_OutsideItsOwnRegion_TakesItOut` in `DeskTests/Map/RegionDropTests.cs`. Fails: no `RegionDrop`.
- [x] T171 [P] [A6] RED (unit): `RegionMovesTests.Move_ThatDropsSomething_AsksFirstAndCancelChangesNothing` in `DeskTests/ViewModels/RegionMovesTests.cs`. Fails: no `RegionMoves`.
- [x] T172 [P] [A6] RED (unit): `MoveToRegionDialogViewModelTests.Choices_AreTheSystemsRegions` in `DeskTests/ViewModels/MoveToRegionDialogViewModelTests.cs`. Fails: no such dialog.
- [x] T173 [P] [A6] RED (unit): `RegionMenuTests.NodeItems_HaveMoveToRegion_AndRemoveOnlyWhenPlaced` in `DeskTests/ViewModels/RegionMenuTests.cs`. Fails: no node items.
- [x] T174 [P] [A6] RED (unit): `RegionLevelActionsTests.DropInRegion_WhenRefused_ShowsTheReason` in `DeskTests/ViewModels/RegionLevelActionsTests.cs`. Fails: no `DropInRegion`.
- [x] T175 [A6] GREEN: Add `Desktop/Map/RegionDrop.cs`; `ViewModels/RegionMoves.cs` (`Move`, `ConfirmDrops`), `MoveToRegionDialogViewModel.cs`, `NodeItems` in `RegionMenu.cs`, `StartRegionDrag` and `DropInRegion` in `MapLevelViewModel.cs`; `Views/MoveToRegionDialog.axaml(.cs)`. Ask through `PlacementsDroppedByMove` before Move to Component…, code paste and package group drops.
- [x] T176 [A6] REFACTOR: Re-run `DeskTests`.
- [x] T177 [A6] RED (UI): `RegionTests.DraggingANodeOntoARegion_HighlightsItAndPlacesTheNode` in `UiTests/RegionTests.cs`. Fails: drags ignore regions.
- [x] T178 [A6] RED (UI): `RegionTests.MoveToRegionFromTheMenu_PlacesTheSelection` in `UiTests/RegionTests.cs`. Fails: the menu isn't on every level.
- [x] T179 [A6] RED (UI): `RegionTests.DroppingABuildUnitOnAnotherComponent_StillMovesItThere` in `UiTests/RegionTests.cs`. **Guard test**: today's drop must keep working beside region drops.
- [x] T180 [A6] GREEN: Read region drops first in `Desktop/Map/MapCanvas.Dragging.cs`, then today's, then "left its region"; draw the allowed and not-allowed looks in `MapCanvas.Regions.cs`.
  - *Note:* the drop order is: a box under the pointer that takes the drop today (a component, package group or code box), then the region under the pointer, then today's empty-space drops, then "left its region". Reading the region first would have broken drops onto a box that sits in a region.
- [x] T181 [A6] REFACTOR: Re-run `UiTests`.
- [x] T182 [P] [A6] RED (unit): `RegionCommandsTests.Place_AndTakeOut_ReportDroppedPlacements` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no such verbs.
- [x] T183 [P] [A6] RED (unit): `CodeCommandsTests.Move_IntoAParentInARegion_ReportsDroppedPlacements` in `CliTests/Commands/CodeCommandsTests.cs`. Fails: nothing is reported.
  - *Note:* the test is in `CodeCommandsPlanTests.cs`, beside the other `code move` tests.
- [x] T184 [P] [A6] RED (unit): `BuildUnitCommandsTests.Move_IntoAComponentInARegion_ReportsDroppedPlacements` in `CliTests/Commands/BuildUnitCommandsTests.cs`. Fails: nothing is reported.
- [x] T185 [P] [A6] RED (unit): `PackageGroupCommandsTests.Join_AGroupInARegion_ReportsDroppedPlacements` in `CliTests/Commands/PackageGroupCommandsTests.cs`. Fails: nothing is reported.
- [x] T186 [A6] GREEN: Add `place` and `take-out` to `RegionCommands.cs`; add `Cli/Running/MoveReports.cs` and `Output/DroppedOutput.cs`, used by `CodeCommands.cs`, `BuildUnitCommands.cs` and `PackageGroupCommands.cs`.
- [x] T187 [A6] REFACTOR: Re-run `CliTests`.

## Phase 9: A7 — Move, resize and rotate a region (request 8, 9; flows arrange-regions)

**Goal:** a region's place, size and angle are saved for each level with one write per gesture. **Test on its own:** `RegionHandles` tests, a UI drag, save and reopen, and `region arrange`.

- [x] T188 [P] [A7] RED (unit): `SoftwareSystemRegionTests.ArrangeRegions_ReplacesOnlyThatLevelsArrangement` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `ArrangeRegions`.
- [x] T189 [A7] RED (unit): `SoftwareSystemRegionTests.ArrangeRegions_KeepsRotationFrom0To360AndRefusesASizeOfZero` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `ArrangeRegions`.
- [x] T190 [A7] RED (unit): `SoftwareSystemRegionTests.ArrangeRegions_ASurroundedRegionsSize_IsSavedAsTheOuterOnesMiddle` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `ArrangeRegions` (D6).
- [x] T191 [A7] RED (unit): `SoftwareSystemRegionTests.ArrangeRegions_ASubRegion_TakesAShareButNoPositionRotationOrSize` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `ArrangeRegions`.
- [x] T192 [P] [A7] RED (unit): `OpenSystemApiRegionTests.ArrangeRegions_SeveralRegions_IsOneChange` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no such write.
- [x] T193 [A7] GREEN: Add `ArrangeRegions` to `SoftwareSystem.Regions.cs`, `IOpenSystem.cs`, `OpenSystemApi.Regions.cs` and the fake; add `Core/Editing/Changes/ArrangeRegionsChange.cs`.
  - *Note:* the code is in its own part, `SoftwareSystem.RegionArrangements.cs`, and the region changes share a base, `RegionChange.cs`, that works out the files to write. A surrounded region's size left out keeps the middle's size, so turning it can't lose the size.
- [x] T194 [A7] REFACTOR: Re-run `CoreTests`.
- [x] T195 [P] [A7] RED (unit): `RegionHandlesTests.HandleAt_FindsTheOuterEdgeInnerEdgeAndAnchor` in `DeskTests/Map/RegionHandlesTests.cs`. Fails: no `RegionHandles`.
- [x] T196 [A7] RED (unit): `RegionHandlesTests.HandleAt_OnASubRegion_FindsOnlyItsBorders` in `DeskTests/Map/RegionHandlesTests.cs`. Fails: no `RegionHandles`.
- [x] T197 [A7] RED (unit): `RegionHandlesTests.ResizedBy_NeverGoesBelowTheContents` in `DeskTests/Map/RegionHandlesTests.cs`. Fails: no `RegionHandles`.
- [x] T198 [A7] RED (unit): `RegionHandlesTests.TurnedTo_FollowsThePointerAroundTheCenter` in `DeskTests/Map/RegionHandlesTests.cs`. Fails: no `RegionHandles`.
- [x] T199 [P] [A7] RED (unit): `RegionLevelActionsTests.ArrangeRegions_WhenRefused_ShowsTheReasonAndPutsTheRegionBack` in `DeskTests/ViewModels/RegionLevelActionsTests.cs`. Fails: no `ArrangeRegions` on the level.
- [x] T200 [A7] GREEN: Add `Desktop/Map/RegionHandles.cs` and `ArrangeRegions` in `MapLevelViewModel.cs`.
- [x] T201 [A7] REFACTOR: Re-run `DeskTests`.
- [x] T202 [P] [A7] RED (UI): `RegionTests.DraggingARegion_MovesItsContentsAndWritesOnceOnRelease` in `UiTests/RegionTests.cs`. Fails: regions can't be dragged.
- [x] T203 [A7] RED (UI): `RegionTests.DraggingTheAnchor_TurnsTheRegionAndKeepsTextUpright` in `UiTests/RegionTests.cs`. Fails: there's no anchor.
- [x] T204 [P] [A7] RED (UI): `ReadOnlyTests.WhileReadOnly_RegionsHaveNoHandlesAndDontDrag` in `UiTests/ReadOnlyTests.cs`. Fails: fails once regions can be dragged; write it with the two above.
- [x] T205 [A7] GREEN: Add `Resizing` and `Rotating` to the canvas's `PointerDrag`, and the handles and anchor, in `MapCanvas.Regions.cs` and `MapCanvas.Dragging.cs`. Redraw on screen only; call the level once, on release.
  - *Note:* handles are in their own part, `MapCanvas.RegionHandles.cs`. Every drag shows a trial layout (`RegionTrial`) that the placements lay out again, so what is saved is what was drawn.
- [x] T206 [A7] REFACTOR: Re-run `UiTests`.
- [x] T207 [A7] RED (unit): `RegionCommandsTests.Arrange_KeepsFieldsLeftOut` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `arrange`.
- [x] T208 [A7] RED (unit): `RegionCommandsTests.Arrange_WithXAndNoY_FailsAsUsage` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `arrange`.
- [x] T209 [A7] GREEN: Add `arrange` to `RegionCommands.cs`: `--level`, `--x`, `--y`, `--rotation`, `--width`, `--height`, `--middle-width`, `--middle-height`, `--share`.
  - *Note:* the options are in `ArrangementOptions.cs`. Giving `arrange` nothing to change is a usage failure too.
- [x] T210 [A7] REFACTOR: Re-run `CliTests`.

## Phase 10: A8 — Surround one region with another (request 1.2.2, 2.3.2; flows surround-region; D6)

**Goal:** onions: a hollow region holds one region in its middle, and they size, move and turn together. **Test on its own:** Core rule tests, `RegionDrop` tests, a UI drag into a middle, and `--middle-of`.

- [x] T211 [P] [A8] RED (unit): `RegionSurroundingTests.WhyRefused_ForASolidOuterOrATakenMiddle_GivesAReason` in `CoreTests/Systems/RegionSurroundingTests.cs`. Fails: no `WhyRefused`.
- [x] T212 [A8] RED (unit): `RegionSurroundingTests.WhyRefused_ForACircleOrANestedPair_GivesAReason` in `CoreTests/Systems/RegionSurroundingTests.cs`. Fails: no `WhyRefused`.
- [x] T213 [P] [A8] RED (unit): `SoftwareSystemRegionTests.SurroundRegion_GivesTheMiddleTheInnerOnesSizeAndClearsItsOwnPlace` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `SurroundRegion`.
- [x] T214 [A8] RED (unit): `SoftwareSystemRegionTests.SurroundRegion_TakenOut_GivesTheInnerOneTheSharedSizeOnEveryLevel` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `SurroundRegion`.
- [x] T215 [A8] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_AHollowRegion_TakesWhatItSurroundsAlong` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `SurroundRegion` to set it up.
- [x] T216 [A8] RED (unit): `SoftwareSystemRegionTests.ArrangeRegions_GivingASurroundedRegionAPosition_TakesItOut` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `SurroundRegion` to set it up.
- [x] T217 [P] [A8] RED (unit): `OpenSystemApiRegionTests.SurroundCheckFor_ListsConnectionsToTheOuterOnesParent` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no such read.
- [x] T218 [A8] RED (unit): `OpenSystemApiRegionTests.RegionTargetsFor_GivesAReasonOrNoneForEveryMiddle` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: middles aren't in the answer.
- [x] T219 [A8] RED (unit): `OpenSystemApiRegionTests.AddRegion_InAMiddle_IsOneChange` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: `surroundedById` is ignored.
- [x] T220 [A8] GREEN: Add `WhyRefused` to `RegionSurrounding.cs`; `SurroundRegion` to `SoftwareSystem.Regions.cs`; `SurroundRegion` and `SurroundCheckFor` to `IOpenSystem.cs`, `OpenSystemApi.Regions.cs` and the fake; `Core/Editing/Changes/SurroundRegionChange.cs`; `surroundedById` in `AddRegion`.
  - *Note:* the code is in `SoftwareSystem.RegionLayers.cs`.
- [x] T221 [A8] REFACTOR: Re-run `CoreTests`.
- [x] T222 [P] [A8] RED (unit): `RegionDropTests.TargetOf_ARegionOverAnEmptyMiddle_IsThatMiddle` in `DeskTests/Map/RegionDropTests.cs`. Fails: middles aren't targets.
- [x] T223 [P] [A8] RED (unit): `RegionLevelActionsTests.DropInMiddle_ThatDropsAConnection_AsksFirst` in `DeskTests/ViewModels/RegionLevelActionsTests.cs`. Fails: no `DropInMiddle`.
- [x] T224 [P] [A8] RED (UI): `RegionTests.DroppingARegionInAMiddle_MakesTheirEdgesMeetAndMoveTogether` in `UiTests/RegionTests.cs`. Fails: middles aren't targets.
- [x] T225 [A8] RED (UI): `RegionTests.DraggingAnInnerLayerAway_LeavesTheOuterOneWhereItIs` in `UiTests/RegionTests.cs`. Fails: middles aren't targets.
- [x] T226 [A8] GREEN: Add the middle to `RegionDrop.cs`; `Surround` to `RegionMoves.cs`; `DropInMiddle` to `MapLevelViewModel.cs`; the middle's highlight and shared-edge drag in `MapCanvas.Regions.cs`. Adding on an empty middle puts the region in it.
- [x] T227 [A8] REFACTOR: Re-run `DeskTests` and `UiTests`.
- [x] T228 [A8] RED (unit): `RegionCommandsTests.Add_WithMiddleOf_PutsItInTheMiddle` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `--middle-of`.
- [x] T229 [A8] RED (unit): `RegionCommandsTests.Add_WithMiddleOfAndParent_FailsAsUsage` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `--middle-of`.
- [x] T230 [A8] RED (unit): `RegionCommandsTests.Arrange_ASurroundedRegionsPosition_ReportsItLeftTheMiddle` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: nothing is reported.
- [x] T231 [A8] GREEN: Add `--middle-of` to `region add` in `RegionCommands.cs` (D8), and `surroundings` to `DroppedOutput.cs`.
- [x] T232 [A8] REFACTOR: Re-run `CliTests`.

## Phase 11: A9 — Divide a region into sub-regions (request 5.3; flows divide-region; D7)

**Goal:** **Add sub-region** makes a neat slice or segment that can be reordered, resized and shared equally. **Test on its own:** Core rule tests, UI tests of the menu and drags, and the commands.

- [x] T233 [P] [A9] RED (unit): `RegionDivisionTests.OrderOn_SortsByPlaceThenNumberThenId` in `CoreTests/Systems/RegionDivisionTests.cs`. Fails: only the number is sorted by so far, or nothing.
- [x] T234 [A9] RED (unit): `RegionDivisionTests.PlaceAfter_IsBetweenTheTwoNeighbors` in `CoreTests/Systems/RegionDivisionTests.cs`. Fails: no `PlaceAfter`.
- [x] T235 [A9] RED (unit): `RegionDivisionTests.EqualShares_AddUpToOne` in `CoreTests/Systems/RegionDivisionTests.cs`. Fails: no `EqualShares`.
- [x] T236 [P] [A9] RED (unit): `SoftwareSystemRegionTests.AddSubRegion_GoesLastWithNoShape` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `AddSubRegion`.
- [x] T237 [A9] RED (unit): `SoftwareSystemRegionTests.MakeSubRegion_ClearsItsShapeSizeAndSurrounding` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MakeSubRegion`.
- [x] T238 [A9] RED (unit): `SoftwareSystemRegionTests.MakeSubRegion_WithNothingAroundIt_Throws` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MakeSubRegion`.
- [x] T239 [A9] RED (unit): `SoftwareSystemRegionTests.MoveSubRegion_ChangesOnlyThatOneOnThatLevel` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `MoveSubRegion`.
- [x] T240 [A9] RED (unit): `SoftwareSystemRegionTests.MoveToRegion_ASubRegion_MakesItAnOrdinarySolidRectangle` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `AddSubRegion` to set it up.
- [x] T241 [P] [A9] RED (unit): `OpenSystemApiRegionTests.ShareRegionEqually_SharesBetweenTheOnesNamed` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no such write.
- [x] T242 [A9] GREEN: Finish `RegionDivision.cs`; add `AddSubRegion`, `MakeSubRegion`, `MoveSubRegion` and `ShareEqually` to `SoftwareSystem.Regions.cs`; the four writes to `IOpenSystem.cs`, `OpenSystemApi.Regions.cs` and the fake; `AddSubRegionChange.cs`, `MakeSubRegionChange.cs`, `MoveSubRegionChange.cs` and `ShareRegionEquallyChange.cs` in `Core/Editing/Changes/`.
  - *Note:* the code is in `SoftwareSystem.SubRegions.cs`. A sub-region with no saved place counts as being at its number, so a move only has to save one place.
- [x] T243 [A9] REFACTOR: Re-run `CoreTests`.
- [x] T244 [P] [A9] RED (unit): `RegionDialogViewModelTests.ForAddSubRegion_AsksForNoShape` in `DeskTests/ViewModels/RegionDialogViewModelTests.cs`. Fails: no `ForAddSubRegion`.
- [x] T245 [P] [A9] RED (unit): `RegionMenuTests.RegionItems_OfferSubRegionItemsOnlyWhereTheyApply` in `DeskTests/ViewModels/RegionMenuTests.cs`. Fails: no such items.
- [x] T246 [P] [A9] RED (unit): `RegionDropTests.TargetOf_ASubRegionInsideItsRegion_IsANewOrder` in `DeskTests/Map/RegionDropTests.cs`. Fails: order isn't a target.
- [x] T247 [P] [A9] RED (UI): `RegionTests.AddSubRegion_AsksForItsDetailsAndFitsASegmentIntoTheBand` in `UiTests/RegionTests.cs`. Fails: no such menu item.
- [x] T248 [A9] RED (UI): `RegionTests.AddSubRegion_ThatDoesntFit_GrowsTheRegionWithoutSavingASize` in `UiTests/RegionTests.cs`. Fails: no such menu item.
- [x] T249 [A9] RED (UI): `RegionTests.DraggingASubRegion_ReordersInsideAndFreesOutside` in `UiTests/RegionTests.cs`. Fails: sub-regions can't be dragged.
- [x] T250 [A9] RED (UI): `RegionTests.DraggingABorder_ChangesBothShares` in `UiTests/RegionTests.cs`. Fails: borders can't be dragged.
- [x] T251 [A9] RED (UI): `RegionTests.MakeSubRegion_AndShareEqually_FromTheMenu` in `UiTests/RegionTests.cs`. Fails: no such menu items.
- [x] T252 [A9] GREEN: Add `ForAddSubRegion` to `RegionDialogViewModel.cs`; **Add sub-region**, **Make Sub-region** and **Share Equally** to `RegionMenu.cs`; `MoveSubRegion` to `MapLevelViewModel.cs`; the new order to `RegionDrop.cs`; border and reorder drags in `MapCanvas.Regions.cs`.
- [x] T253 [A9] REFACTOR: Re-run `DeskTests` and `UiTests`.
- [x] T254 [A9] RED (unit): `RegionCommandsTests.Add_WithSubRegion_PrintsItsOrder` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `--sub-region`.
- [x] T255 [A9] RED (unit): `RegionCommandsTests.Add_WithSubRegionAndShape_FailsAsUsage` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `--sub-region`.
- [x] T256 [A9] RED (unit): `RegionCommandsTests.Arrange_WithAfter_Reorders` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `--after`.
- [x] T257 [A9] RED (unit): `RegionCommandsTests.ShareEqually_PrintsTheRegion` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no such verb.
- [x] T258 [A9] GREEN: Add `--sub-region` to `region add`, `--after` to `arrange` and the `share-equally` verb in `RegionCommands.cs` (D8).
  - *Note:* a sub-region's home level is now always in its `levels`, so its order prints before it is arranged there.
- [x] T259 [A9] REFACTOR: Re-run `CliTests`.

## Phase 12: A10 — Edit, rename, color and remove a region (request 7, 11; flows edit-remove-region, set-color, change-region)

**Goal:** every detail can be changed, and removing never removes a node. **Test on its own:** Core rule tests, dialog tests, UI tests, and `region edit` / `remove`.

- [x] T260 [P] [A10] RED (unit): `SoftwareSystemRegionTests.EditRegion_WithANewId_KeepsPlacementsNestingMiddlesAndConnections` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `EditRegion`.
- [x] T261 [A10] RED (unit): `SoftwareSystemRegionTests.EditRegion_MadeSolid_LetsGoOfWhatItSurrounds` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `EditRegion`.
- [x] T262 [A10] RED (unit): `SoftwareSystemRegionTests.RemoveRegion_RemovesNestedRegionsAndGivesTheirNodesToTheRegionAround` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `RemoveRegion`.
- [x] T263 [A10] RED (unit): `SoftwareSystemRegionTests.RemoveRegion_AMiddleLayer_MakesTheOuterSurroundTheInner` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `RemoveRegion`.
- [x] T264 [P] [A10] RED (unit): `OpenSystemApiRegionTests.RegionRemovalCheckFor_ListsNestedRegionsAndConnections` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: no such read.
- [x] T265 [P] [A10] RED (unit): `RemoveItemsChangeTests.ApplyTo_WithRegions_RemovesThemInOneChange` in `CoreTests/Editing/Changes/RemoveItemsChangeTests.cs`. Fails: regions aren't taken.
- [x] T266 [A10] GREEN: Add `EditRegion` and `RemoveRegion` to `SoftwareSystem.Regions.cs`; `EditRegion`, `SetRegionColor`, `RemoveRegion` and `RegionRemovalCheckFor` to `IOpenSystem.cs`, `OpenSystemApi.Regions.cs` and the fake; `EditRegionChange.cs` and `RemoveRegionChange.cs`; regions in `RemoveItemsChange.cs`.
  - *Note:* the rules are in `SoftwareSystem.RegionEdits.cs`, with `RegionRemoval.cs` for what goes along. Levels inside a removed region are dropped, and what was last changed there moves to that region's home level.
- [x] T267 [A10] REFACTOR: Re-run `CoreTests`.
- [x] T268 [P] [A10] RED (unit): `RegionDialogViewModelTests.ForEdit_ASubRegion_HasNoShapeChoice` in `DeskTests/ViewModels/RegionDialogViewModelTests.cs`. Fails: no `ForEdit`.
- [x] T269 [P] [A10] RED (unit): `RenameRegionDialogViewModelTests.Accept_ChangesOnlyTheIdAndName` in `DeskTests/ViewModels/RenameRegionDialogViewModelTests.cs`. Fails: no such dialog.
- [x] T270 [P] [A10] RED (unit): `RegionColorDialogViewModelTests.Accept_SetsOnlyTheColor` in `DeskTests/ViewModels/RegionColorDialogViewModelTests.cs`. Fails: no such dialog.
- [x] T271 [P] [A10] RED (unit): `RegionLevelActionsTests.RemoveSelected_WithNestedRegions_AsksWithAList` in `DeskTests/ViewModels/RegionLevelActionsTests.cs`. Fails: regions can't be removed.
- [x] T272 [A10] RED (unit): `RegionLevelActionsTests.RemoveSelected_WithNoneNested_DoesntAsk` in `DeskTests/ViewModels/RegionLevelActionsTests.cs`. Fails: regions can't be removed.
- [x] T273 [P] [A10] RED (UI): `RegionTests.EditRenameAndColor_FromTheMenu_ChangeTheRegion` in `UiTests/RegionTests.cs`. Fails: no such menu items.
- [x] T274 [A10] RED (UI): `RegionTests.Delete_RemovesTheRegionAndKeepsItsNodes` in `UiTests/RegionTests.cs`. Fails: Delete ignores regions.
- [x] T275 [A10] GREEN: Add `ForEdit` to `RegionDialogViewModel.cs`; `RenameRegionDialogViewModel.cs`, `RegionColorDialogViewModel.cs`, `Views/RegionColorDialog.axaml(.cs)`; Edit…, Rename…, Color… and Remove in `RegionMenu.cs`; region removal in `MapLevelViewModel.cs`.
- [x] T276 [A10] REFACTOR: Re-run `DeskTests` and `UiTests`.
- [x] T277 [A10] RED (unit): `RegionCommandsTests.Edit_WithParentSubRegionOrMiddleOf_SavesAllOrNothing` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `edit`.
- [x] T278 [A10] RED (unit): `RegionCommandsTests.Edit_MadeSolid_ReportsTheSurroundingThatEnded` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `edit`.
- [x] T279 [A10] RED (unit): `RegionCommandsTests.Remove_ReportsRemovedRegionsAndLinksWithoutAsking` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `remove`.
- [x] T280 [A10] GREEN: Add `edit` (`--new-id`, `--name`, `--description`, `--shape`, `--hollow`, `--color`, `--parent`, `--sub-region`, `--middle-of`) and `remove` to `RegionCommands.cs`.
- [x] T281 [A10] REFACTOR: Re-run `CliTests`.

## Phase 13: A11 — Collapse and expand a region (request 10; flow collapse-expand)

**Goal:** a closed region ends its nodes' lines as "depends on", in that window only. **Test on its own:** map builder tests, layout tests and a UI test.

- [x] T282 [A11] RED (unit): `CodeMapBuilderRegionTests.Build_ALineIntoAClosedRegion_EndsAtItAsDependsOnEvenInALoop` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: `RollUpFor` doesn't know regions.
- [x] T283 [A11] RED (unit): `CodeMapBuilderRegionTests.Build_AClosedRegionsLineAndOneMadeByHand_AreOneLineWithABreakdown` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: `RollUpFor` doesn't know regions.
- [x] T284 [A11] GREEN: Add `InClosedRegion` to `RegionPlacer.cs`, end lines there in `CodeMapBuilder.cs`, and make `IntegrationCatalog.RollUpFor` answer "depends on" when either end is a region.
- [x] T285 [A11] REFACTOR: Re-run `CoreTests`.
- [x] T286 [P] [A11] RED (unit): `OnionLayoutTests.ShownSizes_WithAClosedInnerLayer_PullsInTheInnerEdgeAndKeepsTheOuter` in `DeskTests/Map/OnionLayoutTests.cs`. Fails: no `ShownSizes`.
- [x] T287 [P] [A11] RED (unit): `RegionLayoutTests.FittedSize_OfAClosedHollowRegion_IsAThinBandWithItsName` in `DeskTests/Map/RegionLayoutTests.cs`. Fails: closed regions aren't handled.
- [x] T288 [P] [A11] RED (unit): `RegionSlicerTests.SlicesOf_AClosedSubRegion_IsOnlyAsBigAsItsName` in `DeskTests/Map/RegionSlicerTests.cs`. Fails: closed regions aren't handled.
- [x] T289 [P] [A11] RED (UI): `ExpandTests.CollapsingARegion_HidesItsNodesInThatWindowOnly` in `UiTests/ExpandTests.cs`. Fails: regions have no toggle.
- [x] T290 [A11] GREEN: Add `ShownSizes` to `OnionLayout.cs` and closed sizes to `RegionLayout.cs` and `RegionSlicer.cs`; treat a region as open unless it's in the level's `Collapsed` set in `MapLevelViewModel.cs`; draw the toggle in `MapCanvas.Regions.cs`.
  - Note: `OnionLayout.ShownSizes` wasn't needed. `SizeLayers` already pulls the inner edge in, and `RegionSpots` remembers an outer layer's size when it was never saved. So the T286 and T288 tests are in `RegionLayoutTests.cs`, with one more in `BoxPlacementsTests.cs`. A closed region's edges, and borders next to a closed sub-region, can't be dragged.
- [x] T291 [A11] REFACTOR: Re-run `DeskTests` and `UiTests`.

## Phase 14: A12 — Open a region as its own level (request 2.5; flow open-region)

**Goal:** double-click, new tab and new window show only what's in the region. **Test on its own:** builder, level and navigation tests, and a UI test.

- [x] T292 [A12] RED (unit): `CodeMapBuilderRegionTests.BuildRegionLevel_ShowsAllItsNodesAndNestedRegionsButNotWhatItSurrounds` in `CoreTests/CodeMaps/CodeMapBuilderRegionTests.cs`. Fails: no region scope.
- [x] T293 [A12] GREEN: Add `BuildRegionLevel` to `CodeMapBuilder.cs` and the region scope to `CodeMapMapper.cs`.
  - Note: `BuildRegionLevel` is in a new `CodeMapBuilder.Regions.cs`, since the builder's own file is long. `CodeMapMapper` needed nothing: it already maps a region's box as a scope. The map's path names each region around the opened one, for the breadcrumbs.
- [x] T294 [A12] REFACTOR: Re-run `CoreTests`.
- [x] T295 [A12] Pure refactor: move today's component, build unit and external system menu items into `Desktop/ViewModels/NodeMenus.cs`, used by `SystemLevelViewModel.cs`, `ComponentLevelViewModel.cs` and `WorldLevelViewModel.cs`. Re-run `DeskTests` and `UiTests`; nothing may change.
- [x] T296 [P] [A12] RED (unit): `RegionLevelViewModelTests.Boxes_AreTheRegionsContentsWithEachKindsOwnMenu` in `DeskTests/ViewModels/RegionLevelViewModelTests.cs`. Fails: no `RegionLevelViewModel`.
- [x] T297 [A12] RED (unit): `RegionLevelViewModelTests.Breadcrumbs_AreWorldSystemEachRegionAroundItThenItself` in `DeskTests/ViewModels/RegionLevelViewModelTests.cs`. Fails: no `RegionLevelViewModel`.
- [x] T298 [P] [A12] RED (unit): `MapPlaceTests.Above_ARegion_IsTheSystemLevelWhenTheViewIsOff` in `DeskTests/ViewModels/MapPlaceTests.cs`. Fails: no `ForRegion`.
- [x] T299 [P] [A12] RED (unit): `SystemMapViewModelTests.TurningTheViewOffOrRemovingTheRegion_MovesItsTabsUp` in `DeskTests/ViewModels/SystemMapViewModelTests.cs`. Fails: tabs can't show regions.
- [x] T300 [P] [A12] RED (UI): `DrillDownTests.DoubleClickingARegion_OpensIt` in `UiTests/DrillDownTests.cs`. Fails: regions don't open.
- [x] T301 [A12] GREEN: Add `Desktop/ViewModels/RegionLevelViewModel.cs`; `ForRegion` and `Above` in `MapPlace.cs` and `MapPlaceKind.cs`; `LevelFor` in `SystemMapViewModel.cs`, and moving tabs up when the view goes off or the region is gone.
  - Note: `RegionLevelViewModel` extends `CodeLevelViewModel` instead of `MapLevelViewModel`, since it reads, opens and expands boxes the same way. `MapPlace.ForCode` gives a region's place for a region's box, so every caller that has a box gets it right. Removing an opened region moves its tabs to the region around it, or the system's level. A new region, or something dropped on empty space, goes in the opened region. New links by hand between build units or external systems are still drawn on their own levels.
- [x] T302 [A12] REFACTOR: Re-run `DeskTests` and `UiTests`.
- [x] T303 [A12] RED (unit): `MapCommandsTests.Show_WithARegionScope_PrintsWhatsInIt` in `CliTests/Commands/MapCommandsTests.cs`. Fails: `region:<id>` has no map yet.
  - Note: A guard test: `region:<id>` was already read as a scope (A10), so T304 needed no code.
- [x] T304 [A12] GREEN: Pass the region scope through `Cli/Commands/MapCommands.cs`.
- [x] T305 [A12] REFACTOR: Re-run `CliTests`.

## Phase 15: A13 — Change regions in a plan (request 13; flows plan-region-changes, plan-changes; D2, D7)

**Goal:** with a plan open every region write goes into the plan, shows in its colors and can be reverted; reordering is saved but isn't a change. **Test on its own:** Core planning tests, a plan file round trip, UI tests of colors and the change list, and `region revert`.

- [x] T306 [P] [A13] RED (unit): `OpenSystemApiRegionPlanTests.EveryRegionWrite_UnderAPlan_ChangesThePlanAndNotTheActualState` in `CoreTests/ApiAdapters/OpenSystemApiRegionPlanTests.cs`. Fails: region writes throw under a plan.
- [x] T307 [P] [A13] RED (unit): `OverlayMergeTests.Merge_AddsRegionsBeforeTheirPlacements` in `CoreTests/Planning/OverlayMergeTests.cs`. Fails: no region entries.
- [x] T308 [A13] RED (unit): `OverlayMergeTests.Merge_AChangeToARegionOrNodeThatsGone_IsFlaggedAndLeftOut` in `CoreTests/Planning/OverlayMergeTests.cs`. Fails: no region entries.
- [x] T309 [P] [A13] RED (unit): `PlannedSystemTests.StatusOf_ARegionANodeIsPlacedIn_IsModifiedAndTheNodeIsnt` in `CoreTests/Planning/PlannedSystemTests.cs`. Fails: no region entries.
- [x] T310 [A13] RED (unit): `PlannedSystemTests.StatusOf_BothRegions_AreModifiedWhenOneGoesInTheOthersMiddle` in `CoreTests/Planning/PlannedSystemTests.cs`. Fails: no region entries.
- [x] T311 [A13] RED (unit): `PlannedSystemTests.ChangedPlaces_LeavesOutASubRegionThatWasOnlyReordered` in `CoreTests/Planning/PlannedSystemTests.cs`. Fails: no region entries (D7).
- [x] T312 [P] [A13] RED (unit): `PlanEditorTests.Revert_ASubRegion_KeepsItsNewPlace` in `CoreTests/Planning/PlanEditorTests.cs`. Fails: no region entries (D7).
- [x] T313 [A13] RED (unit): `PlanEditorTests.EditRegion_WithANewId_CarriesItsPlacementEntries` in `CoreTests/Planning/PlanEditorTests.cs`. Fails: no region entries.
- [x] T314 [P] [A13] RED (unit): `PlanChangeTreeTests.Build_ListsPlacementsUnderTheirRegion` in `CoreTests/Planning/PlanChangeTreeTests.cs`. Fails: no region entries.
- [x] T315 [P] [A13] RED (integration): `JsonSystemFolderStorePlanTests.SaveThenLoad_KeepsRegionAndPlacementEntries` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs`. Fails: plan files can't hold them.
- [x] T316 [A13] GREEN: Add `Core/Planning/Entries/RegionEntry.cs` (details, `hollow`, `parent`, `middle`, `subRegionNumber`, `arrangement.<part>.<level>`) and `RegionPlacementEntry.cs`; `ForRegion` and `ForRegionPlacement` in `PlanItemRef.cs`; field names in `PlanFields.cs`; the kinds in `PlanEntry.cs`, `PlanItemNames.cs` and `Core/Storage/PlanItemFileDocument.cs` and `PlanFiles.cs`.
  - Note: An entry also holds the region's `home`, so an empty region a plan adds shows on the level it was added on. Its fields name regions and levels as the actual state does, so a new ID needs no change to the entries of what's in it. `MapLevelText` writes a level as text and `RegionFields` turns a region into fields and back.
- [x] T317 [A13] GREEN: Handle them in `OverlayMerge.cs` (placements last), `PlanEditor.cs`, `PlannedSystem.cs` (both regions of a middle modified; a place alone is no change), `PlanChangeTree.cs` and `ApiAdapters/PlanMapper.cs` (with each region's level); send every region write through `SetPlanEntryChange` as one step in `OpenSystemApi.Regions.cs`, and drop the A2 refusal.
  - Note: Each write is made on a copy of the planned system, and `RegionPlanEdits` compares the two to get the edits, so a plan always shows what the write would do without one. A region the plan removes stays drawn, marked removed, with what's in it. A node taken out of its region is listed under the region it left.
- [x] T318 [A13] REFACTOR: Keep the "not a change" fields in one named list. Re-run `CoreTests` and `CoreIT`.
- [x] T319 [P] [A13] RED (unit): `PlanChangesViewModelTests.PickingARegionChange_TurnsTheViewOnAndGoesToIt` in `DeskTests/ViewModels/PlanChangesViewModelTests.cs`. Fails: `JumpTo` doesn't know regions.
- [x] T320 [P] [A13] RED (unit): `PlanItemRefsTests.ARegionBox_IsTheRegion` in `DeskTests/ViewModels/PlanItemRefsTests.cs`. Fails: no region mapping.
- [x] T321 [P] [A13] RED (unit): `PlanItemDetailsViewModelTests.ARegionDraft_AsksForShapeHollowAndColor` in `DeskTests/ViewModels/PlanItemDetailsViewModelTests.cs`. Fails: no region draft.
- [x] T322 [P] [A13] RED (UI): `PlanColorTests.AModifiedRegion_KeepsItsFillAndGetsADashedPlanBorder` in `UiTests/PlanColorTests.cs`. Fails: region borders ignore plans.
- [x] T323 [P] [A13] RED (UI): `PlanPaletteTests.DraggingRegionFromThePalette_AddsItInThePlan` in `UiTests/PlanPaletteTests.cs`. Fails: no Region entry.
- [x] T324 [P] [A13] RED (UI): `PlanChangesTests.RevertChange_OnARegion_PutsItBack` in `UiTests/PlanChangesTests.cs`. Fails: regions aren't listed.
- [x] T325 [A13] GREEN: Update `JumpTo` in `SystemMapViewModel.cs`, `PlanItemRefs.cs`, `PlanChangeLayout.cs`, `PlanChangePath.cs` and `PlanReverter.cs`; the Region entry in `PaletteViewModel.cs` and `PaletteItemKind.cs`; the draft in `PlanItemDetailsViewModel.cs` and `Views/PlanItemDetailsPanel.axaml`; plan borders in `MapCanvas.Regions.cs`.
  - Note: Also added the plan status on `RegionDto`, Revert Change on a region's menu, and `NewRegion`, which the dialog and the draft share. T320 was already met, so its test is a guard. A region dropped from the palette goes in the innermost region, or empty middle, under it.
- [x] T326 [A13] REFACTOR: Re-run `DeskTests` and `UiTests`.
- [x] T327 [P] [A13] RED (unit): `RegionCommandsTests.Revert_WithNode_TakesBackOnlyThatPlacement` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `revert`.
- [x] T328 [P] [A13] RED (unit): `PlanShowChangeTreeTests.Show_ListsRegionsAndNodesInThem` in `CliTests/Commands/PlanShowChangeTreeTests.cs`. Fails: no text for them.
- [x] T329 [A13] GREEN: Add `revert` (`--node`) to `RegionCommands.cs`; `node-in-region:<box>` in `ScopeText.cs`; regions in `SystemCommands.cs`' change tree; plan status in `RegionOutput.cs`.
  - Changed: `SystemCommands.cs` needed no edit, and plan status was already in `OutputMapper.RegionOf`.
- [x] T330 [A13] REFACTOR: Re-run `CliTests`.

## Phase 16: A14 — Reset the layout (request 8.4; flow reset-layout)

**Goal:** Reset Layout also clears the level's saved arrangements, keeping onions and sub-regions. **Test on its own:** a Core rule test, a UI test and `region arrange --reset`.

- [x] T331 [P] [A14] RED (unit): `SoftwareSystemRegionTests.ResetRegions_ClearsThatLevelAndKeepsMiddlesAndSubRegions` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: no `ResetRegions`.
- [x] T332 [P] [A14] RED (unit): `OpenSystemApiRegionPlanTests.ResetRegions_UnderAPlan_GoesIntoThePlan` in `CoreTests/ApiAdapters/OpenSystemApiRegionPlanTests.cs`. Fails: no `ResetRegions`.
- [x] T333 [P] [A14] RED (unit): `MainWindowViewModelTests.ResetLayout_WhileReadOnlyOrWithRegionsOff_ResetsOnlyNodes` in `DeskTests/ViewModels/MainWindowViewModelTests.cs`. Fails: nothing resets regions.
- [x] T334 [P] [A14] RED (UI): `ViewMenuTests.ResetLayout_SaysRegionsAreResetAndResetsThem` in `UiTests/ViewMenuTests.cs`. Fails: nothing resets regions.
- [x] T335 [P] [A14] RED (unit): `RegionCommandsTests.Arrange_WithReset_ClearsTheLevel` in `CliTests/Commands/RegionCommandsTests.cs`. Fails: no `--reset`.
- [x] T336 [A14] GREEN: Add `ResetRegions` to `SoftwareSystem.Regions.cs` (through `ArrangeRegionsChange`), `IOpenSystem.cs`, `OpenSystemApi.Regions.cs`, the fake and `MapLevelViewModel.cs`; call it from `ResetLayout` in `MainWindowViewModel.cs` with the longer question; add `--reset` in `RegionCommands.cs`.
  - Changed: the reset is its own change, `ResetRegionsChange`, as every other kind of edit is. The desktop waits for the reload before laying out again. The methods are in `SoftwareSystem.RegionArrangements.cs`.
- [x] T337 [A14] REFACTOR: Re-run `CoreTests`, `DeskTests`, `UiTests` and `CliTests`.

## Phase 17: A15 — Placements follow their nodes (request 4.8, 14.1; flow follow-nodes)

**Goal:** renames, moves, removals and refreshes keep placements right, and never lose one for code this machine hasn't read. **Test on its own:** Core change tests.

- [x] T338 [P] [A15] RED (unit): `SoftwareSystemRegionTests.RenamingOrMovingANode_RePointsItsPlacementAndLevels` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: placements keep the old name.
- [x] T339 [A15] RED (unit): `SoftwareSystemRegionTests.RemovingANode_DropsItsPlacementAndItsLevelsArrangements` in `CoreTests/Systems/SoftwareSystemRegionTests.cs`. Fails: placements stay behind.
- [x] T340 [P] [A15] RED (unit): `GenerateCodeChangeTests.ApplyTo_WhenAPlacedNodeIsGoneFromTheCode_DropsItsPlacementAndKeepsTheRegion` in `CoreTests/Editing/Changes/GenerateCodeChangeTests.cs`. Fails: refresh ignores regions.
- [x] T341 [A15] RED (unit): `GenerateCodeChangeTests.ApplyTo_WhenAPlacedNodeWasNeverHere_KeepsItsPlacement` in `CoreTests/Editing/Changes/GenerateCodeChangeTests.cs`. **Guard test**: a placement not on this machine must survive the pruning added here.
- [x] T342 [A15] RED (unit): `GenerateCodeChangeTests.ApplyTo_WhenAPlacedNodeNowSitsInsideAnother_KeepsTheOuterPlacement` in `CoreTests/Editing/Changes/GenerateCodeChangeTests.cs`. Fails: refresh ignores regions.
- [x] T343 [P] [A15] RED (unit): `ComponentChangeTests.EditComponentChange_WithANewId_WritesTheFilesOfRegionsHoldingIt` in `CoreTests/Editing/Changes/ComponentChangeTests.cs`. Fails: region files aren't written.
- [x] T344 [P] [A15] RED (unit): `BuildUnitChangeTests.EditBuildUnitChange_WithANewId_WritesTheFilesOfRegionsHoldingIt` in `CoreTests/Editing/Changes/BuildUnitChangeTests.cs`. Fails: region files aren't written.
- [x] T345 [A15] GREEN: Add `RePointRegions` and `PruneRegionPlacements(before)` to `SoftwareSystem.Regions.cs`; call them beside `RePointLinks` and in `GenerateCodeChange.cs`; write changed regions' files from the component, build unit, external system, package group and code move changes, with a helper in `RegionFiles.cs`.
  - Changed: the methods are in their own part, `SoftwareSystem.RegionFollowing.cs`. `before` is a `PlacesInUse`: what regions named that was here before the read. Levels that are gone are dropped too, and a region last changed on one is drawn on the system's level.
  - Added: `MovingOrRenamingCodeInAPlan_RePointsItsPlacementAndLevels`, for code a plan moves or renames, and `EditComponent_UnderAPlan_KeepsItInItsRegionWithNoRegionChange`.
- [x] T346 [A15] REFACTOR: Re-run `CoreTests` and `CoreIT`.

## Phase 18: A16 — Find, select, hide and comment on regions (request 12; flow find-select-hide-comment)

**Goal:** the map's other features take regions. **Test on its own:** one test per feature.

- [x] T347 [P] [A16] RED (unit): `OpenSystemApiRegionTests.Find_WithShowsRegions_FindsARegionByName` in `CoreTests/ApiAdapters/OpenSystemApiRegionTests.cs`. Fails: `Find` ignores regions.
- [x] T348 [P] [A16] RED (unit): `ThreadResolverTests.Resolve_ACommentOnARegion_FindsItAfterARename` in `CoreTests/Planning/Feedback/ThreadResolverTests.cs`. Fails: no region targets.
- [x] T349 [A16] GREEN: Search regions in `Find` in `OpenSystemApi.cs`; resolve `ForRegion` in `Core/Planning/Feedback/ThreadResolver.cs` and `Core/Storage/NoteTargetFileDocument.cs`.
  - Changed: T348's test passed at once, since plan items already name regions, so it's kept as a guard. What was missing got its own RED tests: a line at a region resolves through a link of a node in it, and a region's comment shows on the level the region is drawn on (`ThreadShownPlaceTests`).
  - Added: searching from inside a region finds what's in it first (`Find_FromInsideARegion_FindsWhatsInItFirst`).
- [x] T350 [A16] REFACTOR: Re-run `CoreTests`.
- [x] T351 [P] [A16] RED (unit): `FindDialogViewModelTests.Search_WithTheViewOff_LeavesRegionsOut` in `DeskTests/ViewModels/FindDialogViewModelTests.cs`. Fails: Find never asks for regions.
- [x] T352 [P] [A16] RED (unit): `CommentMenuTests.OnARegion_StartsAThreadOnIt` in `DeskTests/ViewModels/CommentMenuTests.cs`. Fails: no region target.
- [x] T353 [P] [A16] RED (unit): `OnionLayoutTests.ShownSizes_WithAHiddenLayer_LeavesAGap` in `DeskTests/Map/OnionLayoutTests.cs`. Fails: hidden layers aren't passed on.
  - Changed: the test is `BoxPlacementsTests.Sync_WithAHiddenLayer_LeavesAGap`, once per layer, because `OnionLayout.ShownSizes` was never needed. A hidden layer is laid out with the rest and just not drawn.
- [x] T354 [P] [A16] RED (UI): `SelectionTests.CtrlDrag_SelectsARegionOnlyWhenItsWholeOutlineIsInside` in `UiTests/SelectionTests.cs`. Fails: works from outlines after A3; if it passes at once, keep it as a guard test.
  - Passed at once, so it stays as a guard test.
- [x] T355 [P] [A16] RED (UI): `HideTests.HidingAnOnionLayer_LeavesAGapAndHidingASubRegionFreesItsSpace` in `UiTests/HideTests.cs`. Fails: hidden layers aren't passed on.
  - Added: `HidingAnOnionLayerInsideARegion_LeavesAGap`, for an onion nested in a region. A sub-region already closed the gap, so that half is a guard.
- [x] T356 [A16] GREEN: Pass `ShowsRegions` in `FindDialogViewModel.cs`; region targets in `CommentMenu.cs`, and picking a comment on a region turns the view on in `PlanCommentsViewModel.cs`; pass hidden onion layers to the canvas from `MapLevelViewModel.cs`.
  - Changed: `SystemMapViewModel.ShowThread` turns the view on, because every way of opening a comment goes through it. Region connections take comments too (request 12). `CommentMenu.cs` needed no edit; the region menu in `MapLevelViewModel.cs` did.
- [x] T357 [A16] REFACTOR: Re-run `DeskTests` and `UiTests`.
- [x] T358 [P] [A16] RED (unit): `FindCommandTests.Find_FindsARegion` in `CliTests/Commands/FindCommandTests.cs`. Fails: `find` never asks for regions.
- [x] T359 [P] [A16] RED (unit): `CommentCommandsTests.Add_OnARegion_StartsAThread` in `CliTests/Commands/CommentCommandsTests.cs`. Fails: `region:<id>` isn't a target.
- [x] T360 [A16] GREEN: Ask with `ShowsRegions` in `Cli/Commands/FindCommand.cs`; take `region:<id>` as a target and for `--inside` in `CommentCommands.cs`.
  - Changed: the target is read in `ScopeText.cs`, which `CommentCommands.cs` already uses for both.
- [x] T361 [A16] REFACTOR: Re-run `CliTests`.

## Final phase: Polish

- [x] T362 [P] Apply every change in [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/`.
- [x] T363 [P] Update `docs/cli/commands.md`, `answers-and-failures.md`, `vizarchitect.1` and `guides/` for the `region` group and the changed commands. `ShippedDocsTests` must pass.
- [x] T368 RED (Core unit, added): `Find_FromTheSystemsOwnScope_FindsWhatItsLevelShows`: an explicit system scope finds the same as leaving the scope out. Then GREEN: `ItemFinder.Find` treats the two alike.
  - Found while checking the CLI docs: `find Orders --scope system` found nothing. Older than regions.
- [x] T364 [P] Make the request's domain changes: `/mich-docs-init-domain-concept "Region" Map`, `/mich-docs-init-domain-concept "Architectural Shape View" Workspace`, then every entry under **Redefines** in [request.md](request.md).
- [x] T365 Search for anything this work left unused and delete it, including the A2 plan refusal.
- [x] T369 RED (Desktop unit, then headless UI, added): `SizeLayers_WhenALayerCantSayHowMuchToGrow_FindsTheSmallestStepInAFewTries` and `DraggingAnEdge_LaysTheRegionOutOnceAFrameAtMost`. Guards: `TryRegions_TurningARegionFurther_PlacesEverythingAsTurningItAtOnce`, `TryRegions_TurningARegionOnceItsResized_KeepsTheNewSize`. Then GREEN: sizing and turning an onion is as smooth as dragging a box.
  - Found in T366: turning the onion drew 8 times a second and sizing it 13, against 46 for a box, because every pointer move worked out the whole fit again.
  - Now a drag is laid out once a frame at most, turning reuses the fit, the size search jumps instead of creeping, and measuring a spot against an outline is cheaper (`PolygonSides`). One fit of a test onion went from 43 ms to 11 ms.
- [x] T366 Try it by hand in the app on a real system: drag, resize and turn a region with 50 boxes and an onion with a divided band, and check it's as smooth as dragging a box. Pick near-white and near-black colors. Report anything that isn't smooth.
- [x] T367 Run `dotnet test VizArchitect.sln` and the performance suite in Release. All must pass.
  - Every test in the solution and in the performance suite passes. Three timing tests failed before any region code too, and were fixed afterwards: the save target is now 200 ms, and Expand Diffs no longer tries a box that never opens forever.

---

## Dependencies (action completion order)

```text
Setup → Foundational: Track M (map math, ends at the look in T039) and Track C (Core), side by side
  → A1 Save and open
  → A2 Add
      → A3 Show (needs Track M)
          → A4 Turn the view on and off
          → A5 Connect
              → A6 Place and nest
                  → A7 Move, resize, rotate
                      → A8 Surround
                          → A9 Divide
                              → A10 Edit, color, remove
                                  → A11 Collapse
                                  → A12 Open (also needs A4)
                                      → A15 Follow nodes
                                  → A13 Plans → A14 Reset layout
                                      → A16 Find, select, hide, comment (also needs A11)
→ Polish
```

## Parallel examples

- **Foundational:** Track M and Track C touch different projects, so they can run side by side throughout.
- **A2, A5–A10:** once the Core GREEN task is done, the desktop and command-line tasks are independent.
- **A3:** the performance test, the drawing and `map show` are independent after the Core GREEN task.
- **A5:** the catalog, link rule and storage RED tasks are in different files.
- **A13:** the merge, planned system, editor, change tree and plan file RED tasks are in different files.
- **A11 and A12**, and **A14 and A15**, can run side by side.
- `[P]` marks the first test in each file of a group: those can be written together. Later tests in the same
  file follow it in order.

## Implementation strategy

1. **Prove the drawing first:** Setup, then Track M up to T039. If a ring with eight sub-regions doesn't look
   good, it's cheap to change now.
2. **First increment: Track C, then A1 to A4.** Regions can be added, saved, shown and turned off in both apps.
3. **A5 to A9:** connect, fill, arrange, surround and divide. This is where onions and rings become usable.
4. **A10 to A12**, then **A13 to A16**. Don't release before A13: until then regions can't be changed in a plan.
5. **Polish.**

## Summary

**380 tasks**, 252 of them tests. 112 are marked `[P]`. 13 were added while building: T039a–T039h, T080a, T117a,
T141a, T368 and T369.

| Action | Tasks | Count |
|---|---|---|
| Setup, Foundational and Polish | the rest | 71 |
| A1 Save and open | T056–T066 | 11 |
| A2 Add | T067–T093, T080a | 28 |
| A3 Show | T094–T125, T117a | 33 |
| A4 Turn the view on and off | T126–T131 | 6 |
| A5 Connect | T132–T150, T141a | 20 |
| A6 Place and nest | T151–T187 | 37 |
| A7 Move, resize, rotate | T188–T210 | 23 |
| A8 Surround | T211–T232 | 22 |
| A9 Divide | T233–T259 | 27 |
| A10 Edit, color, remove | T260–T281 | 22 |
| A11 Collapse | T282–T291 | 10 |
| A12 Open | T292–T305 | 14 |
| A13 Plans | T306–T330 | 25 |
| A14 Reset layout | T331–T337 | 7 |
| A15 Follow nodes | T338–T346 | 9 |
| A16 Find, select, hide, comment | T347–T361 | 15 |

How each action is tested on its own is at the top of its phase. No suite's **When to use** is missing or `TBD`.

## Known gaps

Found while building and testing this work, and not fixed. They aren't tasks of this spec, so they have no
checkbox; each needs its own bug or request.

**In the app**

- Find doesn't select or center the item the first time it opens a code level. Older than regions.
- On a component's level, a build unit in another component can't be opened when the only links to it point at
  deleted members. Expand Diffs no longer hangs on one. Older than regions.
- `find --scope world` misses components and build units without `--everywhere`. Older than regions.
- A solid region turned almost back to upright stays larger than it needs to be: only an exactly upright one is
  packed tightly.
- Automatic onion sizes may have shifted slightly with the faster size search (T369). Not measured.

**In testing**

- Drag smoothness has no automated test. T366 measured it by hand on a virtual Linux screen, not on a real
  display, Windows or macOS.
- The loading bar while saving, and Expand Diffs after its fix, are covered by automated tests but haven't been
  tried by hand in the app.
- The command line release tests (`VizArchitect.App.Cli.ReleaseTests`) weren't run.
- Five timing tests need `MIREAD_SOURCE` (the path to a copy of MiRead), and the performance suite's `usage.md`
  doesn't say so.
- Most timing tests have no time limit, so one that hangs blocks the whole suite.

**Cleanup**

- The build has older warnings, such as MVVMTK0034 in `SystemMapViewModel.cs`.
- `RePointGroupHomes` (Core) and `LastGroupHome` (the fake) keep their old wording.
- The region domain docs aren't in Confluence, because no space is recorded for them.
- `ontology.ttl` was checked by a script only, not by a real Turtle parser.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN
  task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task
  names its suite.

**Fixed while checking:** C2: `CodeLevelViewModel`, the pattern IDs and `--inside` had no task; added to A3, A5
and A16. Order: placing, surrounding and removing need connections to exist, so Connect moved ahead of them,
with the nesting check it relies on. C5: the release suite was considered and isn't needed.

**Checked again after building:** C2: every class in the design is in the source, except those of decision
options that weren't chosen. C5: how smooth a drag is has no suite, since the performance suite times only Core;
T369 is covered by unit and UI tests that count the work done, and was measured by hand.
