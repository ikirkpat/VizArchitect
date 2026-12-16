# Tasks 027: Links Follow Removals and Signature Changes

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (D1: A. Work
it out when read; D2: B. The adapter says).

## Test commands

| What | Command |
|---|---|
| Focused unit test | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Focused adapter test | `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Focused performance test | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release --filter "FullyQualifiedName~<Test>" -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` (unit, integration, headless UI) |
| Performance suite | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Paths: `Core/` = `src/Core/VizArchitect.Core/`, `Port/` = `src/Core/VizArchitect.CodePort/`,
`Net/` = `src/Adapters/VizArchitect.CodePort.Net/`, `CoreTests/` =
`tests/Core/VizArchitect.Core.Tests/`, `NetTests/` =
`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/`, `PerfTests/` =
`tests/Core/VizArchitect.Core.PerformanceTests/`.

Suites used (from their When to use):

- **unit**: new or changed logic in a Core class (`PlannedSystem`, `ChangeFollowers`,
  `SignatureRule`, `OverlayMerge`, `OpenSystem`, `ServiceCollectionExtensions`, the API mappers).
- **adapter** (`NetTests/`, the integration suite's project for `VizArchitect.CodePort.Net`):
  `CSharpPlanningHelp` changes, and its tests already live there (`CSharpPlanningHelpTests`).
- **performance**: `ChangeFollowers` adds a pass over every link and flow step per planned
  system, which could slow large systems down.
- **Not used:** headless UI (the user actions, menus and dialogs don't change, and the desktop
  code doesn't change; the map changes only through Core's statuses, which that suite fakes with
  `VizArchitect.App.Fakes`); release (no dependency changes). The CLI's unit tests fake
  `VizArchitect.Core.Api` and the CLI code doesn't change, so request 9 is proven through the
  `OpenSystemApi` reads the CLI calls.

Test style: `Method_WhatHappens` names, `// Given`, `// When`, `// Then` comments, one concept per
test (see the [unit suite](../../docs/architecture/test-suites/unit-tests/README.md)).

## Phase 1: Setup

- [x] T001 Invoke the `mich-write-code` skill to load the component, module and code-style conventions before touching code.
- [x] T002 Run the full suite (`dotnet test VizArchitect.sln`) to record the baseline; note any test already failing.
  - Baseline: all green except `CSharpCodeAdapterTests.Read_PackageCalls_GivesPackageWithTouchedNodesOnly` (adapter suite), which already fails: the machine's `Microsoft.NETCore.App.Ref` 10.0.15 pack is read as a non-platform package. Not touched by 027.

## Phase 2: Foundational

None. Each action builds what it needs; `ChangeFollowers` starts in A1 and grows in A2.

## Phase 3: A1 Remove a node: its connections and flow steps follow, and come back on revert (request 1, 2, 4)

**Goal:** under a plan, removing a node marks every link **into** it or anything inside it removed
(not only links out of it), and every flow step in another method that uses a removed member;
the source boxes holding those show modified; reverting the removal brings them all back. Nothing
new is saved.

**Test on its own:** `CoreTests/Planning/PlannedSystemTests.cs` and the A1 API tests, with a plan
that only removes items. Needs no signature work.

### Links into a removed item

- [x] T003 [A1] RED (unit): `CoreTests/Planning/PlannedSystemTests.cs` `StatusOf_SavedLinkIntoARemovedBuildUnit_IsRemoved`: an actual saved link from build unit A to build unit B; the plan removes B; the link's status is `Removed`. Fails today: `WholeStatusOf` walks only the link's source chain (a link is held by its source), so it's `Unchanged`.
- [x] T004 [P] [A1] RED (unit): `PlannedSystemTests.StatusOf_CallsLinkIntoAMemberOfARemovedType_IsRemoved`: a code "calls" link from member `X.Run` to member `Y.Load`; the plan removes type `Y`; the link is `Removed`. Fails today for the same reason (target chain not walked).
- [x] T005 [P] [A1] RED (unit): `PlannedSystemTests.StatusOf_PackageReferenceIntoARemovedPackage_IsRemoved`: a build unit's package reference to an external package the plan removes is `Removed`. Fails today: target not checked.
  - Changed: a link end can't name a package (a package reference joins two build units; a link into a package ends at code in it), so the test is `StatusOf_CallsLinkIntoARemovedPackage_IsRemoved`: a calls link from `Checkout.Run` to the json package's `Reader.Read`, with the package removed. Same target-chain path.
- [x] T006 [P] [A1] RED guard (unit): `PlannedSystemTests.StatusOf_LinkThePlanAddsIntoARemovedItem_StaysNew`: the plan adds a link into `B` and removes `B`; the link stays `New` (own entry wins, as a link the plan adds out of a removed item does today). Guard test: passes today; keeps the order right in T008.
- [x] T007 [P] [A1] RED guard (unit): `PlannedSystemTests.StatusOf_LinkThePlanRemovesIntoARemovedItem_StaysRemoved`: the link has its own `Removed` entry and its target is removed; it's `Removed` (once). Guard test: passes today.
- [x] T008 [A1] GREEN: `Core/Planning/PlannedSystem.cs` `WholeStatusOf`: keep the item's own chain first (removed, then added, walking `ParentOf`); then, for a link, walk `PlanItemRef.ForEnd(link.Target)` and everything holding it, returning `Removed` at the first `Shown.IsRemoved`. Makes T003–T005 pass with T006–T007 still green.

### Flow steps that use a removed member

- [x] T009 [A1] RED (unit): `PlannedSystemTests.StatusOf_MemberUseOfARemovedMember_IsRemoved`: member `X.Run`'s flow has a member use step of `Y.Load`; the plan removes `Y.Load`; the step's status (`PlanItemRef.ForFlowStep`) is `Removed`. Fails today: a step's chain is its own member (`X.Run`) upwards, never its used member. Use the `FlowPlans` helpers.
- [x] T010 [P] [A1] RED (unit): `PlannedSystemTests.StatusOf_MemberUseOfAMemberInsideARemovedType_IsRemoved`: the plan removes type `Y`; the step using `Y.Load` is `Removed`. Fails today for the same reason.
- [x] T011 [P] [A1] RED (unit): `PlannedSystemTests.StatusOf_MemberUseOfAMemberWhoseTypeThePlanMovesThenRemoves_IsRemoved`: the plan moves type `Y` to another build unit (owner fields) and removes it there; the step still names `Y.Load` as the actual state does and is `Removed`. Fails today, and fails if the used member isn't resolved with `ShownPlaceOf`.
  - Changed: a plan holds one entry per item, so removing the moved type would replace its move. The test (`StatusOf_MemberUseOfAMemberThePlanMovesThenRemoves_IsRemoved`) moves type `Store` into the json package and removes `Store.Load` at its new place; the step is `Removed`.
- [x] T012 [P] [A1] RED guard (unit): `PlannedSystemTests.StatusOf_MemberUseThePlanAddsOfARemovedMember_StaysNew`: a step the plan adds that uses a removed member stays `New`. Guard test: passes today.
- [x] T013 [A1] GREEN: `Core/Planning/PlannedSystem.cs` `WholeStatusOf`: for a flow step, read it with `Shown.FlowStepOf`, and when it has `Uses`, walk `ShownPlaceOf(PlanItemRef.ForEnd(uses))` and everything holding it, returning `Removed` at the first removed one. Makes T009–T011 pass with T012 green.
- [x] T014 [A1] REFACTOR: `PlannedSystem.WholeStatusOf`: pull the chain walk into one private helper (`FirstRemovedOrAddedOnChain` or similar) used for the own chain, the target chain and the used member chain; keep the XML doc of `StatusOf` saying removed comes from the item, its source, its target or the member it uses. Run `PlannedSystemTests`.
  - The own chain keeps its walk (it checks added as well as removed, in one pass); the target and used-member chains share `PlannedSystem.IsRemovedOrInsideRemoved`, and `UsedMemberOf` reads a step's used member.

### Boxes holding a removed link or step show modified

- [x] T015 [A1] RED (unit): `CoreTests/Planning/ChangeFollowersTests.cs` (new) `HoldingPlaces_LinkIntoARemovedType_HoldsItsSource`: with a plan removing type `Y` and a calls link `X.Run → Y.Load`, `ChangeFollowers.HoldingPlaces()` includes `X.Run`'s place (the link's parent). Fails today: the class doesn't exist (won't compile).
- [x] T016 [P] [A1] RED (unit): `ChangeFollowersTests.HoldingPlaces_MemberUseOfARemovedMember_HoldsItsMember`: a step in `X.Run`'s flow using removed `Y.Load` makes `HoldingPlaces()` include `X.Run`. Fails today: no class.
- [x] T017 [P] [A1] RED (unit): `PlannedSystemTests.StatusOf_TypeHoldingTheSourceOfALinkIntoARemovedItem_IsModified`: type `X` (holding `X.Run`, the source of a link into removed `Y`) is `Modified`, and so are its namespace and build unit. Fails today: `FindPlacesHoldingChanges` only ripples from entries.
- [x] T018 [A1] GREEN: `Core/Planning/ChangeFollowers.cs` (new, `internal sealed`): built from the shown system, `PlannedSystem.ShownPlaceOf` and the removed-chain check; one pass over `Shown.AllLinks()` and every member's flow steps (with the steps inside branches) to find the links with no own entry whose target chain is removed and the steps with no own entry whose used member chain is removed; `HoldingPlaces()` gives each one's `ParentOf`. `Core/Planning/PlannedSystem.cs`: a `Lazy<ChangeFollowers>`, and `FindPlacesHoldingChanges` also calls `AddWithParents` for each of `HoldingPlaces()`. Makes T015–T017 pass.
  - `ChangeFollowers` is `public sealed`, not `internal`: Core has no `InternalsVisibleTo`, and T015/T016 test it directly (like `DiffFocus` and `PlanChangeTree`). It takes the `PlannedSystem` and uses its internal `IsRemovedOrInsideRemoved` and `UsedMemberOf`.
