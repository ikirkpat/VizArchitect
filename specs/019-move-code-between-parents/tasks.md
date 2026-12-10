# Tasks: Move code items between parents (019)

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (decisions
D1–D5 decided).

## Test commands

| What | Command |
|---|---|
| One unit test class or test | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` (same for `tests/Apps/VizArchitect.App.Desktop.Tests`, `tests/Apps/VizArchitect.App.Cli.Tests`) |
| One headless UI test | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| One performance test | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release --filter "FullyQualifiedName~<Test>" -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |
| Performance suite | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Before writing any code, load the conventions with the `mich-write-code` skill (AGENTS.md).

Paths: `Core/` = `src/Core/VizArchitect.Core/`, `Api/` = `src/Core/VizArchitect.Core.Api/`,
`Desktop/` = `src/Apps/VizArchitect.App.Desktop/`, `Cli/` = `src/Apps/VizArchitect.App.Cli/`,
`CoreTests/` = `tests/Core/VizArchitect.Core.Tests/`, `DesktopTests/` =
`tests/Apps/VizArchitect.App.Desktop.Tests/`, `UiTests/` = `tests/Apps/VizArchitect.App.Desktop.UiTests/`,
`CliTests/` = `tests/Apps/VizArchitect.App.Cli.Tests/`, `PerfTests/` =
`tests/Core/VizArchitect.Core.PerformanceTests/`, `Fakes/` = `tests/Apps/VizArchitect.App.Fakes/`.

Action IDs follow the request's breakdown numbers (A1 = "pick the item", … A8 = "recheck it"), so
phases appear in dependency order, not number order.

## Phase 1: Setup

- [x] T001 Run the full suite (`dotnet test VizArchitect.sln`) on `main` and note any test already failing, so later failures can be told apart.

## Phase 2: Foundational (shapes every action uses; no behavior change)

- [x] T002 Change `IOpenSystem.MoveCodeNode` to `MoveCodeNode(CodeBoxRef node, CodeBoxRef toParent, bool removesUnusedLinks = false)` in `Api/IOpenSystem.cs` (`toParent` is a code node, or `CodeBoxRef.ForOwner(owner)` for an owner's top). In `Core/ApiAdapters/OpenSystemApi.cs:561` map a parent in the node's own owner to today's `CodeKey?` path (owner top → null) and refuse any other owner with a `DomainRuleException` for now. Update the callers and fakes: `Desktop/ViewModels/PlanItemDetailsViewModel.cs:384` (the Parent field passes a `CodeBoxRef` in the item's own owner), `Cli/Commands/CodeCommands.cs:313` (`ParentOf` returns a `CodeBoxRef`; none → the item's own owner top), `Fakes/FakeOpenSystem.Plans.cs:280`, `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs:544`.
  - Note: `code add` still uses `ParentOf` (a key); `code move` got its own `MoveParentOf`, which A2 widens. `PlanItemDetailsViewModelTests` updated for the new arguments.
- [x] T003 [P] Add the API records, shapes only: `Api/CodeMoveCheckDto.cs` (`RefusedReason`, `FromOwnerName`, `LinksAdded`, `LinksLeftUnused`), `Api/CodeMoveLinkDto.cs` (`Link`, `SourceName`, `TargetName`), `Api/CodeMoveTargetsDto.cs` (`RefusedReasons: IReadOnlyDictionary<CodeBoxRef, string?>`), and `PlanChangeDto.Follows` (`PlanItemRef?`, always null for now) in `Api/PlanChangeDto.cs`.
- [x] T004 [P] Add the plan entry field names in `Core/Planning/PlanFields.cs`: `OwnerComponentId`, `OwnerBuildUnitId`, `OwnerPackage` (`ownerComponentId`, `ownerBuildUnitId`, `ownerPackage`) and `FollowsKind`, `FollowsComponentId`, `FollowsBuildUnitId`, `FollowsPackage`, `FollowsKey` (`follows…`), following the `Uses…` fields' pattern. Nothing reads them yet.
- [x] T005 Re-run the full suite: nothing has changed behavior.
  - Note: `CliTests/Commands/CodeCommandsPlanTests.cs` `Edit_Move_Remove_UnderAPlan_ChangeIt` updated for the new `MoveCodeNode` arguments.

## Phase 3: A3 Check the move (request 3, D3, D5)

**Goal:** Core can judge a code item's move to any parent in any build unit or package (kind, inside itself, same name or key, build-unit loop) with one rule, and answer it for one target (with its links) or every target, from any thread.
**Test on its own:** `CoreTests/Systems/*` and `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs` pass; `IOpenSystem.CodeMoveTargetsFor` / `CodeMoveCheckFor` answer under a plan without moving anything.

Path finder (shared by the saved-link loop check and the build-unit loop):

- [x] T006 [P] [A3] RED (unit): `LinkPathsTests.Find_WhenTargetIsReachable_ReturnsTheShortestPath` and `Find_WhenTargetIsNotReachable_ReturnsNull` in `CoreTests/Systems/LinkPathsTests.cs`. Fails today: `LinkPaths` doesn't exist.
- [x] T007 [A3] GREEN: add `Core/Systems/LinkPaths.cs`, a static breadth-first `Find<T>(from, to, next)` returning the path or null.
- [x] T008 [A3] REFACTOR: make `SoftwareSystem.Reaches` in `Core/Systems/SoftwareSystem.Integrations.cs` use `LinkPaths.Find` (path != null); `SoftwareSystemIntegrationTests` stays green.

Build-unit dependencies:

- [x] T009 [P] [A3] RED (unit): in `CoreTests/Systems/BuildUnitDependenciesTests.cs`, `Of_CountsSavedPackageReferencesBetweenBuildUnits`, `Of_CountsCodeLinksThatCrossBuildUnits`, `Of_IgnoresPackagesComponentsAndLinksInsideOneBuildUnit`. Fails today: `BuildUnitDependencies` doesn't exist.
- [x] T010 [P] [A3] RED (unit): in `CoreTests/Systems/BuildUnitDependenciesTests.cs`, `WithMove_TakesTheMovedLinksCountFromTheOldPairAndAddsItToTheNew`, `WithMove_ALinkBetweenTheItemAndItsNewBuildUnitNoLongerCounts`, `WithMove_ALinkBetweenTheItemAndItsOldBuildUnitNowCounts`. Fails today: no `WithMove`.
- [x] T011 [P] [A3] RED (unit): in `CoreTests/Systems/BuildUnitDependenciesTests.cs`, `Loop_WhenBuildUnitsDependOnEachOther_ReturnsThePath`, `Loop_WithNoCycle_ReturnsNull`, `LinksNeeded_ReturnsAPackageReferenceForEachPairWithCodeButNoSavedLink`, `LinksUnused_ReturnsSavedPackageReferencesNoCodeUsesAnyMore`. Fails today: no such members.
- [x] T012 [A3] GREEN: add `Core/Systems/BuildUnitDependencies.cs`, a value holding counts per pair of build units: `Of(system)`, `WithMove(movedLinks, fromOwner, toOwner)`, `Loop()` (through `LinkPaths.Find`), `LinksNeeded()`, `LinksUnused(owners)`. One pass over `AllLinks()` with dictionary lookups, never a list search per link (architecture: big systems).
- [x] T013 [A3] REFACTOR: tidy `BuildUnitDependencies` (names, private helpers); its tests stay green.

Links of a moved subtree:

- [x] T014 [P] [A3] RED (unit): `CodeMoveLinksTests.Of_ReturnsEveryCodeLinkIntoOrOutOfTheItemAndAnythingInsideIt` and `Of_MarksWhichEndsAreInsideTheSubtree` in `CoreTests/Systems/CodeMoveLinksTests.cs`. Fails today: `CodeMoveLinks` doesn't exist.
- [x] T015 [A3] GREEN: add `Core/Systems/CodeMoveLinks.cs` (`Of(system, owner, key)`), one pass over the code links.
- [x] T016 [A3] REFACTOR: share the subtree walk with `SoftwareSystem.IsAtOrInside` (`Core/Systems/SoftwareSystem.Planning.cs:435`) where it reads the same; tests stay green.

The one rule (D5):

- [x] T017 [P] [A3] RED (unit): in `CoreTests/Systems/SoftwareSystemCodeMoveTests.cs`, `CodeMoveRefusalOf_AKindThatDoesntFitTheParentInAnotherBuildUnit_IsRefused`, `CodeMoveRefusalOf_AParentInsideTheItem_IsRefused`, `CodeMoveRefusalOf_ASameKindSameNameItemInTheOtherBuildUnit_IsRefused` (request 3.3: today only its own build unit is checked), `CodeMoveRefusalOf_ANodeWithTheSameKeyInTheNewOwner_IsRefused`. Fails today: `CodeMoveRefusalOf` doesn't exist.
- [x] T018 [P] [A3] RED (unit): in `CoreTests/Systems/SoftwareSystemCodeMoveTests.cs`, `CodeMoveVerdictFor_AMoveThatMakesABuildUnitLoop_IsRefusedNamingTheLoop` ("This would make a loop: Web → Domain → Web."), `CodeMoveVerdictFor_AnAllowedMove_GivesTheLinksItAddsAndLeavesUnused`, `CodeMoveVerdictFor_InsideOneOwner_AddsNoLinks`, `CodeMoveVerdictFor_IntoAPackageThatUsesTheSystemsCode_IsAllowed` (request 3.5). Fails today: `CodeMoveVerdictFor` doesn't exist.
- [x] T019 [A3] GREEN: add `Core/Systems/CodeMoveVerdict.cs` and, in `Core/Systems/SoftwareSystem.Planning.cs`, `CodeMoveRefusalOf(owner, key, toOwner, toParent)`, `CodeMoveVerdictFor(owner, key, toOwner, toParent, dependencies, movedLinks)` and `BuildUnitLoopReasonFormat`.
- [x] T020 [A3] REFACTOR: make the in-owner `MovePlannedCodeNode` (`SoftwareSystem.Planning.cs:127`) use `CodeMoveRefusalOf` instead of its inline `RequireKindFits` / `IsAtOrInside` checks; `SoftwareSystemPlannedCodeTests` stays green.

Every target at once (D3):

- [x] T021 [P] [A3] RED (unit): `PlannedCodeMoveTargetsFor_GivesAReasonOrNullForEveryCodeBoxAndOwnerTop` and `PlannedCodeMoveTargetsFor_RefusesEveryTargetInABuildUnitThatWouldMakeALoop` in `CoreTests/Systems/SoftwareSystemCodeMoveTests.cs`. Fails today: no such method.
- [x] T022 [A3] GREEN: add `Core/Systems/CodeMoveTargets.cs` and `SoftwareSystem.PlannedCodeMoveTargetsFor(owner, key)`: builds `BuildUnitDependencies.Of` and `CodeMoveLinks.Of` once, then asks `CodeMoveVerdictFor` per target (loop worked out once per owner).
- [x] T023 [A3] REFACTOR: tidy `PlannedCodeMoveTargetsFor` beside `PlannedCodeLinkTargetsFor`; tests stay green.

The API reads:

- [x] T024 [P] [A3] RED (performance): `CodeMoveTargetsFor_ATypeInMiRead_TakesHalfASecondAtMost` in `PerfTests/CodeMoveTimingTests.cs` (one warm-up call, a type of `SisAdaptersBuildUnitId`, result not empty, ≤ 0.5 s). Add the type's key to `PerfTests/MiReadCopy.cs`. Fails today: `CodeMoveTargetsFor` doesn't exist.
- [x] T025 [P] [A3] RED (unit): in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs`, `CodeMoveTargetsFor_WithNoPlanOpen_Throws`, `CodeMoveTargetsFor_GivesTheVerdictForEveryTarget`, `CodeMoveCheckFor_ARefusedMove_GivesTheReason`, `CodeMoveCheckFor_AnAllowedMove_GivesTheOldOwnersNameAndTheLinksItAddsAndLeavesUnused` (with each link's source and target names), `CodeMoveCheckFor_ChangesNothing`. Fails today: neither read exists.
- [x] T026 [A3] GREEN: add `CodeMoveCheckFor(node, toParent)` and `CodeMoveTargetsFor(node)` to `Api/IOpenSystem.cs` (documented safe from any thread). In `Core/ApiAdapters/OpenSystemApi.cs` both read the current `ReadSnapshot`; add `Core/ApiAdapters/MovePreparation.cs` (node, target, snapshot, verdict) and `PrepareMove(read, node, toParent)`; map to the DTOs. Make `Fakes/FakeOpenSystem.Plans.cs` answer them from `ScriptMoveCheck` / `ScriptMoveTargets`.
- [x] T027 [A3] REFACTOR: tidy the mapping (a small mapper method per DTO next to `PlanMapper`'s style); run the unit tests and T024.

## Phase 4: A4 Carry the connections (request 2, 4, D2)

**Goal:** a plan can move a code item to a parent in another build unit or package, or out of one, with everything inside it and every connection following.
**Test on its own:** `IOpenSystem.MoveCodeNode` to another build unit under a plan, then `CodeMapFor` of the new build unit shows the item and its links in the new place; a refused move leaves the plan unchanged.

Package links (D2):

- [x] T028 [P] [A4] RED (unit): in `CoreTests/Systems/SoftwareSystemPlannedCodeTests.cs`, `AddPlannedCodeLink_FromANodeInAPackage_IsKeptInThePackagesLinks` (fails today: refused, `SoftwareSystem.Planning.cs:190-192`) and `AllLinks_IncludesPackageLinks` (fails: `ExternalPackage` has no `Links`).
- [x] T029 [A4] GREEN: add `Links` and `WithCode(nodes, links)` to `Core/Systems/ExternalPackage.cs`; `AllLinks()` in `Core/Systems/SoftwareSystem.Code.cs` adds every package's links; `AddPlannedCodeLink` stores a link in its source owner.
- [x] T030 [A4] REFACTOR: tidy; `SoftwareSystemPlannedCodeTests` and `SoftwareSystemCodeTests` stay green.

The move on the plan's shown copy:

- [x] T031 [P] [A4] RED (unit): in `CoreTests/Systems/SoftwareSystemCodeMoveTests.cs`, `MovePlannedCodeNode_ToAnotherBuildUnit_TakesEverythingInsideIt` (namespace with its types and members), `MovePlannedCodeNode_ToAnotherBuildUnit_RePointsEveryLinkEndInTheSubtree`, `MovePlannedCodeNode_LinksThatStartInTheSubtree_MoveToTheNewOwnersList` (build unit → build unit, and build unit → package `Links`), `MovePlannedCodeNode_OutOfAPackage_IntoABuildUnit_Works`. Fails today: the method takes no target owner.
- [x] T032 [P] [A4] RED (unit): in `CoreTests/Systems/SoftwareSystemCodeMoveTests.cs`, `MovePlannedCodeNode_RePointsEveryFlowStepThatUsesAMovedMember`, `MovePlannedCodeNode_AMovedMemberKeepsItsFlow`, `MovePlannedCodeNode_AMovedTypeSitsAtTheTopOfItsNewOwnerInTheOtherGrouping` (request 4.6), `MovePlannedCodeNode_ARefusedMove_ChangesNothing` (all or nothing). Fails today: no cross-owner move.
- [x] T033 [A4] GREEN: in `Core/Systems/SoftwareSystem.Planning.cs`, `MovePlannedCodeNode(owner, key, toOwner, toParent)` asks `CodeMoveVerdictFor` first and throws on a reason; moves the subtree's nodes; `RePointCodeEnds` walks packages too; re-homes links to the new source owner; new `RePointMemberUses(newEndOf)`.
- [x] T034 [A4] REFACTOR: split the cross-owner steps into small private methods; all `SoftwareSystem*Tests` stay green.

A moved member's flow still opens:

- [x] T035 [P] [A4] RED (unit): `Build_AMemberWithItsOwnFlowInABuildUnitNotReadSinceFlows_ShowsItsFlow` in `CoreTests/Flows/MethodFlowBuilderTests.cs`. Fails today: `NotRefreshedReason` is thrown first (`Core/Flows/MethodFlowBuilder.cs:65`).
- [x] T036 [A4] GREEN: in `Core/Flows/MethodFlowBuilder.cs`, apply the "not read since flows" check only when the node has no `Flow`.
- [x] T037 [A4] REFACTOR: tidy the checks' order and doc comment; `MethodFlowBuilderTests` stays green.

The plan entry:

- [x] T038 [P] [A4] RED (unit): in `CoreTests/Planning/OverlayMergeTests.cs`, `ACodeNodeEntryWithOwnerFields_ShowsTheItemInItsNewOwner`, `ALaterEntryOnSomethingInsideTheMovedItem_FindsItInItsNewPlace`, `AFlowStepEntryUsingAMovedMember_FindsIt`. Fails today: `CodeNodeEntry` ignores the owner fields.
- [x] T039 [A4] GREEN: `Core/Planning/Entries/CodeNodeEntry.cs` `Edit()` reads the owner fields and calls the cross-owner `MovePlannedCodeNode`, returning the new place; new `MovedAlong(shown, place, newPlace)`; `Core/Planning/Entries/PlanEntry.cs` `ApplyTo()` records it in `Core/Planning/ShownPlaces.cs`; `FlowStepEntry` `uses` resolves through `ShownPlaces`.
- [x] T040 [A4] REFACTOR: tidy; `OverlayMergeTests` and `PlanEditorTests` stay green.

The write:

- [x] T041 [P] [A4] RED (performance): `MoveCodeNodeToAnotherBuildUnit_ThenCodeMapFor_TakesOneSecondAtMost` in `PerfTests/CodeMoveTimingTests.cs` (move a type into another MiRead build unit, then `CodeMapFor` of it, both in the stopwatch, ≤ 1 s). Add the second build unit's ID to `PerfTests/MiReadCopy.cs`. Fails today: T002's `MoveCodeNode` refuses another owner.
- [x] T042 [P] [A4] RED (unit): in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs`, `MoveCodeNode_ToANodeInAnotherBuildUnit_ShowsItThereInCodeMapFor`, `MoveCodeNode_ToAnOwnersTop_PutsItAtTheTop`, `MoveCodeNode_ARefusedMove_ThrowsAndLeavesThePlanUnchanged`, `MoveCodeNode_TheChangeSummary_SaysMovedAndNamesTheTarget`. Fails today: another owner is refused.
- [x] T043 [A4] GREEN: `OpenSystemApi.MoveCodeNode` builds the move edit with `parent` plus the owner fields (drop T002's temporary refusal) and applies it with `SetPlanEntryChange` through `OpenSystem.Apply`.
- [x] T044 [A4] REFACTOR: tidy `OpenSystemApi.MoveCodeNode`; run the unit tests and T041.

## Phase 5: A5 Keep build-unit links in step (request 5, D1, D4)

**Goal:** a move adds the "package reference" links build units now need and, when asked, removes the ones it leaves unused, in the same all-or-nothing change; the write reuses the check's work.
**Test on its own:** `MoveCodeNode` making Web use Domain adds a new package reference in `PlanChanges`; with `removesUnusedLinks: true` an unused saved link shows removed.

- [x] T045 [P] [A5] RED (unit): in `CoreTests/Planning/PlanEditorTests.cs`, `FollowMoveLinks_WritesAnAddedLinkEntryTaggedWithTheMovedItem`, `FollowMoveLinks_WritesARemovedLinkEntryTaggedWithTheMovedItem`, `Fold_AMoveBackToItsActualPlace_DropsItsTaggedLinkEntries`, `TaggedWith_IsTrueForTheItemOrSomethingInsideIt`. Fails today: no `FollowMoveLinks` / `TaggedWith`.
- [x] T046 [A5] GREEN: in `Core/Planning/PlanEditor.cs`, add `FollowMoveLinks(entries, moved, added, removed)` and `TaggedWith(entry, item)` using the `Follows…` fields, and make `Fold` drop the tagged entries when the move's entry is dropped.
- [x] T047 [A5] REFACTOR: share code with `FollowCallsLinks` where it reads the same; `PlanEditorTests` stays green.
- [x] T048 [P] [A5] RED (unit): in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs`, `MoveCodeNode_ThatMakesABuildUnitUseAnother_AddsAPackageReference`, `MoveCodeNode_WithRemovesUnusedLinks_RemovesTheSavedLinkItLeavesUnused`, `MoveCodeNode_WithoutRemovesUnusedLinks_KeepsIt`. Fails today: no link edits are written.
- [x] T049 [P] [A5] RED (unit, guard test): `MoveCodeNode_IntoAPackage_AddsNoLink` (request 5.2: a package use needs no saved link) in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs`. May pass as soon as it's written.
- [x] T050 [A5] GREEN: `OpenSystemApi.MoveEditsFor(preparation, removesUnusedLinks)`: one `PlanEdit` per link added, and per unused link when asked, tagged with the item; applied in the same `SetPlanEntryChange` as the move.
  - Note (found while building): a hand-made link between build units must stay in one component, but a move can need one across components. A link entry tagged with `Follows…` fields is added with `IsFromCode = true` (`Core/Planning/Entries/LinkEntry.cs`), as a refresh would find it. The links ride on the move's own `PlanEdit` (`LinksAdded` / `LinksRemoved`) and `PlanEditor.Fold` writes them with `FollowMoveLinks`, so one move is one all-or-nothing change.
- [x] T051 [P] [A5] RED (unit, guard test): `MoveCodeNode_AfterCodeMoveCheckForOnTheSameSnapshot_GivesTheSameChangeAsWithoutIt` and `MoveCodeNode_WhenTheSystemChangedSinceTheCheck_RefusesAMoveThatNowMakesALoop` in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs` (D4). Pass once written: `MoveCodeNode` still works the move out itself.
- [x] T052 [A5] GREEN: keep `CodeMoveCheckFor`'s `MovePreparation` in a volatile `lastMove` field; `MoveCodeNode` reuses it when node, target and snapshot (reference equality) match the current ones, else calls `PrepareMove` itself.
- [x] T053 [A5] REFACTOR: tidy `OpenSystemApi`'s move members (consider a partial file `OpenSystemApi.CodeMoves.cs` if the conventions allow); run the unit tests and T041.
- [x] T054 [P] [A5] RED (unit, guard test): `MoveCodeNode_WhenALinkEditWouldBeFlagged_KeepsNothing` in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs` (non-functional requirement: all or nothing; `SetPlanEntryChange` already refuses every edit if one is flagged).

## Phase 6: A8 Recheck a saved move (request 8)

**Goal:** a saved move is checked again on every merge; one that now makes a loop, or whose item or parent is gone, is flagged.
**Test on its own:** a plan with a saved cross-owner move, plus an actual-state change that makes a loop, shows a flag with the loop reason.

- [x] T055 [P] [A8] RED (unit, guard test): in `CoreTests/Planning/PlannedSystemTests.cs`, `ASavedMoveThatNowMakesABuildUnitLoop_IsFlaggedWithTheLoop` and `ASavedMoveWhoseNewOwnerIsGone_IsFlagged`. Should pass once written: `MovePlannedCodeNode` asks `CodeMoveVerdictFor` inside every merge (no new code path).
- [x] T056 [A8] Re-run `CoreTests/Planning`: if T055 fails, fix it in `CodeNodeEntry` / `MovePlannedCodeNode` (GREEN) and tidy (REFACTOR) before going on.

## Phase 7: A6 Show the move (request 6)

**Goal:** the moved item and the links that followed it are "moved", the old and new owners (and their components) "modified", added and removed build-unit links "new" / "removed"; the change list lists followed links under their new source and says where the item moved from.
**Test on its own:** after a cross-owner `MoveCodeNode`, `CodeMapFor`, `PlanChanges` and `Current` give those statuses.

- [x] T057 [P] [A6] RED (unit): in `CoreTests/Planning/PlannedSystemTests.cs`, `StatusOf_AnItemWithOwnerFields_IsMoved`, `StatusOf_ACodeLinkWhoseShownEndsDiffer_IsMoved`, `StatusOf_TheOldOwnerAndItsComponent_AreModified`. Fails today: the owner fields and followed links aren't read.
- [x] T058 [P] [A6] RED (unit, guard test): `StatusOf_ATaggedLinkEntry_IsNewOrRemoved` in `CoreTests/Planning/PlannedSystemTests.cs` (they're plain `LinkEntry`s, D1).
- [x] T059 [A6] GREEN: `StatusOf` in `Core/Planning/PlannedSystem.cs`.
- [x] T060 [A6] REFACTOR: tidy `StatusOf`; `PlannedSystemTests` stays green.
- [x] T061 [P] [A6] RED (unit): `Build_AFollowedLink_IsListedUnderItsNewSource` in `CoreTests/Planning/PlanChangeTreeTests.cs`. Fails today: followed links have no entry and aren't listed.
- [x] T062 [A6] GREEN: `Core/Planning/PlanChangeTree.cs`.
- [x] T063 [P] [A6] RED (unit): in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs`, `PlanChanges_AMoveToAnotherOwner_SaysMovedFromTheOldOwner`, `PlanChanges_ALinkChangeThatCameWithAMove_HasFollows`, `CodeMapFor_TheMovedBoxAndItsFollowedLines_AreMoved`. Fails today: `PlanMapper` names only the old parent and leaves `Follows` null.
  - Note: the third test is `CodeMapFor_TheMovedBoxIsMoved_AndItsFollowedLineRolledUpFromAnotherBuildUnitIsModified`. A followed link drawn between a box in the shown build unit and another build unit's box is rolled up, and the map's existing rule shows a rolled-up line with a change inside as "modified". The link's own "moved" status is covered in `PlannedSystemTests`. The moved-from text reads "moved from {old parent} in {old owner}", or the old owner alone for an item at its top.
- [x] T064 [A6] GREEN: `Core/ApiAdapters/PlanMapper.cs` (moved-from text names the old owner when it changed; `PlanChangeDto.Follows` from the `Follows…` fields).
- [x] T065 [A6] REFACTOR: tidy `PlanChangeTree` and `PlanMapper`; run `CoreTests`.

## Phase 8: A7 Take it back (request 7)

**Goal:** Revert Change on a moved item, or moving it back, puts the item, its connections and the build-unit links back as the actual state has them; the desktop's question counts the link changes too.
**Test on its own:** after a cross-owner move that added a link, `RevertPlanItem` on the item leaves `PlanChanges` empty.

- [x] T066 [P] [A7] RED (unit): `RevertPlanItem_AMovedCodeItem_DropsTheLinkEntriesTaggedWithItOrInsideIt` in `CoreTests/Editing/Changes/PlanChangeTests.cs`. Fails today: tagged link entries stay.
- [x] T067 [P] [A7] RED (unit, guard test): `MoveCodeNode_BackToItsActualPlace_LeavesNoChange` in `CoreTests/ApiAdapters/OpenSystemApiCodeMoveTests.cs` (covered by T046's `Fold`).
- [x] T068 [A7] GREEN: `Core/Editing/Changes/RevertPlanItemChange.cs` drops entries `TaggedWith` the item or anything inside it.
- [x] T069 [A7] REFACTOR: tidy; `PlanChangeTests` stays green.
- [x] T070 [P] [A7] RED (unit): `RevertChange_OnAMovedBox_CountsTheLinkChangesThatCameWithIt` in `DesktopTests/ViewModels/CodeLevelViewModelTests.cs` (the question names every change dropped). Fails today: `PlanReverter.ChangeCountOf` ignores `Follows`.
  - Note: the test went in a new `DesktopTests/ViewModels/PlanReverterTests.cs`, since it tests `PlanReverter` directly; the box menu only calls it. `DialogText.RevertChangesQuestionFormat` now also mentions the build-unit links.
- [x] T071 [A7] GREEN: `Desktop/ViewModels/PlanReverter.cs` `ChangeCountOf` also counts changes whose `Follows` is the item or inside it.
- [x] T072 [A7] REFACTOR: tidy `PlanReverter`; run `DesktopTests`.

## Phase 9: A1 Pick the item (request 1: desktop Cut)

**Goal:** under a plan, Cut (box menu or Ctrl+X) marks a code box, drawn faded with a dashed outline on every level, until it's pasted, another is cut, Esc is pressed or the plan closes; where it may go is worked out in the background.
**Test on its own:** with a scripted `FakeOpenSystem`, cutting a box sets `SystemMapViewModel.Cut`, marks the box `IsCut` and fills `Targets`; Esc clears it.

- [x] T073 [P] [A1] RED (unit): in `DesktopTests/ViewModels/CodeMoveMenuTests.cs`, `ItemsFor_UnderAPlan_HasCutEnabled`, `ItemsFor_WithNoPlanOpen_HasCutGrayedOut`, `Cut_SetsTheMapsCutItem`. Fails today: `CodeMoveMenu` doesn't exist.
- [x] T074 [P] [A1] RED (unit): in `DesktopTests/ViewModels/SystemMapViewModelTests.cs`, `Cut_MarksThatBoxIsCutOnEveryLevel`, `ClearCutCommand_ClearsTheCut` (Esc), `ClosingThePlan_ClearsTheCut`, `CuttingAnother_ReplacesTheCut`. Fails today: no `Cut`.
- [x] T075 [P] [A1] RED (unit): in `DesktopTests/ViewModels/SystemMapViewModelTests.cs`, `Cut_FillsTargetsInTheBackground` (with `HeldBackgroundRunner`: null until it runs, then `ScriptMoveTargets`' answer), `Cut_TargetsForAnItemNoLongerCut_AreDropped`, `Changed_ClearsTargetsAndFillsThemAgain`. Fails today: no `FillCutTargets`.
- [x] T076 [A1] GREEN: add `Desktop/ViewModels/CodeCut.cs` (`Node`, `Name`, `Targets`), `Desktop/ViewModels/CodeMoveMenu.cs` (Cut, like `PackageGroupMenu`), `Cut`, `ClearCutCommand` and `FillCutTargets` (through `MapActivity.RunInBackground`) in `Desktop/ViewModels/SystemMapViewModel.cs`, `IsCut` in `Desktop/ViewModels/MapBoxViewModel.cs`, `CutCommand` and the Cut menu item in `Desktop/ViewModels/CodeLevelViewModel.cs` (`LevelBoxMenuItems`), and `MapText.Cut` in `Desktop/Text/MapText.cs`.
- [x] T077 [A1] REFACTOR: tidy; run `DesktopTests`.
- [x] T078 [P] [A1] RED (headless UI): in `UiTests/CodeMoveTests.cs`, `RightClickACodeBoxUnderAPlan_ShowsCut`, `CtrlX_DrawsTheBoxFadedWithADashedOutline`, `WithNoPlanOpen_CutIsGrayedOut`, `Esc_ClearsTheCut`. Fails today: no Cut menu item or key binding.
- [x] T079 [A1] GREEN: Ctrl+X and Esc key bindings in `Desktop/Views/SystemMapView.axaml` (through the command-key helper in `SystemMapView.axaml.cs:91`), and the faded, dashed drawing for `IsCut` in `Desktop/Map/MapCanvas.cs` (`DrawBox`).
  - Note: the map's key bindings bind to `SystemMapViewModel`, whose `Level` is a `MapLevelViewModel`, so Ctrl+X goes to a new `SystemMapViewModel.CutSelectedCommand`, which runs the code level's `CutCommand`. `ClearCutCommand` is enabled only while something is cut, so Esc still reaches the map to stop linking. The cut box's children are drawn faded too, since they move with it. The cut members live in a new partial file, `SystemMapViewModel.CodeMoves.cs`.
- [x] T080 [A1] REFACTOR: tidy; run `UiTests`.

## Phase 10: A2 Pick where it goes (request 2: desktop Paste, Fit to View, command line)

**Goal:** Paste (box menu or Ctrl+V) moves the cut item into the selected box or the level's scope, grayed out where refused, showing the reason on Ctrl+V and asking about unused package references; Fit to View moves to Ctrl+0; `code move --parent` takes a full reference in any build unit or package, with `--remove-unused-links`.
**Test on its own:** desktop unit and UI tests with a scripted `FakeOpenSystem`; command-line tests for `code move`.

Desktop Paste:

- [x] T081 [P] [A2] RED (unit): in `DesktopTests/ViewModels/CodeMoveMenuTests.cs`, `Paste_IsGrayedOutUntilTargetsAllowThatBox`, `Paste_TargetIsTheSelectedBoxElseTheLevelsScope`, `CtrlV_OnARefusedTarget_ShowsTheReasonAsAnError`. Fails today: no Paste.
- [x] T082 [P] [A2] RED (unit): in `DesktopTests/ViewModels/CodeMoveMenuTests.cs`, `Paste_ChecksInTheBackgroundThenCallsMoveCodeNode`, `Paste_WithLinksLeftUnused_AsksOncePerLink_YesRemovesThem` (wording from `DialogText`), `Paste_WhenMoveCodeNodeRefuses_ShowsTheError`, `Paste_ClearsTheCut`. Fails today: no Paste.
- [x] T083 [A2] GREEN: Paste in `Desktop/ViewModels/CodeMoveMenu.cs` (`TargetOf`, `AskAboutUnusedLinks`, `CodeMoveCheckFor` through `MapActivity.RunInBackground`, then `MoveCodeNode` on the UI thread), `PasteCommand` (always enabled with a plan and a cut) and the Paste menu item in `Desktop/ViewModels/CodeLevelViewModel.cs`, `MapText.Paste`, and the remove-unused-reference title and question format in `Desktop/Text/DialogText.cs`.
- [x] T084 [A2] REFACTOR: tidy `CodeMoveMenu`; run `DesktopTests`.
- [x] T085 [P] [A2] RED (headless UI): in `UiTests/CodeMoveTests.cs`, `PasteFromTheBoxMenu_MovesTheCutItem`, `CtrlV_WithNothingSelected_PastesIntoTheLevelsScope`, `CtrlV_WhereRefused_ShowsAnErrorWindow`, `Paste_ThatLeavesALinkUnused_AsksTheQuestion`. Fails today: no Paste or Ctrl+V binding.
- [x] T086 [A2] GREEN: the Ctrl+V key binding in `Desktop/Views/SystemMapView.axaml`.
  - Note: Ctrl+V binds to a new `SystemMapViewModel.PasteCutCommand` (enabled only while something is cut), like Ctrl+X. A UI test added along the way, `CtrlX_InTheDetailsNameBox_LeavesTheBoxUncut`, showed that bindings on `SystemMapView` beat a focused text box. So Ctrl+X, Ctrl+V and Esc are bound on the `MapCanvas` itself and act only while the map has focus. With several unused links, each gets its own question, and any Yes removes them all, since `MoveCodeNode` takes one flag.

Fit to View moves to Ctrl+0 (OQ13):

- [x] T087 [P] [A2] RED (headless UI): change `UiTests/MainWindowTests.cs:97` to expect `KeyGesture(Key.D0, commandModifiers)` for Fit to View, and `UiTests/KeyboardTests.cs:268` to press Ctrl+0 (`Key.D0`, `PhysicalKey.Digit0`). Fails today: Fit to View is Ctrl+V.
- [x] T088 [A2] GREEN: `Desktop/Views/MainWindow.axaml.cs:172` gives Fit to View `Key.D0`.
- [x] T089 [A2] REFACTOR: run `UiTests` (Ctrl+V on the map now only pastes).

Command line:

- [x] T090 [P] [A2] RED (unit): in `CliTests/Commands/CodeCommandsPlanTests.cs`, `CodeMove_ParentInAnotherBuildUnit_SendsThatBox`, `CodeMove_ParentABuildUnitOrPackage_MeansItsTop`, `CodeMove_ParentAComponent_IsAUsageFailure`, `CodeMove_RemoveUnusedLinks_IsPassedOn`, `CodeMove_ALoopRefusal_IsARuleFailure`. Fails today: `--parent` takes only a node of the item's own owner and there's no `--remove-unused-links`.
- [x] T091 [P] [A2] RED (unit): `Moved_GivesTheBoxTheAddedLinksTheUnusedLinksAndWhetherTheyWereRemoved` in `CliTests/Output/OutputMapperPlanTests.cs`. Fails today: no `OutputMapper.Moved`.
- [x] T092 [A2] GREEN: `Cli/Commands/CodeCommands.cs` (`BuildMove`: `ParentOf` through `ScopeText.ParseBox`, asks `CodeMoveCheckFor` then `MoveCodeNode`), `Cli/Commands/OptionNames.cs` (`RemoveUnusedLinks`), `Cli/Commands/ResultFields.cs`, new `Cli/Output/MovedOutput.cs`, `Cli/Output/OutputMapper.cs` (`Moved`), `Cli/Text/CliText.cs` (`MoveParentOption`, `RemoveUnusedLinksOption`, `MovedResult`).
  - Note: `CodeMove_ParentAComponent_IsAUsageFailure` passed when written, since today any parent that isn't a code item is refused as `usage`. It stays as a guard test. `MoveParentOf` refuses a component with the new `CliText.NotAMoveParentFormat`. `removedUnusedLinks` is true only when the flag was given and some link was left unused.
- [x] T093 [A2] REFACTOR: tidy; run `CliTests`.
- [x] T094 [A2] Update `docs/cli/commands.md` and `docs/cli/vizarchitect.1` for `code move`'s `--parent` forms, `--remove-unused-links` and the new answer; run `CliTests` (`ShippedDocsTests`, `CommandTreeTests`).

## Phase 11: Polish

- [x] T095 [P] Apply the domain doc changes in `request.md` → **Domain changes** to `docs/domain/planning/plan-change.md`, `docs/domain/map/code/type.md`, `member.md`, `namespace.md`, `code-folder.md`, `code-file.md`, `docs/domain/map/external-package.md`, `docs/domain/integration/integration.md`, `integration-pattern.md`, `docs/domain/map/code/flow/member-use.md`.
- [x] T096 [P] Apply `architecture/doc-changes.md` to `docs/architecture/`: `services.md`, `modules/VizArchitect.Core.Api.md`, `modules/VizArchitect.Core.md`, `components/vizarchitect-app-desktop/conventions.md` (Cut, Paste, background reads, Fit to View (0)), `components/vizarchitect-app-desktop/components.md`, `components/vizarchitect-app-cli/components.md`, `test-suites/performance-tests/description.md` and `architecture.md`.
- [x] T097 Run the full suite (`dotnet test VizArchitect.sln`) and the performance suite in Release; every test passes and T024 / T041 meet their targets.

## Dependencies

```text
Setup → Foundational → A3 Check → A4 Carry → A5 Keep links ─┬→ A8 Recheck
                                                             ├→ A6 Show → A7 Take back
                                                             ├→ A1 Cut (desktop) → A2 Paste (desktop)
                                                             └→ A2 command line
All → Polish
```

- A4 needs A3's `CodeMoveVerdictFor` (the move asks it first).
- A5 needs A4's write and A3's `PrepareMove`.
- A6 needs A4's owner fields and A5's tagged entries (for `Follows`).
- A7 needs A5's `TaggedWith` and A6's `Follows` (desktop question).
- A1 needs A3's `CodeMoveTargetsFor` (and the fake's `ScriptMoveTargets`); A2 desktop needs A1's cut, A3's `CodeMoveCheckFor` and A5's `removesUnusedLinks`. The Fit to View tasks (T087–T089) depend on nothing and can go any time.
- A2 command line needs A3 and A5 only, so it can run beside A1 and the desktop half of A2.

## Parallel examples

- **A3:** T006, T009–T011, T014, T017–T018 are RED tests in different files; write them together, then the GREEN tasks in order (T007 → T012 → T015 → T019).
- **A4:** T028, T031–T032, T035, T038 together; T041 and T042 together.
- **A5:** T045 and T048–T049 together.
- **A6:** T057–T058, T061, T063 together.
- **A7:** T066–T067 and T070 together.
- **A1:** T073–T075 together; T078 after T076.
- **A2:** T081–T082, T087, T090–T091 together; the command line (T090–T094) beside the desktop (T081–T086).
- **Polish:** T095 and T096 together.

## Implementation strategy

1. **First increment: Core only (Setup → A3 → A4 → A5).** A plan can move a code item to another build unit or package, refused on a loop, adding the links it needs. It can be tried from Core's tests and ends with a working write.
2. **Then the command line (A2's command-line half).** Agents can use the feature with no desktop work.
3. **Then statuses, take-back and recheck (A6, A7, A8),** so the change shows and undoes properly.
4. **Then the desktop (A1, A2's desktop half, Fit to View).**
5. **Polish:** docs, then the full and performance suites.

## Report

- **Total:** 97 tasks.
- **Per phase:** Setup 1, Foundational 4, A3 22, A4 17, A5 10, A8 2, A6 9, A7 7, A1 8, A2 14, Polish 3.
- **Parallel opportunities:** RED tests in separate files within each phase (see above); the command line beside the desktop; Fit to View any time; the two doc tasks.
- **Each action on its own:** see each phase's "Test on its own".
- **Suggested first increment:** Setup → A3 → A4 → A5 (Core can make a full cross-owner move).
- **Suites whose When to use is missing or `TBD`:** None. Integration tests aren't needed: no `Storage/` or `Settings/` code changes (entry fields are already a free map, D1). Release tests aren't needed: no dependency changes.

## Completion checks

Rechecked by `/mich-implement` after the last task, against the task list as built.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking (when `/mich-tasks` wrote the list):

- C2: `MovePreparation`, `lastMove` (D4), `MethodFlowBuilder`, `PlanReverter`, the CLI docs and `MiReadCopy`'s new IDs had no task; added T026, T052, T035–T037, T070–T072, T094, T024 / T041.
- C4: the recheck (A8) and the all-or-nothing and package-use rules have no new code; their tests are marked guard tests (T049, T051, T054, T055, T058, T067), and T056 covers a GREEN/REFACTOR if a guard fails.
- C5: the desktop changes add menu items and change what the map shows, so the headless UI suite needed RED tasks (T078, T085, T087); the performance suite needed T024 and T041.

Changed while building (each noted under its task):

- Pieces added that the design didn't name: `OpenSystemApi.CodeMoves.cs` and `SystemMapViewModel.CodeMoves.cs` (partial files), `SystemMapViewModel.CutSelectedCommand` / `PasteCutCommand` (the map's key bindings can't reach a code level's commands), and `DesktopTests/ViewModels/PlanReverterTests.cs`. Each falls under an existing task (T050, T076, T079, T086, T070), so C2 and C3 still hold.
- One test added beyond the list: `UiTests/CodeMoveTests.cs` `CtrlX_InTheDetailsNameBox_LeavesTheBoxUncut`. It failed first (Ctrl+X in a text box cut the box), which moved the Ctrl+X, Ctrl+V and Esc bindings onto `MapCanvas` (under T086). C4 holds.
- Not seen RED as a failing run: T024 (the timing test was written after the code it times and couldn't compile before), and T081 / T082 (written, then built only after `CodeMoveMenu` changed, so their RED was a compile failure that was never run). Each passed once its code was in.