- [x] T019 [A1] REFACTOR: `ChangeFollowers`/`PlannedSystem`: have `WholeStatusOf` and `ChangeFollowers` share the one chain helper from T014 (no second copy of the removed-chain rule); XML docs on the new class say followers are never saved and go with their cause (D1). Run `PlannedSystemTests` and `ChangeFollowersTests`.
  - Done with T018: one removed-chain helper (`PlannedSystem.IsRemovedOrInsideRemoved`), used by `WholeStatusOf` and `ChangeFollowers`; class XML docs say followers are never saved and go with their cause.

### Through the API (what the map, flows and CLI read) and revert

- [x] T020 [A1] RED (unit): `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs` `CodeMapFor_UnderAPlanRemovingAType_MarksTheLineIntoItRemoved`: open a plan, remove type `Y` through `OpenSystemApi`, read the code map with `Y`'s and `X`'s boxes shown; the line from `X.Run` to `Y.Load` has the `Removed` plan status. Fails before T008 (write it first; if T008 is already in, it's a guard for the `LineTally` path).
  - Written after T008/T013, so T020–T022 are guards: they pass, and fail when `IsRemovedOrInsideRemoved` is switched off. The tests use a new fixture, `CoreTests/Planning/FollowPlans.cs` (`Checkout.Run` calls `Store.Load` and the json package's `Reader.Read`; Run's flow uses Load; Api has a saved package reference to Core).
- [x] T021 [P] [A1] RED (unit): `OpenSystemApiPlanTests.MethodFlowFor_UnderAPlanRemovingAMember_MarksTheStepUsingItRemoved`: remove `Y.Load`; `X.Run`'s method flow has its member use node of `Y.Load` with `Removed`. Fails before T013 (same note).
- [x] T022 [P] [A1] RED (unit): `CoreTests/Editing/Changes/PlanChangeTests.cs` `RevertPlanItemChange_OfATypesRemoval_BringsBackTheLinksAndStepsIntoIt`: with type `Y` removed, the link `X.Run → Y.Load` and `X.Run`'s step using it are `Removed`; after reverting `Y`'s removal, both are `Unchanged` and the plan has no entries. Fails before T008/T013 on the first assertion.
- [x] T023 [A1] GREEN: no new code expected: run T020–T022 against T008, T013 and T018; fix in `PlannedSystem`/`ChangeFollowers` only if one fails.
- [x] T024 [A1] REFACTOR: tidy the A1 tests (shared Given builders in the test class only where it keeps each test readable, DAMP over DRY). Run `dotnet test tests/Core/VizArchitect.Core.Tests`.
  - No change needed: the A1 tests share `FollowPlans` and each reads on its own. Core unit suite: 1121 passed.

## Phase 4: A2 Change a member's signature: links, callers and flow steps get marked (request 5, 6, 7)

**Goal:** under a plan, changing a member's name, ID, kind label, or a detail field its language
marks `IsSignature` marks every link ending at it, each link's source (the caller), and each flow
step using it `Modified`, rippling up; new and removed ones keep their status; marks go when the
change is reverted or edited back to the code. The language's help reaches the open plan through
`OpenSystemPorts`.

**Test on its own:** `SignatureRuleTests`, `PlannedSystemTests` with a `SignatureRule` built from
`FakeCodePlanningHelp`, and the A2 `OpenSystem`/API tests, with a plan that only edits members.

### The adapter says which details are signature (D2)

- [x] T025 [A2] RED (adapter): `NetTests/CSharpPlanningHelpTests.cs` `Help_MemberParametersAndReturnType_AreSignatureFields`: the `Member` kind's `parameters` and `returnType` detail fields have `IsSignature` true. Fails today: `CodeDetailField` has no `IsSignature` (won't compile).
- [x] T026 [A2] GREEN: `Port/CodeDetailField.cs`: add `bool IsSignature = false` as the record's last parameter, with its XML doc ("whether changing it in a plan changes a member's signature, so its callers are marked"). `Net/CSharpPlanningHelp.cs`: `MemberDetails` pass `IsSignature: true` for both. Makes T025 pass.
- [x] T027 [A2] REFACTOR: `CoreTests/Fakes/FakeCodePlanningHelp.cs`: member `parameters` gets `IsSignature: true`, and add a member detail `attributes` with `IsSignature` false, for the rule's tests; run `dotnet test tests/Core/VizArchitect.Core.Tests` and `NetTests` (existing tests unchanged).

### The signature rule

- [x] T028 [A2] RED (unit): `CoreTests/Planning/SignatureRuleTests.cs` (new) `IsSignatureChange_NameChanged_IsTrue`: a member's `Changed` entry holding `name` is a signature change under `SignatureRule.For(finder)` with `FakeCodePlanningHelp`. Fails today: no class.
- [x] T029 [P] [A2] RED (unit): `SignatureRuleTests.IsSignatureChange_IdOrKindLabelChanged_IsTrue` (two cases via `[Theory]`). Fails: no class.
- [x] T030 [P] [A2] RED (unit): `SignatureRuleTests.IsSignatureChange_DetailTheHelpMarksAsSignature_IsTrue` (`detail.parameters`). Fails: no class.
- [x] T031 [P] [A2] RED (unit): `SignatureRuleTests.IsSignatureChange_DetailTheHelpDoesNotMark_IsFalse` (`detail.attributes`). Fails: no class.
- [x] T032 [P] [A2] RED (unit): `SignatureRuleTests.IsSignatureChange_DescriptionOrMoveOnly_IsFalse` (`description`; `parent`; owner fields). Fails: no class.
- [x] T033 [P] [A2] RED (unit): `SignatureRuleTests.IsSignatureChange_DetailOfAPackagesMember_IsFalse`: a member in an external package (plain help, no details) with `detail.parameters` changed isn't a signature change; its `name` is. Fails: no class.
- [x] T034 [P] [A2] RED (unit): `SignatureRuleTests.NamesOnly_DetailChanged_IsFalse`: `SignatureRule.NamesOnly` counts `id`, `name`, `kindLabel` only. Fails: no class.
- [x] T035 [A2] GREEN: `Core/Planning/SignatureRule.cs` (new, `public sealed`): `For(PlanningHelpFinder?)`, `NamesOnly`, `IsSignatureChange(PlanItemRef member, PlanEntry entry, SoftwareSystem shown)`: only a `Member`'s `Changed` entry; true for `PlanFields.Id`, `Name`, `KindLabel`, or a `PlanFields.DetailPrefix` field whose `CodeDetailField` (from `finder.HelpFor(build unit's LanguageAdapterId)`'s `Member` kind) has `IsSignature`; a package's member uses `PlanningHelpFinder.PlainHelp`. Makes T028–T034 pass.
- [x] T036 [A2] REFACTOR: `SignatureRule`: keep the field names in `PlanFields` (no string literals); XML docs cite request Q3. Run `SignatureRuleTests`.
  - Changed: the XML docs state the rule (name, kind, parameters, return type; not the description or other details) without citing the request: `code-style.md` keeps ticket and history references out of comments. Field names come from `PlanFields` and `FakeCodePlanningHelp.ParametersField` / `AttributesField`.

### Marking links, callers and flow steps

- [x] T037 [A2] RED (unit): `PlannedSystemTests.StatusOf_CallsLinkToAMemberWhoseParametersChange_IsModified`: `OverlayMerge.Build(actual, plan, SignatureRule.For(finder))`; the plan changes `Y.Load`'s `detail.parameters`; the link `X.Run → Y.Load` is `Modified`. Fails today: `Build` takes no rule and nothing marks links (won't compile).
- [x] T038 [P] [A2] RED (unit): `PlannedSystemTests.StatusOf_CallerOfARenamedMember_IsModified`: the plan renames `Y.Load` (its `id` and `name`); `X.Run` is `Modified`, and type `X` too (ripple-up). Fails today: callers aren't marked.
- [x] T039 [P] [A2] RED (unit): `PlannedSystemTests.StatusOf_MemberUseOfAMemberWhoseKindLabelChanges_IsModified`: the step in `X.Run`'s flow using `Y.Load` is `Modified`. Fails today: steps aren't marked.
- [x] T040 [P] [A2] RED (unit): `PlannedSystemTests.StatusOf_LinksAndCallersOfAMemberWhoseDescriptionChanges_AreUnchanged`. Guard test: passes today; keeps request 6.1 true after T043.
- [x] T041 [P] [A2] RED (unit): `PlannedSystemTests.StatusOf_RemovedLinkAndAddedCallerOfAReSignedMember_KeepTheirStatus`: a link the plan removes stays `Removed`; a member the plan adds whose flow calls `Y.Load` stays `New`, and so does its link. Guard test: passes today.
- [x] T042 [P] [A2] RED (unit): `PlannedSystemTests.StatusOf_CallerWithItsOwnRename_IsRenamedAndModified`: `X.Run` is renamed by the plan too; it keeps `Renamed` and gains `Modified`. Fails today: no `Modified` from the mark.
- [x] T043 [A2] GREEN: `Core/Planning/OverlayMerge.cs` `Build(actual, plan, SignatureRule? signature = null)` (null → `NamesOnly`) passes it to `PlannedSystem`'s constructor. `Core/Planning/ChangeFollowers.cs`: takes the rule and the applied entries; finds the signature-changed members (`IsSignatureChange` on each `Changed` member entry, at its shown place); marks the links whose target is one of them (with no own entry), each such link's source, and each flow step whose used member (via `ShownPlaceOf`) is one of them; `IsMarked(place)`; adds their parents to `HoldingPlaces()`. `Core/Planning/PlannedSystem.cs` `FindStatusOf`: when `WholeStatusOf` gives nothing and `IsMarked`, add `Modified`. Makes T037–T042 pass.
- [x] T044 [A2] REFACTOR: `ChangeFollowers`: one pass over links and flows serves both removals and marks; no duplicated step walk. Run `PlannedSystemTests`, `ChangeFollowersTests`, `OverlayMergeTests`.
  - Done with T043: `ChangeFollowers.Follow` handles a link's target and a step's used member alike (removed, else re-signed), so one pass over links and one over steps serve both. `PlannedSystem` exposes its entries to it as `internal EntriesByShownPlace`. T042 checks `Has(Renamed)` and `Has(Modified)`, since `PlanStatusSet` orders statuses by kind.

### The open plan uses the language's help

- [x] T045 [A2] RED (unit): `CoreTests/Editing/OpenSystemPlanTests.cs` `PlannedView_WithPlanningHelpInThePorts_MarksCallersOfAParameterChange`: `CorePorts.With(..., planningHelp: new PlanningHelpFinder(new[] { new FakeCodePlanningHelp() }))`; edit `Y.Load`'s parameters under a plan; `PlannedView.StatusOf(X.Run)` has `Modified`. Fails today: `OpenSystemPorts` has no `PlanningHelp`, `OpenSystem` builds with no rule (won't compile).
- [x] T046 [P] [A2] RED (unit): `OpenSystemPlanTests.PlannedView_WithNoPlanningHelp_MarksCallersOfARenameOnly`: no help in the ports; a parameters-only change marks nothing, a rename marks `X.Run`. Fails today: won't compile (new `CorePorts.With` argument).
- [x] T047 [A2] GREEN: `Core/Editing/OpenSystemPorts.cs`: add `PlanningHelpFinder? PlanningHelp = null` (after `SettingsFolderPath`, XML doc "the languages' planning help, so the open plan knows a member's signature; null for none"). `Core/Editing/OpenSystem.cs`: keep a `SignatureRule` from `SignatureRule.For(ports.PlanningHelp)` and pass it in the `PlannedView` `OverlayMerge.Build` call. `CoreTests/Fakes/CorePorts.cs` `With`: optional `planningHelp`. Makes T045–T046 pass.
- [x] T048 [A2] RED (unit): `CoreTests/ApiAdapters/ServiceCollectionExtensionsTests.cs` `AddVizArchitectCore_PutsThePlanningHelpFinderInTheOpenSystemPorts`: the resolved `OpenSystemPorts.PlanningHelp` is the registered `PlanningHelpFinder`. Fails today: `PortsFrom` doesn't set it.
- [x] T049 [A2] GREEN: `Core/ApiAdapters/ServiceCollectionExtensions.cs` `PortsFrom`: pass `provider.GetRequiredService<PlanningHelpFinder>()`. Makes T048 pass.

### Through the API: marks follow the change

- [x] T050 [A2] RED (unit): `OpenSystemApiPlanTests.EditCodeNode_ChangingAMembersParameters_MarksTheLineAndCallerModified`: through `OpenSystemApi` with the fake help; the code map's line `X.Run → Y.Load` and `X.Run`'s box have `Modified`; the change list (`ChangeTree`) lists only `Y.Load` (under its type). Fails before T043/T047.
  - Written after T043/T047, so a guard. `FollowPlans`' `Load` key is now `T:Shop.Store.Load`, the key `FakeCodePlanningHelp` makes for it, so an API edit back to the code gives the code's key. The edit passes the plain name (`Load`), as the dialog does.
- [x] T051 [P] [A2] RED (unit): `OpenSystemApiPlanTests.EditCodeNode_BackToTheCode_DropsTheMarks`: change `Y.Load`'s parameters, then edit them back; the line and `X.Run` are `Unchanged`, and the plan has no entry. Fails before T043/T047 on the first assertion.
  - Found a gap: clearing a detail the code's member doesn't have (`detail.parameters` = null) left the entry in place, so the marks never went. Fixed in T053a.
- [x] T052 [P] [A2] RED (unit): `PlanChangeTests.RevertPlanItemChange_OfAMembersSignatureChange_DropsTheMarks`: revert `Y.Load`'s change; the link, `X.Run` and its step are `Unchanged`. Fails before T043.
- [x] T053 [A2] GREEN: no new code expected: run T050–T052 against T043, T047, T049; fix in `ChangeFollowers`/`OpenSystem` only if one fails.
- [x] T053a [A2] RED (unit) then GREEN (added): `PlanEditorTests.Fold_EditClearingADetailTheCodeDoesNotHave_DropsTheEntry`: an edit that clears `detail.parameters` on a member whose code has no details drops the entry (failed: the cleared field was kept as differing). `Core/Planning/PlanEditor.cs` `FoldEdit`: a `detail.` field the actual item doesn't have counts as empty (`DiffersFromActual`), so clearing it is no change. Only detail fields: another field missing from the actual item still counts as a change. Makes T051 pass (request 6.3).
- [x] T054 [A2] REFACTOR: tidy the A2 tests and the `OverlayMerge.Build` call sites (`SetPlanEntryChange`, `RevertPlanItemChange` keep the default; no change). Run `dotnet test tests/Core/VizArchitect.Core.Tests`.
  - No change needed: `SetPlanEntryChange` and `RevertPlanItemChange` keep `OverlayMerge.Build`'s default rule. The A2 API tests share `FollowShopWithHelp`, `FollowShopMap`, `BoxesIn` and `Flattened`. Core unit suite: 1144 passed.

## Phase 5: A3 See the removals and marks (request 3, 8, 9)

**Goal:** removed and marked items show as any removed or modified item does: on the map, under
Show Removed and Show Only Diffs, in method flows, and in the CLI's reads; the change list shows
only the change that caused them.

**Test on its own:** API-level reads with a plan that removes one type and re-signs one member. All
logic is from A1 and A2, so these are guard tests that pin the user-visible paths.

- [x] T055 [A3] RED guard (unit): `CoreTests/Planning/PlanChangeTreeTests.cs` `Build_RemovalWithLinksAndStepsIntoIt_ListsOnlyTheRemoval`: the tree has the removed type and no row for the link into it or the caller's step. Guard test: passes after A1 (followers aren't entries).
  - T055–T058 all pass as guards. T058 checks the line's `IsWhollyRemoved`, the flag the desktop's Show Removed reads to hide a line.
- [x] T056 [P] [A3] RED guard (unit): `PlanChangeTreeTests.Build_SignatureChange_ListsOnlyTheMember`: no row for the marked link, caller or step. Guard test: passes after A2.
- [x] T057 [P] [A3] RED guard (unit): `OpenSystemApiPlanTests.CodeMapFor_DiffsOnlyWithAMarkedCaller_KeepsTheCallersBox`: with Show Only Diffs, `X.Run`'s box (caller of a re-signed member, no change of its own) is kept. Guard test: `DiffFocus` reads `StatusOf`.
- [x] T058 [P] [A3] RED guard (unit): `OpenSystemApiPlanTests.CodeMapFor_ShowRemovedOffWithALinkIntoARemovedType_LeavesTheLineOut`: Show Removed off drops the line into removed `Y`. Guard test.
- [x] T059 [A3] GREEN: none expected; if a guard fails, fix in `ChangeFollowers`/`PlannedSystem` (the only changed code), not in the readers.
  - None needed: every guard passed.
- [x] T060 [A3] RED guard (performance): `PerfTests/MapActionTimingTests.cs` `ComponentCodeMap_UnderAPlanRemovingATypeAndReSigningAMember_TakesASecondAtMost`: with `MiReadCopy`, open a plan, remove a widely used type and change a widely called member's parameters, then time `CodeMapFor` the core component (first read after the change, so `ChangeFollowers` is built) against `MapActionTarget`. Guard test: should pass if the one-pass build holds.
  - Removes `SisService` and changes `CorrectGoals`' parameters on `MiReadCopy.Open()` (the saved copy: `MIREAD_SOURCE` isn't set on this machine, so the refreshed copy with method flows can't be used). It took 1071–1127 ms against the 1000 ms target; skipping `ChangeFollowers`' passes brought it under, so T061 ran.
- [x] T061 [A3] REFACTOR: if T060 is over target, cache what `ChangeFollowers` looks up per link (target chain results by place) and run T060 again; else nothing to do.
  - `PlannedSystem.IsRemovedOrInsideRemoved` now keeps each place's answer (a `ConcurrentDictionary`, since statuses are read from several threads), so links sharing holders walk them once. T060 then passed three runs in a row. Core unit suite still green.

## Phase 6: Polish

- [x] T062 [P] Docs: apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/modules/VizArchitect.Core.md`, `VizArchitect.CodePort.md` and `VizArchitect.CodePort.Net.md`.
- [x] T063 [P] Docs: apply the request's **Domain changes** to `docs/domain/integration/integration.md`, `docs/domain/planning/plan-change.md`, `docs/domain/map/code/member.md` and `docs/domain/map/code/flow/member-use.md` (Rules sections only).
- [x] T064 Run the full suite (`dotnet test VizArchitect.sln`) and the performance suite; all green, no new failures against T002's baseline.
  - Full suite: all green except `CSharpCodeAdapterTests.Read_PackageCalls_GivesPackageWithTouchedNodesOnly`, the same failure as T002's baseline. Performance suite: 15 passed; the 5 that need `MIREAD_SOURCE` (method flows, Refresh All) can't run on this machine. The first run caught a regression, fixed in T064a.
- [x] T064a (added) Performance fix: `CodeMoveTimingTests.MoveCodeNodeToAnotherBuildUnit_ThenCodeMapFor_TakesOneSecondAtMost` took about 1.5 s with 027 (passed on the last commit, checked in a separate worktree). `ChangeFollowers`' step pass spent about 1.2 s finding each step again by key from its flow's top (`Shown.FlowStepOf`). It now reads the used member from the step it already has (`PlannedSystem.UsedMemberOf(FlowStep)`). That test and T060 then passed three runs in a row; Core unit suite green.
- [x] T065 Hand check in the desktop app (`/run`): under a plan, remove a type that other code calls; the lines into it turn red and the callers' boxes yellow; revert brings them back. Change a member's parameters; its incoming lines, callers and flow steps turn yellow; edit back and they clear. The change list shows only the cause each time.
  - Done through the command-line app (`vizarchitect`), which runs the same Core as the desktop, on a scratch copy of MiRead. The desktop window itself wasn't opened, so the colors on screen weren't looked at. Removing `DisplayFormatting`: the `Compose → DisplayFormatting` line removed, `Compose` modified, all 38 steps in `Compose`'s flow that use `DisplayText` removed, and the change list holds only `DisplayFormatting`. Reverting puts every one back to unchanged and empties the list. Adding a parameter to `DisplayText`: the line, `Compose` and the 38 steps all modified, with only `DisplayFormatting` listed. Reverting clears them.
  - Found (older than 027, not fixed here): the code reader keeps no `parameters` or `returnType` detail on members, so (1) typing a method's original parameters back leaves an entry holding only `detail.parameters`, and the marks stay until it's reverted; and (2) `code edit` on a method (even a description-only edit) works the name and key out again from the details it has, turning `DisplayText(string, string)` into `DisplayText()`, so callers get marked. The path that does this, `OpenSystemApi.EditCodeNode`, isn't changed by 027.

## Dependencies

```text
Setup (T001–T002)
  └─ A1 Remove a node (T003–T024)         builds ChangeFollowers, the chain helper
       └─ A2 Signature change (T025–T054)  extends ChangeFollowers, adds SignatureRule and the ports
            └─ A3 See (T055–T061)          guards over A1 + A2
                 └─ Polish (T062–T065)
```

A2's adapter and rule slices (T025–T036) don't depend on A1 and can be built alongside it;
T037 onward needs A1's `ChangeFollowers`.

## Parallel examples

- **A1:** T004, T005, T006, T007 after T003 (same file, independent tests); T010–T012 after T009;
  T016, T017 with T015; T021, T022 with T020.
- **A2:** T025–T027 (CodePort, adapter) alongside T028–T036 (rule); T029–T034 together; T038–T042
  together; T046 with T045; T051, T052 with T050.
- **A3:** T056, T057, T058 together; T060 on its own (performance run).
- **Polish:** T062 and T063 together.

## Implementation strategy

1. **First increment: A1's links (T003–T008).** Smallest useful change: lines into a removed item
   turn red. Ship-worthy alone.
2. Finish A1 (flow steps, ripple-up, API and revert).
3. A2: adapter flag and rule first, then marking, then the ports wiring, then the API checks.
4. A3 guards and the performance check, then docs and the hand check.

## Summary

| | |
|---|---|
| Total tasks | 65 |
| Setup | 2 |
| A1 Remove a node | 22 (T003–T024) |
| A2 Signature change | 30 (T025–T054) |
| A3 See | 7 (T055–T061) |
| Polish | 4 |
| Suites missing or `TBD` "When to use" | none |

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking: added the `ServiceCollectionExtensions.PortsFrom` test and change (T048–T049)
and the `CorePorts.With` fake change (T047), which the class diagram has (C2); added guard tests for
a link or step the plan adds into a removed item (T006, T012), per the design's "own entry wins"
nuance (C3, C4); added the performance guard (T060), since the performance suite's When to use calls
for one (C5); recorded why the headless UI and CLI suites get no task (C5).

Rechecked after implementing: T053a (clearing a detail the actual item lacks is no change) traces to
the request's "the marks go when it's changed back" and has its RED in `PlanEditorTests` (C3, C4).
T061 (caching removed chains) and T064a (step pass reads the used member from the step) are speed
fixes with no behavior change, each found by a failing performance test that then passed (C4, C5).
Nothing else was missing.
