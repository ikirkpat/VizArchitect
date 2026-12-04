# Tasks: method flows

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (decisions D1–D7).
T001–T115 build the first design. T116 onwards build the feedback of 2026-12-04 (request 3.9,
3.10 and 9; decisions D5–D7).

**Test commands**

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test <project> --filter "FullyQualifiedName~<Class>.<Test>"` |
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Core integration tests | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests` |
| C# adapter integration tests | `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` |
| Desktop view model tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| Desktop headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| CLI tests | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Performance (Release, on demand) | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites, from each suite's **When to use**: **unit** (Core/Domain.Common class logic, desktop view
models and `Map/` math, CLI commands and output), **integration** (Core `Storage/`, and the C#
adapter reading real code), **UI** (each user action that adds or changes a menu item, dialog or
what the map shows), **performance** (operations that could slow large systems). Test names follow
`Method_WhatHappens` with `// Given / // When / // Then`.

Paths: `src/Core/VizArchitect.Core/` = **Core**, `src/Core/VizArchitect.Core.Api/` = **Api**,
`src/Core/VizArchitect.Domain.Common/` = **Common**, `src/Core/VizArchitect.CodePort/` = **Port**,
`src/Adapters/VizArchitect.CodePort.Net/` = **Net**, `src/Apps/VizArchitect.App.Desktop/` =
**Desktop**, `src/Apps/VizArchitect.App.Cli/` = **Cli**, `tests/Core/VizArchitect.Core.Tests/` =
**CoreTests**, `tests/Core/VizArchitect.Core.IntegrationTests/` = **CoreIT**,
`tests/Core/VizArchitect.Core.PerformanceTests/` = **PerfTests**,
`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/` = **NetIT**,
`tests/Apps/VizArchitect.App.Desktop.Tests/` = **DeskTests**,
`tests/Apps/VizArchitect.App.Desktop.UiTests/` = **UiTests**,
`tests/Apps/VizArchitect.App.Cli.Tests/` = **CliTests**, `tests/Apps/VizArchitect.App.Fakes/` =
**Fakes**.

**Format version:** request 014 moves `JsonSystemFolderStore.FormatVersion` to 7. If it has landed,
this request uses 8; otherwise 7. T037 checks which.

---

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` and note any test already failing, so later RED tasks aren't confused with old failures.
- [x] T002 [P] Add `Common/FlowNodeKind.cs` (`MemberUse, Decision, Loop, TryBlock, Exit, InnerFunction, Method, ArrowBack`, each documented) and `ItemKind.FlowStep` (documented) in `Common/ItemKind.cs`. New values only; no behavior.
- [x] T003 [P] Add `Port/CodeFlowInfo.cs` (`Member CodeKey`, `Steps`), `Port/CodeStepInfo.cs` (`Key string`, `Kind FlowNodeKind`, `Target CodeTargetInfo?`, `Uses CodeKey?`, `Text string?`, `Name string?`, `Line int`, `Branches`), `Port/CodeBranchInfo.cs` (`Label string?`, `Steps`), each a documented `sealed record`; add `Flows` (`IReadOnlyList<CodeFlowInfo>`, empty by default and in `WithProblem`) to `Port/CodeReadResult.cs`. Records only.
  - *Note:* `CodeStepInfo` has no separate `Uses`; a member use's member is its `Target`. `CodeReadResult.Flows` is an optional last parameter, null when none were read, like `CodeNodeInfo.Spot`.
- [x] T004 [P] Add the read and write DTOs from `architecture/core/api-contract.md` as documented records in `Api/`: `MethodFlowRequest.cs`, `MethodFlowDto.cs`, `FlowNodeDto.cs`, `FlowBranchDto.cs`, `FlowClassBoxDto.cs`, `FlowStepDraft.cs`, `FlowPlace.cs`, `FlowStepRef.cs`; add `HasFlow bool = false` to `Api/CodeBoxDto.cs`; add `PlanItemRef.ForFlowStep(CodeBoxRef member, string key)` to `Api/PlanItemRef.cs`. Records only.
  - *Note:* `MethodFlowDto`'s crumbs are named `Path`, like `CodeMapDto`; `FlowNodeDto` also has `CanCollapse`; `PlanItemRef` gains an optional `StepKey`.
- [x] T005 Fix every `switch` on `ItemKind` the build or analyzers flag (e.g. `PlanEntry.For` throws its existing "can't hold" error for `FlowStep` until A7, `PlanItemRefs` in Desktop, CLI kind words), then run `dotnet build VizArchitect.sln` and `dotnet test VizArchitect.sln` to confirm nothing changed.
  - *Note:* No `switch` needed changing: every one on `ItemKind` already has a default. Build and full suite pass (1,472 tests).

## Phase 2: Foundational

Every action reads a member's flow from the domain model, so the model comes first.

- [x] T006 RED (unit): `SoftwareSystemFlowTests.FlowOf_MemberWithFlow_ReturnsItsStepsInOrder` in `CoreTests/Systems/SoftwareSystemFlowTests.cs`. Fails today: there's no `MethodFlow`, `CodeNode.Flow` or `SoftwareSystem.FlowOf`.
  - *Note:* Fails to compile: no FlowStep, MethodFlow, CodeNode flow argument or SoftwareSystem.FlowOf.
- [x] T007 GREEN: add `Core/Systems/MethodFlow.cs`, `FlowStep.cs` (`Key`, `Kind`, `Uses CodeRef?`, `Text`, `Name`, `Line`, `Branches`), `FlowBranch.cs`; add `Flow MethodFlow?` to `Core/Systems/CodeNode.cs`, `HasFlows bool` to `Core/Systems/BuildUnitCode.cs`; add `Core/Systems/SoftwareSystem.Flows.cs` with `FlowOf(CodeOwner, CodeKey)`.
  - *Note:* FlowStep.Uses is a LinkEnd (ForCode Member) instead of a new CodeRef type; Flow and HasFlows are carried through every copy/rebuild in SoftwareSystem.Code and .Planning. GenerateCodeChange and CodeFiles are wired in A1.
- [x] T008 RED (unit): `FlowStepTests.New_MemberUseWithoutUses_ThrowsDomainRuleException` and `New_DecisionWithoutText_ThrowsDomainRuleException` in `CoreTests/Systems/FlowStepTests.cs`. Fails today: `FlowStep` takes any combination.
  - *Note:* Failed to compile: no reason constants, no checks.
- [x] T009 GREEN: check kind-specific fields in `FlowStep`'s constructor, with the messages as constants on `FlowStep`.
  - *Note:* CoreTests 643 passed.
- [x] T010 REFACTOR: tidy `Core/Systems/` flow types (named factories per kind if they read better, XML docs), re-run `CoreTests`.
  - *Note:* No cleanup needed beyond docs; more named factories get added when A1's mapping needs them. CoreTests 643 passed.

## Phase 3: A1 — A refresh reads and saves method flows (request 2, D1)

**Goal:** generating or refreshing a build unit reads every shown method, property with code and
operator into its flow, and saves it on the member's node. **Test on its own:** read the `Flows`
sample project with the adapter; refresh through Core with `FakeCodeAdapter`; save and load a
folder.

- [x] T011 [A1] Add sample project `NetIT/TestProjects/Flows/` (`Flows.csproj`, `Orders.cs`) with: a method using members in order, using one member twice; an `if/else if/else`; a `switch` statement and expression, `?:`, `?.`, `??`, `&&`; `for`/`foreach`/`while`/`do`; `try/catch/catch/finally`; `return`/`throw`/`break`; a public method calling a private helper that calls another private helper and itself; a lambda, a local function and a query expression; a property with a getter body; a plain auto-property; an operator; a constructor; a use of a `System.Linq` member and an interface member. Test data only.
  - *Note:* Sample builds clean; constructor also uses a member, so T023 proves constructors are skipped for a real reason.
- [x] T012 [A1] RED (integration): `CSharpFlowTests.Read_MethodWithUses_GivesMemberUsesInWrittenOrder` in `NetIT/CSharpFlowTests.cs` (uses `SampleProjectsFixture`). Fails today: `CodeReadResult.Flows` is always empty.
  - *Note:* Failed: Assert.NotNull on result.Flows.
- [x] T013 [A1] GREEN: add `Net/FlowReader.cs` (one `CodeFlowInfo` per shown method, property with code and operator), `Net/StatementSteps.cs` (member uses of shown members, in order, placed with `TargetResolver.Locate`), `Net/FlowStepKeys.cs` (key from member key and position path); call it from `Net/ProjectReader.cs`.
  - *Note:* Also moved CallFinder's use rules into shared UsedMembers so links and flows count the same uses. NetIT 26 passed.
- [x] T014 [A1] RED (integration): `CSharpFlowTests.Read_IfElseIfElse_GivesOneDecisionWithABranchPerCondition` (labels are the conditions as written and `else`). Fails today: `StatementSteps` reads only member uses.
  - *Note:* Failed: Grade gave 2 loose member uses, no decision.
- [x] T015 [A1] RED (integration): `CSharpFlowTests.Read_SwitchTernaryNullConditionalAndCoalesce_GiveDecisions` and `Read_AndAlso_IsNotADecision`. Fails today: no decisions read.
  - *Note:* Decisions test failed (3 loose uses for Choose). Read_AndAlso_IsNotADecision passed straight away, so it is a guard test: nothing made decisions yet.
- [x] T016 [A1] GREEN: decisions in `Net/StatementSteps.cs` for `if` chains, `switch` (labels `case …` / `default`), `?:`, `?.`, `??`; leave `&&`/`||` as plain expressions.
  - *Note:* Uses in a condition are noted before its decision; the break ending a switch section is left out (it only leaves the switch). Labels are constants in Net/FlowLabels.cs. CSharpFlowTests 4 passed.
- [x] T017 [A1] RED (integration): `CSharpFlowTests.Read_Loops_GiveLoopHoldingItsBody`, `Read_TryCatchFinally_GivesTryBlockWithNormalCatchAndFinallyBranches`, `Read_ReturnThrowBreak_GiveExits`. Fails today: those statements give no steps.
  - *Note:* All three failed: loops, try and exits gave loose member uses only.
- [x] T018 [A1] GREEN: loops, try blocks and exits in `Net/StatementSteps.cs`.
  - *Note:* A while/for condition and a for's step sit inside the loop (they run each time round); a foreach's collection and a for's set-up come before it. A for without a condition reads 'forever'. CSharpFlowTests 7 passed.
- [x] T019 [A1] RED (integration): `CSharpFlowTests.Read_CallToPrivateHelper_PutsHelperStepsInLine` and `Read_RecursivePrivateHelper_StopsAfterOneVisitPerPath`. Fails today: a private helper call is skipped.
  - *Note:* Both failed: Run had only the Count use; the helper was skipped.
- [x] T020 [A1] GREEN: add `Net/HelperInliner.cs` and use it from `StatementSteps` for calls to members `Visibility.IsShown` rejects in the same project.
  - *Note:* Added Net/MemberCode.cs (finds a member's code) shared by FlowReader and HelperInliner. Hidden fields have no code, so nothing is inlined for them. NetIT 34 passed.
- [x] T021 [A1] RED (integration): `CSharpFlowTests.Read_LambdaLocalFunctionAndQuery_GiveInnerFunctionsNamedAfterTheirMethod` (e.g. `Place › lambda 1`, each with its own steps). Fails today: lambdas give no step.
  - *Note:* Failed: the lambda's Has use showed up loose; no inner function steps.
- [x] T022 [A1] GREEN: add `Net/InnerFunctions.cs` and inner function steps in `StatementSteps`.
  - *Note:* A lambda passed to a call sits in a branch of that call's member use ('under the call it's passed to'); a local function is read where it's called, once per path; a query is an inner function holding its clauses. Names use the declaring member's bare name. NetIT 35 passed.
- [x] T023 [A1] RED (integration): `CSharpFlowTests.Read_PropertyWithCodeAndOperator_HaveFlows` and `Read_ConstructorAndAutoProperty_HaveNoFlow`. Fails today if `FlowReader` covers only methods (as T013 writes it).
  - *Note:* Read_PropertyWithCodeAndOperator_HaveFlows failed (no flow for Total). Read_ConstructorAndAutoProperty_HaveNoFlow passed straight away: guard test.
- [x] T024 [A1] GREEN: widen `FlowReader` to property accessor bodies (as one flow on the property) and operators; skip constructors and accessor-less properties.
  - *Note:* A property's or indexer's accessor bodies are read as one flow (get then set). Constructors, fields, events and auto-properties get none. NetIT flow tests 12 passed.
- [x] T025 [A1] RED (integration): `CSharpFlowTests.Read_UseOfPackageMember_TargetsThePackage` and `Read_SameCodeTwice_GivesTheSameStepKeys`. Fails today if far ends or keys aren't stable; mark as **guard test** if it passes straight after T024.
  - *Note:* Both passed straight after T024: guard tests.
- [x] T026 [A1] REFACTOR: split `StatementSteps` per statement family if it's long, constants for labels (`else`, `default`, inner function kinds), re-run `NetIT`.
  - *Note:* Split StatementSteps into partial files: .cs (walk), .Decisions.cs, .Blocks.cs (loops, try, exits), .Uses.cs (uses, calls, local functions). Labels already constants in FlowLabels/InnerFunctions. NetIT 39 passed, no warnings.
- [x] T027 [A1] Extend `CoreTests/Fakes/FakeCodeAdapter.cs` so a scripted `CodeReadResult` can carry `Flows`. Test infrastructure.
  - *Note:* No change needed: FakeCodeAdapter.Script already takes a whole CodeReadResult, whose optional Flows argument carries the flows.
- [x] T028 [A1] RED (unit): `ReadMappingTests.Map_ReadWithFlows_PutsEachFlowOnItsMemberNode` in `CoreTests/Generating/ReadMappingTests.cs`, and `CodeGenerationTests.Run_ReadBuildUnit_HasFlows`. Fails today: `ReadMapping` drops flows; `HasFlows` is never set.
  - *Note:* Both tests went in CoreTests/Generating/CodeGenerationTests.cs as Run_ReadWithFlows_PutsEachFlowOnItsMemberNode and Run_ReadBuildUnit_HasFlows: ReadMapping is internal and Core has no InternalsVisibleTo, so the public refresh path is the way in. Both failed: flow null, HasFlows false.
- [x] T029 [A1] GREEN: map `CodeFlowInfo` to `MethodFlow` in `Core/Generating/ReadMapping.cs` (a step's `Target` to a `CodeRef` as code links do); set `HasFlows` in `GenerateCodeChange` / `BuildUnitCode`.
  - *Note:* ReadMapping.Nodes takes the flows; a step's Target maps to a LinkEnd as links do; a use whose project isn't known is left out. HasFlows = the adapter returned Flows (null means it doesn't read them); carried by ReadOutcome into GenerateCodeChange. CoreTests 645 passed.
- [x] T030 [A1] REFACTOR: share the target-to-`CodeRef` mapping between links and steps in `ReadMapping`, re-run `CoreTests`.
  - *Note:* Done during GREEN: links and member uses share ReadMapping.TargetEndOf. CoreTests 645 passed.
- [x] T031 [P] [A1] RED (integration): `CodeFileTests.Save_MemberWithFlow_LoadsTheSameFlowBack` in `CoreIT/Storage/CodeFileTests.cs`. Fails today: `CodeNodeFileDocument` has no `flow`.
  - *Note:* Written in CoreIT/Storage/JsonSystemFolderStoreTests.cs (where code-file round trips already live; there is no CodeFileTests). Failed: flow null after load.
- [x] T032 [P] [A1] RED (integration): `CodeFileTests.Load_CodeFileWithoutHasFlows_HasFlowsFalse`. Fails today: `HasFlows` doesn't exist on load.
  - *Note:* Also in JsonSystemFolderStoreTests. Passed straight away (HasFlows was never saved, so always false): guard test.
- [x] T033 [A1] GREEN: add `Core/Storage/FlowFileDocument.cs`, `FlowStepFileDocument.cs`, `FlowBranchFileDocument.cs`; `Flow` on `CodeNodeFileDocument.cs`; `HasFlows` on `BuildUnitCodeFileDocument.cs`; map both ways in `Core/Storage/CodeFiles.cs`.
  - *Note:* FlowStepFileDocument names a member use's member as a link target is (component/build unit or package, key, kind). CoreIT 88 passed.
- [x] T034 [A1] RED (integration): `JsonSystemFolderStoreTests.Save_WritesTheNewFormatVersion` (expects 7 or 8, see T037) in `CoreIT/Storage/`. Fails today: `FormatVersion` is the old one.
  - *Note:* Renamed Save_WritesFormatVersion6 to Save_WritesFormatVersion8. Failed: Actual 6, Expected 8.
- [x] T035 [A1] GREEN: bump `JsonSystemFolderStore.FormatVersion` and its comment.
  - *Note:* FormatVersion = 8 (request 014 is on main at 7). Also moved Save_NewSystem_SystemFileHoldsTheSystemDocument's pinned 6 to 8. CoreIT 88 passed.
- [x] T036 [A1] RED (unit): `SoftwareSystemTests.Restore_MemberWithFlow_KeepsIt`. Fails today if `Restore` rebuilds `CodeNode` without its flow; else **guard test**.
  - *Note:* Passed straight away: Restore hands BuildUnitCode over whole. Guard test.
- [x] T037 [A1] GREEN: carry flows through `SoftwareSystem.Restore`; confirm the format version chosen in T034/T035 against `main` (7 if request 014 hasn't landed, 8 if it has).
  - *Note:* No Restore change needed. Version confirmed: origin/main is at 7 (request 014 landed), so this request writes 8. Expect a one-line merge conflict on FormatVersion and the module doc.
- [x] T038 [A1] REFACTOR: tidy `CodeFiles` mapping, re-run `CoreIT`.
  - *Note:* CodeFiles: link targets and member uses share OwnerOf; error text now says 'link or member use'. CoreIT 88, CoreTests 646 passed.

## Phase 4: A2 — Core builds a method flow (request 1, 3, 4; D2)

**Goal:** `IOpenSystem.MethodFlowFor` returns the whole tree. **Test on its own:** unit tests on
`MethodFlowBuilder` over a hand-built `SoftwareSystem`, and `OpenSystemApi` over Core fakes.

- [x] T039 [A2] Add `MethodFlowDto MethodFlowFor(MethodFlowRequest request)` to `Api/IOpenSystem.cs` with `<exception>` docs; add `ScriptMethodFlow(member, dto)` / `AnswerMethodFlow(func)` to `Fakes/FakeOpenSystem.cs`; add a throwing stub to `Core/ApiAdapters/OpenSystemApi.cs` so the build passes. No behavior yet.
  - *Note:* Added MethodFlowFor to IOpenSystem, ScriptMethodFlow/AnswerMethodFlow/MethodFlowRequests to FakeOpenSystem (unscripted member -> DomainRuleException NoScriptedFlowReason), NotImplementedException stub in OpenSystemApi. Solution builds.
- [x] T040 [A2] RED (unit): `MethodFlowBuilderTests.Build_MethodWithUses_RootFansOutItsStepsInOrder` in `CoreTests/Flows/MethodFlowBuilderTests.cs`. Fails today: no `MethodFlowBuilder`.
  - *Note:* Failed to compile: no VizArchitect.Core.Flows, MethodFlowTree or MethodFlowBuilder.
- [x] T041 [A2] GREEN: add `Core/Flows/MethodFlowBuilder.cs` and `Core/Flows/FlowTreeNode.cs` (path, copy key, kind, name, text, uses, branches) building the root and its steps.
  - *Note:* Added Core/Flows: MethodFlowQuery, MethodFlowTree, FlowTreeNode, FlowTreeBranch, FlowStepKey, FlowClassBox, FlowCopyKeys, MethodFlowBuilder. Paths are 0, 0.<branch>.<index>, … . Test passed.
- [x] T042 [A2] RED (unit): `Build_UsedOwnedMethodWithFlow_ExpandsUnderItsNode`, `Build_MethodAlreadyOnPath_IsAnArrowBackToTheEarlierPath`, `Build_ExternalMember_IsALeaf`, `Build_PropertyWithCodeAndOperator_Expand_ConstructorDoesNot`. Fails today: no expansion.
  - *Note:* Three failed (no expansion). Build_ExternalMember_IsALeaf passed straight away (nothing expanded yet): guard test.
- [x] T043 [A2] GREEN: expansion with the path's member set, `ArrowBack` nodes with `LoopsBackTo`, leaves for external members and members without flows.
  - *Note:* A build unit's member with a flow expands as branch 0 of its use; a member already on the path is an ArrowBack with LoopsBackTo; package members and members without flows are leaves. Inner functions passed to a call follow as its other branches. 5 passed.
- [x] T044 [A2] RED (unit): `Build_InterfaceUse_IsADecisionWithABranchPerImplementation`, `Build_OverridableUse_IncludesTheBaseBodyAsABranch`, `Build_InterfaceUseWithNoImplementation_IsALeaf`. Fails today: interface uses are plain uses.
  - *Note:* Two failed (plain uses). Build_InterfaceUseWithNoImplementation_IsALeaf passed straight away: guard test.
- [x] T045 [A2] GREEN: add `Core/Flows/ImplementationFinder.cs` (types joined by "implements"/"inherits" links in `CodeIndex`, members matched by shown name) and use it.
  - *Note:* Added Core/Flows/ImplementationFinder.cs and CodeIndex.DerivedTypeLinksOf (inherits/implements by target). The used member comes first as a branch when it has code of its own; each branch is labeled with its type's name. CoreTests 654 passed.
- [x] T046 [A2] RED (unit): `Build_PlatformLibraryUse_IsLeftOutUnlessShown`, `Build_CollapsedPath_HasNoChildren`, `Build_SameMemberTwice_SameCopyKeyDifferentPaths`, `Build_DecisionInMethodExpandedTwice_SameCopyKey`. Fails today: no filtering, collapse or copy keys.
  - *Note:* RED: two tests failed; copy-key tests are guard tests
- [x] T047 [A2] GREEN: platform filter (`ExternalPackage.IsPlatform`), collapsed paths, copy keys (member: owner + key; step: member + step key; class box: type).
  - *Note:* platform filter keeps original indices; collapse done in Finished
- [x] T048 [A2] RED (unit): `ClassBoxRunsTests.Group_RunOfOneType_SharesABox`, `Group_UseOfAnotherTypeBetween_SplitsTheRun`, `Group_DecisionBetween_DoesNotSplit`, `Group_ScopedMembersOwnType_HasNoBox` in `CoreTests/Flows/ClassBoxRunsTests.cs`. Fails today: no `ClassBoxRuns`.
  - *Note:* RED: failed to compile
- [x] T049 [A2] GREEN: add `Core/Flows/ClassBoxRuns.cs`; `MethodFlowBuilder` uses it per sibling list.
  - *Note:* groups each sibling list and each implementation branch
- [x] T050 [A2] RED (unit): `Build_MemberWithoutFlow_ThrowsDomainRuleException` and `Build_BuildUnitWithoutHasFlows_ThrowsDomainRuleException` (messages as constants). Fails today: builder doesn't check.
  - *Note:* RED: failed to compile
- [x] T051 [A2] GREEN: those checks in `MethodFlowBuilder`.
- [x] T052 [A2] REFACTOR: split `MethodFlowBuilder` (expansion, filtering, copy keys) into small methods, re-run `CoreTests`.
  - *Note:* moved the shared type-holding lookup onto CodeIndex.TypeHolding
- [x] T053 [A2] RED (unit): `OpenSystemApiTests.MethodFlowFor_Member_ReturnsTreeWithClassBoxLabels` (label `Build unit › Namespace.Type`; external: package and version in place of the build unit) and `CodeMapFor_MemberWithFlow_HasFlowTrue` in `CoreTests/ApiAdapters/OpenSystemApiTests.cs`. Fails today: stub throws; `HasFlow` is never set.
  - *Note:* RED: stub threw NotImplementedException; HasFlow was false
- [x] T054 [A2] GREEN: add `Core/ApiAdapters/FlowMapper.cs`; implement `OpenSystemApi.MethodFlowFor` over `ReadSnapshot` (any thread); set `CodeBoxDto.HasFlow` in `CodeMapMapper` (member with a flow and `HasFlows`).
  - *Note:* FlowMapper plus shared CodePaths (crumbs, owner names) used by CodeMapBuilder too; HasFlow set on CodeMapBox for build-unit members with a flow
- [x] T055 [A2] RED (performance): `MapActionTimingTests.MethodFlowFor_AFlowOfUpTo200Nodes_TakesOneSecondAtMost` in `PerfTests/MapActionTimingTests.cs` (refresh the MiRead copy, pick a method whose flow is closest to 200 nodes, warm up once). Fails today if the flow is too slow; if it passes straight after T054, mark it a **guard test**.
  - *Note:* guard test: passed straight after T054; MiReadCopy.OpenRefreshed re-reads MiRead from MIREAD_SOURCE; SeasonalReadingPlan.CorrectGoals is 201 nodes; even the largest MiRead flow (138,140 nodes) took 731 ms
- [x] T056 [A2] GREEN: make T055 pass in Release (cache per-snapshot lookups in `MethodFlowBuilder` if needed).
  - *Note:* nothing to do: T055 passed in Release
- [x] T057 [A2] REFACTOR: keep `ReadSnapshot` sharing one `CodeIndex` with the builder, re-run `CoreTests` and the performance test.
  - *Note:* MethodFlowFor already builds on ReadSnapshot.Index, one CodeIndex per snapshot; Core and performance tests re-run

## Phase 5: A3 — Scope into a method in the desktop (request 1, 3)

**Goal:** drilling into a member with a flow shows its tree. **Test on its own:** view model tests
with `FakeOpenSystem.ScriptMethodFlow`; a headless UI test drilling in.

- [x] T058 [A3] RED (unit): `CodeLevelViewModelTests.Open_BoxWithFlow_OpensItsFlowLevel` and `Open_MemberWithoutFlow_IsNotOffered` in `DeskTests/ViewModels/CodeLevelViewModelTests.cs`. Fails today: members can't be opened.
  - *Note:* RED: Open_BoxWithFlow failed to compile (no openFlow); Open_MemberWithoutFlow is a guard test
- [x] T059 [A3] RED (unit): `MethodFlowLevelViewModelTests.Reload_ShowsNodesWithShapesAndLinesWithBranchLabels`, `Reload_ArrowBack_IsALineToTheEarlierNode`, `Reload_ClassBox_IsAFrameAroundItsMembers`, `Reload_RunsThroughMapActivity`, `Reload_Refused_ShowsTheErrorMessage` in `DeskTests/ViewModels/MethodFlowLevelViewModelTests.cs`. Fails today: no such level.
  - *Note:* RED: failed to compile (no MethodFlowLevelViewModel)
- [x] T060 [A3] GREEN: add `Desktop/ViewModels/MethodFlowLevelViewModel.cs` (derives `MapLevelViewModel`, reloads through `MapActivity.RunInBackground`); add `Decision, Loop, TryBlock, Exit, ClassBox` to `Desktop/ViewModels/BoxShape.cs`; add `CopyKey`, `Path`, `ClassBoxId` to `MapBoxViewModel.cs`; add branch label and `IsArrowBack` to `MapLineViewModel.cs`; `SystemMapViewModel.OpenFlowLevel` (one level per member, breadcrumb ending with the member); `CodeLevelViewModel` opens boxes with `HasFlow`; text in `Desktop/Text/MapText.cs`.
  - *Note:* box property named FlowPath (not Path) to keep it apart from code paths; class boxes are flat boxes framed by layout; added SystemMapViewModelTests.OpenFlowLevel_ShowsTheFlowWithTheMemberLastInTheBreadcrumbs (written after the code)
- [x] T061 [A3] RED (unit): `FlowTreeLayoutTests.Lay_ChildrenSitLeftToRightUnderTheirParent`, `Lay_LeftToRight_ChildrenSitTopToBottomRightOfTheirParent`, `Lay_ClassFrame_WrapsItsMembers` in `DeskTests/Map/FlowTreeLayoutTests.cs`. Fails today: no `FlowTreeLayout`.
  - *Note:* RED: failed to compile (no FlowTreeLayout)
- [x] T062 [A3] GREEN: add `Desktop/Map/FlowTreeLayout.cs` (top to bottom or left to right, per View → Layout).
  - *Note:* lays out by flow paths, reusing LayoutBox; FrameAround gives class frames
- [x] T063 [A3] GREEN: draw the new shapes, class frames (label in the header), branch labels and arrow backs in `Desktop/Map/MapCanvas.cs` / `MapCanvas.Links.cs`, using `FlowTreeLayout` on a flow level; looks in `BoxLook.cs` / `LineLook.cs`.
  - *Note:* MapCanvas.Flows.cs draws diamonds, hexagons, circles, doubled borders and labeled frames; arrows back dashed; BoxPlacements.SyncFlow keeps dragged spots, frames follow members, dragging a frame moves its members; added 2 BoxPlacementsTests
- [x] T064 [A3] RED (UI): `MethodFlowTests.DoubleClickMethod_ShowsItsFlowWithTheMemberInTheBreadcrumbs` in `UiTests/MethodFlowTests.cs`. Fails today if run before T060–T063 (members don't open); write it before T060 if working strictly in order, else **guard test**.
  - *Note:* guard test: written after T060-T063, passed straight away
- [x] T065 [A3] REFACTOR: share box/line building between `CodeLevelViewModel` and `MethodFlowLevelViewModel` where it's the same, re-run `DeskTests` and `UiTests`.
  - *Note:* one AddPathCrumbs shared by code and flow levels; box and line building differ too much to share; DeskTests 445 and UiTests 162 pass

## Phase 6: A4 — Collapse and open a branch (request 3.9)

**Goal:** a branch collapses by hand and opens again. **Test on its own:** view model test on the
request sent; UI test on what's drawn.

- [x] T066 [A4] RED (unit): `MethodFlowLevelViewModelTests.Toggle_Path_SendsItAsCollapsedAndReloads` and `Toggle_AgainOpensIt`. Fails today: no toggle on a flow level.
  - *Note:* RED: failed to compile (no Toggle); added CollapseCommand_OpenNode_CollapsesItsPath
- [x] T067 [A4] GREEN: `Collapsed` set and `Toggle(path)` in `MethodFlowLevelViewModel`, wired to Expand / Collapse in the node menu, the +/− toggle and Ctrl+E.
  - *Note:* MapBoxViewModel.HasToggle and ShowsContents; base Expand/Collapse go through virtual ShowContentsOf/HideContentsOf, so the +/- toggle, the menu and Ctrl+E work on flow paths
- [x] T068 [A4] RED (UI): `MethodFlowTests.CollapseBranch_HidesItsNodes`. Fails today: no toggle.
  - *Note:* guard test: written after T067, passed straight away
- [x] T069 [A4] REFACTOR: tidy, re-run `DeskTests` and `UiTests`.
  - *Note:* no further tidy needed; DeskTests 448 and UiTests 163 pass

## Phase 7: A5 — Highlight every copy (request 5)

**Goal:** selecting any node highlights its drawn copies. **Test on its own:** view model test;
UI test on the drawn look.

- [x] T070 [A5] RED (unit): `MethodFlowLevelViewModelTests.Select_Node_HighlightsEveryDrawnCopy`, `Select_Member_DoesNotHighlightClassFrames`, `Select_ClassFrame_HighlightsItsTypesFrames`. Fails today: no highlight.
  - *Note:* RED: failed to compile (no IsHighlighted); Select_Member_DoesNotHighlightClassFrames holds by copy keys alone
- [x] T071 [A5] GREEN: `HighlightedCopyKey` in `MethodFlowLevelViewModel`, `IsHighlighted` on `MapBoxViewModel`; highlight look in `Desktop/Map/BoxLook.cs` drawn by `MapCanvas`.
  - *Note:* IsHighlighted lives on the level (virtual on MapLevelViewModel, false by default), not on the immutable MapBoxViewModel; BoxLook.Highlighted drawn with a purple border
- [x] T072 [A5] RED (UI): `MethodFlowTests.SelectNode_HighlightsItsCopies`. Fails today: no highlight look.
  - *Note:* guard test: written after T071, passed straight away
- [x] T073 [A5] REFACTOR: tidy, re-run `DeskTests` and `UiTests`.
  - *Note:* nothing to tidy; DeskTests 451 and UiTests 164 pass

## Phase 8: A6 — Open a node's code (request 6)

**Goal:** every node opens at its line. **Test on its own:** Core spot test; desktop view model and
UI menu tests.

- [x] T074 [A6] RED (unit): `OpenSystemApiTests.MethodFlowFor_Step_HasASpotAtItsLine` and `MethodFlowFor_Member_HasASpotAtItsDeclaration`. Fails today: `FlowMapper` sets no spots.
  - *Note:* RED: both failed with NullReferenceException (no spot)
- [x] T075 [A6] GREEN: fill `FlowNodeDto.Spot` with `CodeSpotFinder` in `FlowMapper` (a step at its member's file and its own line; a planned step has none).
  - *Note:* CodeSpotFinder.SpotOf made public and SpotOfStep added; FlowMapper gives member nodes their declaration and steps their own line, none for a step with no line
- [x] T076 [A6] RED (unit): `MethodFlowLevelViewModelTests.OpenInEditor_Step_OpensItsFileAtItsLine`. Fails today: no Open in Editor on a flow level.
  - *Note:* guard test: Open in Editor was already on the flow level's menu (T060) and the boxes carry Core's spot
- [x] T077 [A6] GREEN: Open in Editor (menu and Ctrl+G) on flow nodes through `CodeEditorOpener`.
  - *Note:* nothing new needed: the base level's Open in Editor command (menu and Ctrl+G) works on flow nodes through CodeEditorOpener
- [x] T078 [A6] RED (UI): `MethodFlowTests.NodeMenu_HasOpenInEditor`. Fails today: no menu item.
  - *Note:* guard test: passed straight away
- [x] T079 [A6] REFACTOR: tidy, re-run `CoreTests`, `DeskTests`, `UiTests`.
  - *Note:* nothing to tidy; CoreTests 668, DeskTests 452, UiTests 165 pass

## Phase 9: A7 — Plan changes to a flow in Core (request 7; D3, D4)

**Goal:** flow writes under a plan become per-step entries, with "calls" link entries as uses come
and go; merges flag drift; reverts re-check links. **Test on its own:** Core unit tests over
`OpenSystem` with fakes.

- [x] T080 [A7] Add `AddFlowStep`, `EditFlowStep`, `MoveFlowStep`, `RemoveFlowStep` to `Api/IOpenSystem.cs` with `<exception>` docs; record them in `Fakes/FakeOpenSystem.cs`; throwing stubs in `OpenSystemApi`. No behavior yet.
  - *Note:* interface, fake and stubs; build clean
- [x] T081 [A7] RED (unit): `SoftwareSystemFlowTests.AddPlannedFlowStep_AfterAStep_PlacesItNext`, `AddPlannedFlowStep_FirstInABranch`, `MovePlannedFlowStep_ToAnotherBranch`, `EditPlannedFlowStep_ChangesItsText`, `RemovePlannedFlowStep_MarksItRemoved`, `AddPlannedFlowStep_PlaceGone_ThrowsDomainRuleException`. Fails today: no planned flow methods.
  - *Note:* RED: fails to compile, no planned flow methods
- [x] T082 [A7] GREEN: the four `…PlannedFlowStep` methods in `Core/Systems/SoftwareSystem.Flows.cs` (plan copy only; new keys for planned steps; parent, branch and after must exist).
  - *Note:* GREEN: 674 pass; PlanItemRef.ForFlowStep added; refactor: none needed
- [x] T083 [A7] RED (unit): `FlowUsesTests.Count_FlowWithHelperAndInnerFunctionUses_CountsEveryUse` in `CoreTests/Flows/FlowUsesTests.cs`. Fails today: no `FlowUses`.
  - *Note:* RED: FlowUses missing
- [x] T084 [A7] GREEN: add `Core/Flows/FlowUses.cs`.
  - *Note:* GREEN: 676 pass; refactor: none needed
- [x] T085 [A7] RED (unit): `PlanEditorTests.Fold_AddFlowStep_MakesAFlowStepEntry`, `Fold_FirstUseOfAMember_AlsoAddsACallsLinkEntry`, `Fold_RemoveLastUse_AlsoAddsARemovedCallsLinkEntry`, `Fold_SecondUse_AddsNoLinkEntry` in `CoreTests/Planning/PlanEditorTests.cs`. Fails today: `FlowStep` isn't foldable.
  - *Note:* RED: FlowStepEntry and PlanFields.Text missing
- [x] T086 [A7] GREEN: add `Core/Planning/Entries/FlowStepEntry.cs` (fields kind, uses, text, name, parent, branch, after in `PlanFields`); `PlanItemRef` for steps in `Core/Planning/PlanItemRef.cs`; `PlanEntry.For` builds it; `PlanEditor.Fold` adds the link entries using `FlowUses` (D4).
  - *Note:* GREEN: 680 pass; refactor: dropped a repeated removed check
- [x] T087 [A7] RED (unit): `OverlayMergeTests.Build_FlowStepEntry_ShowsTheStepAdded`, `Build_AfterStepGone_FlagsTheEntry`, `Build_MethodWithStepChanges_IsModifiedAndItsTypeIsModified`, `Build_CallsLinkEntry_ShowsThePlannedCallsLink`; `PlanChangeTreeTests.Tree_StepAndLinkEntries_SitUnderTheirMethod`. Fails today: merge doesn't apply flow entries.
  - *Note:* RED: 2 fail (step ordering, tree); the 4 merge tests listed are guard tests (generic merge already applies step entries)
- [x] T088 [A7] GREEN: rank flow step entries after code nodes in `Core/Planning/OverlayMerge.cs`; statuses in `PlannedSystem.cs`; tree in `PlanChangeTree.cs`.
  - *Note:* GREEN: 686 pass; steps merged in rounds after code nodes; refactor: kind labels as constants
- [x] T089 [A7] RED (unit): `PlanChangeTests.Revert_Step_DropsTheCallsLinkEntryItAdded`, `Revert_Step_DropsStepsPlacedAfterIt`, `Revert_CallsLinkEntry_KeepsTheStep` in `CoreTests/Editing/Changes/PlanChangeTests.cs`. Fails today: revert doesn't know steps.
  - *Note:* RED: 2 fail (calls link and step after kept); Revert_CallsLinkEntry_KeepsTheStep is a guard test
- [x] T090 [A7] GREEN: step handling in `Core/Editing/Changes/RevertPlanItemChange.cs`, re-checking first and last use with `FlowUses`.
  - *Note:* GREEN: 689 pass; refactor: removed unused FlowUses.CountIn
- [x] T091 [A7] RED (unit): `OpenSystemApiTests.AddFlowStep_NoPlanOpen_ThrowsDomainRuleException`, `AddFlowStep_UnderAPlan_ShowsInMethodFlowAsAdded`, `MethodFlowFor_MethodThePlanAdds_IsAnEmptyFlow`, `CodeMapFor_MethodThePlanAdds_HasFlowTrue`. Fails today: stubs throw.
  - *Note:* RED: 5 fail (stubs throw, plan-added member has no flow); written in OpenSystemApiPlanTests (plan helpers live there), plus RevertPlanItem_AFlowStep test
- [x] T092 [A7] GREEN: implement the four writes in `OpenSystemApi` through `ApplyEdit` / `SetPlanEntryChange`; `PlanStatus` in `FlowMapper`; `HasFlow` for plan-added methods while their plan is open.
  - *Note:* GREEN: 694 pass; plan-added members get an empty flow on the shown copy; refactor: none needed
- [x] T093 [A7] RED (integration): `PlanFileTests.Save_PlanWithFlowStepEntry_LoadsItBack` in `CoreIT/Storage/PlanFileTests.cs`. Fails today if `PlanEntryFileDocument` can't name a flow step item; else **guard test**.
  - *Note:* RED: step loaded back as CodeNodeEntry; test is in JsonSystemFolderStorePlanTests (no PlanFileTests exists)
- [x] T094 [A7] GREEN: name flow step items in `Core/Storage/PlanEntryFileDocument.cs` mapping, if T093 failed.
  - *Note:* GREEN: StepKey on PlanItemFileDocument; 89 IT pass; refactor: none needed
- [x] T095 [A7] RED (performance): `MapActionTimingTests.FlowEditUnderPlan_ThenMethodFlowFor_TakesOneSecondAtMost`. Fails today: no flow writes before T092.
  - *Note:* guard test: passes in Release since T092 built the writes
- [x] T096 [A7] GREEN: make T095 pass in Release.
  - *Note:* no code needed
- [x] T097 [A7] REFACTOR: tidy `FlowStepEntry` and `PlanEditor`, re-run `CoreTests` and `CoreIT`.
  - *Note:* REFACTOR: counting moved out of Fold into CountsChangedBy; 694 unit + 89 IT pass, build has only the 3 old warnings

## Phase 10: A8 — Plan changes to a flow in the desktop (request 7)

**Goal:** palette, drag and details panel edit the flow under a plan. **Test on its own:** view
model tests with `FakeOpenSystem`; UI tests for drop and drag.

- [x] T098 [P] [A8] RED (unit): `PaletteViewModelTests.FlowLevel_OffersMemberUseDecisionLoopTryBlockAndExit` in `DeskTests/ViewModels/PaletteViewModelTests.cs`. Fails today: no flow kinds.
  - *Note:* RED: no flow palette kinds
- [x] T099 [A8] GREEN: flow kinds in `Desktop/ViewModels/PaletteItemKind.cs` and `PaletteViewModel.cs`.
  - *Note:* GREEN: 453 pass; refactor: none needed
- [x] T100 [A8] RED (unit): `MethodFlowLevelViewModelTests.Drop_DecisionOnANode_AddsItAfterThatNode`, `Drop_OnABranchLine_AddsItFirstInThatBranch`, `Drop_MemberUse_OpensADraftInTheDetailsPanel`, `MoveStep_OntoANode_CallsMoveFlowStep`, `Remove_Step_CallsRemoveFlowStep`, `Editing_NoPlanOrReadOnly_IsOff`. Fails today: no drop or move on a flow level.
  - *Note:* RED: compile fails on missing MoveStep, PlanDraftPlace.InFlow/NeedsNoDraft, line drop, default texts
- [x] T101 [A8] GREEN: `FlowPlace` from drop target, drop and move handlers, Remove in `MethodFlowLevelViewModel`; dragging a step starts with no Core call (0.5 s start limit); drop wiring in `MapCanvas` with `MapDropSpot`.
  - *Note:* GREEN: 459 pass; drop/move/remove + Revert Change ref on the flow level, line drops and step drag-release in MapCanvas; an empty branch has no line to drop on; refactor: none needed
- [x] T102 [A8] RED (unit): `PlanItemDetailsViewModelTests.Step_Apply_CallsEditFlowStep`, `Step_Refused_ShowsReasonUnderFields`, `FlowUsesPickerTests.Search_ListsFindResults` in `DeskTests/ViewModels/`. Fails today: details panel has no step mode; no picker.
  - *Note:* RED: no IsStep/StepText step mode, no FlowUsesPicker
- [x] T103 [A8] GREEN: step mode in `PlanItemDetailsViewModel.cs`; add `Desktop/ViewModels/FlowUsesPicker.cs` over `IOpenSystem.Find`; Revert Change on steps through `PlanReverter`.
  - *Note:* Done. Revert Change on a step goes through MethodFlowLevelViewModel.PlanItemOf (from T100). Refactor: none needed.
- [x] T104 [A8] RED (UI): `MethodFlowPlanTests.DropDecisionFromPalette_ShowsAGreenDecision` and `DragStepOntoAnotherNode_MovesIt` in `UiTests/MethodFlowPlanTests.cs`. Fails today: no flow palette or drop.
  - *Note:* Guard tests: both pass at once, since the flow palette, drop and drag-to-move landed in T098-T101 (UI tests 165 -> 167).
- [x] T105 [A8] REFACTOR: tidy, re-run `DeskTests` and `UiTests`.
  - *Note:* Refactor: none needed. DeskTests 462 pass, UiTests 167 pass.

## Phase 11: A9 — `flow show` (request 8.1)

**Goal:** the command-line app prints a method flow. **Test on its own:** CLI tests against
`FakeOpenSystem.ScriptMethodFlow`.

- [x] T106 [A9] RED (unit): `FlowCommandsTests.Show_Member_PrintsTheTreeAsJson`, `Show_Text_PrintsAnIndentedTree`, `Show_NoFlow_IsARuleError` in `CliTests/Commands/FlowCommandsTests.cs`. Fails today: no `flow` group.
  - *Note:* RED as expected: all three fail, since there's no flow group yet. Step text goes in --step-text, because --text is already the global readable-output switch.
- [x] T107 [A9] GREEN: add `Cli/Commands/FlowCommands.cs` (`show`), register in `CommandTree.cs`; names in `CommandNames.cs` / `OptionNames.cs` / `ResultFields.cs`; add `Cli/Output/FlowOutput.cs`, `FlowNodeOutput.cs`, `OutputMapper.FlowOf`; text form.
  - *Note:* Done. Text form comes free from AnswerWriter's indented output. Added FlowBranchOutput, FlowClassBoxOutput, FlowKindText and CommandFailures.ReadRefusable (read that Core can refuse). Code location prints as the map's code object, not flat file/line.
- [x] T108 [A9] REFACTOR: tidy, re-run `CliTests`.
  - *Note:* Refactor: simplified the text test's line matching. CliTests 131 pass.

## Phase 12: A10 — `flow add / edit / move / remove / revert` (request 8.2)

**Goal:** the command-line app plans flow changes. **Test on its own:** CLI tests on what each
command sends to `FakeOpenSystem`.

- [x] T109 [A10] RED (unit): `FlowCommandsTests.Add_UnderAPlan_SendsTheDraft`, `Edit_SendsTheStepAndDraft`, `Move_SendsThePlace`, `Remove_SendsTheStep`, `Revert_SendsTheFlowStepRef`, `Add_NoPlan_IsARuleError`. Fails today: only `show` exists.
  - *Note:* RED as expected: all six fail, since only show exists.
- [x] T110 [A10] GREEN: the five verbs in `FlowCommands.cs` (`--kind`, `--uses`, `--text`, `--name`, `--parent`, `--branch`, `--after`), each saving after the write; `describe` lists them.
  - *Note:* Done. Step text is --step-text, not --text (the global readable-output switch). edit keeps whatever options leave out, read from the member's flow; describe lists all six verbs through CliCommand.
- [x] T111 [A10] REFACTOR: tidy, re-run `CliTests`.
  - *Note:* Refactor: moved --kind/--parent and move into OptionNames/CommandNames (CodeCommands uses them too); system show now prints a step change as '<member> step <key>'. CliTests 137 pass.

## Final phase: Polish

- [x] T112 [P] Apply `architecture/doc-changes.md` to `docs/architecture/` (services, module docs, desktop and CLI conventions and components, performance-tests description).
  - *Note:* Done: 11 docs under docs/architecture, checked against the code. Where the plan and the code differ, the docs follow the code: only a decision needs text; there's no Hide on flow nodes; ??= is a decision too; format version went 6 -> 8; flow tests are in CSharpFlowTests, PlanEditorTests and OverlayMergeTests.
- [x] T113 [P] Add the `flow` group to `docs/cli/commands.md`, `answers-and-failures.md` and `vizarchitect.1`.
  - *Note:* Done: flow section in commands.md, failures row, result shape and step text form in answers-and-failures.md, man page entries. CliTests 137 pass.
- [x] T114 [P] Apply the request's **Domain changes**: run `/mich-docs-init-domain-concept` for Method Flow, Member Use, Decision, Loop, Try Block, Exit, Inner Function (`Map/Code/Flow`), and edit `member.md`, `language-adapter.md`, `plan-change.md`, `integration.md`, `type.md`, `external-package.md`, `README.md`, `ontology.ttl` as listed.
  - *Note:* Done: 7 concept docs in docs/domain/map/code/flow/, plus member, type, external-package, language-adapter, plan-change, integration, code-editor (reverse link), README and ontology.ttl. Language Adapter wording follows the code: an interface call is read as a member use and shown as a decision when the flow is built.
- [x] T115 Run `dotnet test VizArchitect.sln`, then the performance suite in Release; fix any regression.
  - *Note:* dotnet test VizArchitect.sln all green: Core 694, Core IT 89, CodePort.Net IT 39, Desktop 462, UI 167, CLI 137; only the 3 pre-existing warnings. Performance suite in Release: 5/5 pass (1 m 42 s).

---

# Feedback of 2026-12-04: start collapsed, class boxes, Back and Forward

No new setup or foundational work: each action below stands on the finished A1–A10. A13–A15 add
`NavigationHistory` (DeskTests `ViewModels/NavigationHistoryTests.cs`, new).

## Phase 13: A11 — A flow starts with only the scoped method's own steps open (request 3.9; D5)

**Goal:** scoping in shows the method's own steps, including the steps inside its decisions,
loops, try blocks and inner functions, with each used member closed until it's opened. `flow show`
still prints everything. **Test on its own:** Core builder tests on the tree built for a request;
view model tests on the lists sent; one UI test on what's drawn; a CLI test on `flow show`.

- [x] T116 [A11] RED (unit): `MethodFlowBuilderTests.Build_UsedMemberBelowTheTop_StartsWithItsOwnFlowClosed` in `tests/Core/VizArchitect.Core.Tests/Flows/MethodFlowBuilderTests.cs`: the used member's node is `IsCollapsed`, `CanCollapse`, and has no steps of its own. Fails today: every used member is expanded.
- [x] T117 [A11] RED (unit): `MethodFlowBuilderTests.Build_UsedMemberInOpened_ExpandsItsOwnFlow`. Fails today: `MethodFlowQuery` has no `Opened`.
- [x] T118 [A11] RED (unit): `MethodFlowBuilderTests.Build_ClosedUsedMember_KeepsTheInnerFunctionsPassedToIt`. Fails today: no closed-by-default state.
- [x] T119 [A11] RED (unit): `MethodFlowBuilderTests.Build_OpensUsedMembers_ExpandsEveryUsedMember`. Fails today: no `OpensUsedMembers`.
- [x] T120 [A11] RED (unit): `MethodFlowBuilderTests.Build_DecisionInTheScopedMethod_StartsOpen`. **Guard test**: decisions are open today; it guards that only used members start closed.
  - *Note:* written with T116–T119; it can't run until `MethodFlowQuery` takes the new lists (T122), and is confirmed as a guard there.
- [x] T121 [A11] RED (unit): `FlowCommandsTests.FlowShow_PrintsEveryUsedMembersOwnFlow` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/FlowCommandsTests.cs`. **Guard test** today. It must keep passing after T122, which needs T123's CLI change in the same slice.
  - *Note:* written as `FlowCommandsTests.Show_Member_AsksForEveryUsedMembersOwnFlow`: the CLI runs on a fake `IOpenSystem`, so its outcome is the request sent (`OpensUsedMembers` true). RED, not a guard: fails to compile, as the request has no `Opened` or `OpensUsedMembers`.
- [x] T122 [A11] GREEN: in `src/Core/VizArchitect.Core.Api/MethodFlowRequest.cs` add `Opened` and `OpensUsedMembers`. Carry them through `src/Core/VizArchitect.Core/Flows/MethodFlowQuery.cs` and the API adapter that builds the query. In `Flows/MethodFlowBuilder.cs`, add `IsOwnFlowOpen(path, isUsedMember)`: false when the path is in `Collapsed`, or for a used member below the top unless `OpensUsedMembers` is set or the path is in `Opened`. A closed used member keeps its passed inner function branches, has `IsCollapsed` set, and has `CanCollapse` set when its flow has steps. Check whether a node is closed **before** building under it, in `MemberNodeOf`, `NodeOf` and `ImplementationsNodeOf`, instead of pruning in `Finished` afterwards. Update `FlowNodeDto.IsCollapsed`'s doc comment.
  - *Note:* Done. Closed nodes are never built under: `Closed()` for a collapsed path, and a used member whose own flow is shut keeps its passed inner functions at the same branch numbers it has when open, so their paths stay put.
- [x] T123 [A11] GREEN: `src/Apps/VizArchitect.App.Cli/Commands/FlowCommands.cs` sends `OpensUsedMembers: true` in `flow show` and in the step lookup (lines 69, 219). `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs:286` (the "why no flow" check) sends empty lists and `false`. Fix the existing tests that build `MethodFlowRequest` or `MethodFlowQuery` and expect deep expansion (`MethodFlowBuilderTests`, `OpenSystemApiTests`, `OpenSystemApiPlanTests`), by sending `OpensUsedMembers: true` where a test is about expansion.
  - *Note:* Done, with one change: the CLI step lookup (`CurrentStep`) sends `OpensUsedMembers: false`, since it only looks for the member's own steps, which stay open; only `flow show` sends true. `MethodFlowLevelViewModel` sends empty `Opened` and `false` until T127. Core 699, CLI 138, Desktop 466 and UI 169 tests pass.
- [x] T124 [A11] RED (performance): `MapActionTimingTests.MethodFlowFor_FirstRead_OfTheBiggestFlowInMiRead_TakesAQuarterSecondAtMost` in `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs`: a first read with nothing opened, on the method with the biggest fully expanded flow. Fails today if building everything takes longer. If it passes, mark it a guard test. Also set `OpensUsedMembers: true` in `MethodFlowFor_AFlowOfUpTo200Nodes_TakesOneSecondAtMost`, so it still measures a full 200-node flow.
  - *Note:* Guard test: written after T122, as `MethodFlowFor_FirstRead_OfABigFlow_TakesAQuarterSecondAtMost` on `CorrectGoals` (the 201-node method these tests already use) rather than searching for the biggest flow. Run with `MIREAD_SOURCE=/home/lydian/Projects/OAISD/MiRead`: all three flow timing tests pass.
- [x] T125 [A11] REFACTOR: tidy `MethodFlowBuilder` (one place decides open or closed). Re-run `CoreTests`, `CliTests`, and the performance suite in Release.
  - *Note:* No further tidy needed: `Closed()` and `IsOwnFlowOpen()` are the one place each rule lives. Core, CLI and the flow timing tests pass.
- [x] T126 [A11] RED (unit): `MethodFlowLevelViewModelTests.Reload_First_SendsNoOpenedAndNoCollapsedPaths`, `Toggle_ClosedUsedMember_AddsItToOpened`, `Toggle_OpenedUsedMember_RemovesItFromOpened` and `Toggle_OpenDecision_AddsItToCollapsed` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MethodFlowLevelViewModelTests.cs`, using the fake `IOpenSystem` to see the request. Fail today: the level keeps only `collapsed` and flips a path.
  - *Note:* RED: failed to compile, as `Toggle` took a path. Uses `AnswerMethodFlow` so the fake answers like Core (Save() closed unless opened). The old `Toggle_*` tests now pass the box.
- [x] T127 [A11] GREEN: `src/Apps/VizArchitect.App.Desktop/ViewModels/MethodFlowLevelViewModel.cs` keeps `opened` and `collapsed`. `Toggle` takes the node's box. On a closed node it removes the path from `collapsed`, and adds it to `opened` when it's a used member (`FlowNodeKind.MemberUse` with a `Box`). On an open node it removes the path from `opened`, or else adds it to `collapsed`. `ShowContentsOf` and `HideContentsOf` pass the box. The request sends both lists.
  - *Note:* `Toggle(MapBoxViewModel)` with private `Open` and `Close`. Desktop tests: 470 pass.
- [x] T128 [A11] RED (UI): `MethodFlowTests.ScopeIntoMethod_UsedMembersStartClosed_OpeningOneShowsItsSteps` in `tests/Apps/VizArchitect.App.Desktop.UiTests/MethodFlowTests.cs`. Fails before T127: everything is drawn. Then update the existing UI tests in `MethodFlowTests.cs` and `MethodFlowPlanTests.cs` that reach nodes below a used member, so they open it first.
  - *Note:* Written after T127, so it passed at once. It can only pass when `Opened` is sent, so it does test the change. No existing UI test needed changes: the UI tests answer flows through the fake, not Core.
- [x] T129 [A11] REFACTOR: tidy, then re-run `DeskTests` and `UiTests`.
  - *Note:* No further tidy needed. DeskTests 470 and UiTests 170 pass.

## Phase 14: A12 — Double-click a class box to go to its type (request 3.10)

**Goal:** a class box of the system's own code opens its type's level, and an external one says
why it can't. **Test on its own:** view model tests on the level opened or the error shown; one
UI test.

- [x] T130 [P] [A12] RED (unit): `MethodFlowLevelViewModelTests.OpenBox_ClassBoxOfOwnType_OpensThatTypesCodeLevel` (an `openCode` spy gets `CodeScopeRef.ForBox(type)`). Fails today: `OpenBoxCommand` is `NoOpen`.
  - *Note:* RED: failed to compile, as the level took no `openCode`.
- [x] T131 [P] [A12] RED (unit): `MethodFlowLevelViewModelTests.OpenBox_ClassBoxOfExternalType_SaysWhy` (`ScriptedDialogService` gets `MapText.ExternalClassBoxReason`). Fails today: nothing happens.
  - *Note:* RED: failed to compile, as there was no `MapText.ExternalClassBoxReason`.
- [x] T132 [P] [A12] RED (unit): `MethodFlowLevelViewModelTests.OpenBoxCommand_OnAStepNode_CannotRun`. **Guard test**: `NoOpen` can never run today.
  - *Note:* Guard test, confirmed after T133.
- [x] T133 [A12] GREEN: `MethodFlowLevelViewModel` takes an `openCode` (`Action<CodeScopeRef>`) like `CodeLevelViewModel`. `OpenBoxCommand` becomes an `OpenClassBox` relay command that can run only on a `BoxShape.ClassBox`. A type whose owner is a build unit opens `CodeScopeRef.ForBox(type)`, and an external one shows `MapText.ExternalClassBoxReason` (new, in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`). `SystemMapViewModel.OpenFlowLevel` passes `OpenCode`.
  - *Note:* The level builds `openClassBox` as a field, like `removeSelectedStep`, since the class isn't `partial`. The unused `NoOpen` is gone. `PaletteViewModelTests` and one Open in Editor test now pass an `openCode`. DeskTests: 473 pass.
- [x] T134 [A12] RED (UI): `MethodFlowTests.DoubleClickClassBox_ShowsItsTypesMembers`. Fails before T133.
  - *Note:* Written after T133. It double-clicks the frame's label corner, outside the node inside it.
- [x] T135 [A12] REFACTOR: tidy, then re-run `DeskTests` and `UiTests`.
  - *Note:* No further tidy needed. DeskTests 473 and UiTests 171 pass.

## Phase 15: A13 — Back and Forward (request 9.1–9.5, 9.7; D6)

**Goal:** Back and Forward move through the levels visited while the system is open. Each visit
comes back with its own selection, zoom and scroll. The buttons, Alt+Left, Alt+Right and the
mouse's side buttons all work. **Test on its own:** `NavigationHistory` and `SystemMapViewModel`
unit tests; `MapViewport` math; UI tests for the buttons, keys, mouse and restored view.

- [x] T136 [P] [A13] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/NavigationHistoryTests.cs` (new): `Visit_TwoLevels_CanGoBackToTheFirst`, `Back_ThenForward_ReturnsToTheSecond`, `Visit_AfterBack_ClearsTheForwardPlaces`, `Visit_TheLevelAlreadyCurrent_AddsNothing`, `Leave_KeepsTheSelectionAndViewOnTheCurrentPlace`, `NameCurrent_RenamesOnlyTheCurrentPlace`, `CanGoBack_WithOnePlace_IsFalse`. Fail today: no `NavigationHistory`.
  - *Note:* RED: failed to compile, as there were no history types.
- [x] T137 [A13] GREEN: `src/Apps/VizArchitect.App.Desktop/ViewModels/NavigationHistory.cs`, `HistoryPlace.cs` (level, name, selected key, view) and `MapViewSpot.cs` (zoom, pan X, pan Y; plain numbers). Plain C# with no Avalonia types.
  - *Note:* `HistoryPlace` is an immutable record. `Leave` and `NameCurrent` replace the current place `with` new values. All 7 pass.
- [x] T138 [A13] REFACTOR: tidy `NavigationHistory`, then re-run `DeskTests`.
  - *Note:* No tidy needed.
- [x] T139 [P] [A13] RED (unit): `MapViewportTests.SpotOf_ThenMoveTo_GivesTheSameZoomAndPan` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/MapViewportTests.cs`. Fails today: no way to read or set a whole view.
  - *Note:* RED: failed to compile, as there was no `SpotOf` or `MoveTo`.
- [x] T140 [P] [A13] RED (unit): `MapLevelViewModelTests.RestoreView_AsksTheMapToRestoreThatSpot` (raises `MapViewRequest.RestoreView`, with `PendingView` set), `NoteView_KeepsTheLatestView` and `Select_Key_SelectsThatBoxWithoutCentering` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapLevelViewModelTests.cs`. Fail today: none of these exist.
  - *Note:* RED: failed to compile, as there was no `RestoreView`, `NoteView`, `PendingView` or `Select`.
- [x] T141 [A13] GREEN: `Map/MapViewport.cs` gets `SpotOf()` and `MoveTo(MapViewSpot)`. `ViewModels/MapViewRequest.cs` gets `RestoreView`. `ViewModels/MapLevelViewModel.cs` gets `View`, `NoteView(spot)`, `RestoreView(spot)`, `PendingView` and `Select(key)`. `Map/MapCanvas.cs` calls `NoteView` after each pan, zoom and fit, and in `OnViewRequested` applies `RestoreView` after switching to the level's own `LevelScreenState`.
  - *Note:* `MapCanvas` notes the view through one `OnViewMoved()` (pan, zoom, center, fit, restore) and on each level change. The link gesture's pan notes it directly. DeskTests: 484 pass.
- [x] T142 [A13] REFACTOR: tidy, then re-run `DeskTests`.
  - *Note:* No further tidy needed.
- [x] T143 [A13] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`: `GoBack_AfterOpeningAComponent_ShowsTheSystemLevel`, `GoForward_AfterGoBack_ShowsTheComponentAgain`, `GoBack_SelectsWhatWasSelectedOnThatVisit`, `GoBack_AsksTheMapToRestoreThatVisitsView`, `GoBackCommand_WithNoEarlierPlace_CannotRun`, `GoForwardCommand_WithoutGoingBack_CannotRun`, `JumpToFoundItem_AddsAPlace` and `BackPlaceName_IsThatPlacesLastBreadcrumb`. Fail today: no history on the map.
  - *Note:* RED: failed to compile, as there was no `GoBackCommand` or `GoForwardCommand`. `BackPlaceName_IsThatPlacesLastBreadcrumb` moved to A14 (T152), since it needs `BackPlaces`. `GoBack_SelectsWhatWasSelectedOnThatVisit` and `GoBack_AsksTheMapToRestoreThatVisitsView` visit the system level twice, so they test D6's per-visit copy, not the level's own state.
- [x] T144 [A13] RED (unit): `SystemMapViewModelTests.OpenPlan_AddsNoPlace`. **Guard test**: opening a plan doesn't change the level, so it passes as soon as T143's tests compile.
  - *Note:* Guard test: passed with T145.
- [x] T145 [A13] GREEN: `SystemMapViewModel` owns a `NavigationHistory`. Before `Level` changes, `Leave` stores the selected key and `Level.View` on the current place. `OnLevelChanged` calls `Visit` unless the change came from history. Add the `GoBack` and `GoForward` relay commands, which can run only while the history can move and no map action is running. They show the place's level, select its key, and call `RestoreView` with its view. `RebuildBreadcrumbs` calls `NameCurrent` with the last breadcrumb's text. Add `MapText.Back` and `MapText.Forward` for the tooltips.
  - *Note:* `RebuildBreadcrumbs` became `Clear`, `AddBreadcrumbs`, then `history.NameCurrent`. `OnLevelChanging` calls `Leave`, and `OnLevelChanged` calls `Visit`, unless the move came from the history. DeskTests: 492 pass.
- [x] T146 [A13] REFACTOR: tidy, then re-run `DeskTests`.
  - *Note:* Moved the history field in with the other readonly fields. DeskTests 492 and UiTests 171 pass.
- [x] T147 [P] [A13] RED (UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/MapNavigationTests.cs`: `BackButton_AfterDrillingIn_ShowsTheLevelBefore`, `ForwardButton_AfterBack_ShowsTheLevelAgain` and `GoBack_RestoresTheZoomOfThatVisit`. Fail today: no buttons.
  - *Note:* RED: failed to compile, as there was no `BackButtonName` or `ForwardButtonName`. `GoBack_RestoresTheZoomOfThatVisit` zooms the system level differently on two visits, so it proves the visit's own view comes back, not just the level's last one.
- [x] T148 [P] [A13] RED (UI): `KeyboardTests.AltLeft_GoesBack_AltRight_GoesForward` in `KeyboardTests.cs` and `MapNavigationTests.MouseBackAndForwardButtons_MoveThroughTheHistory`. Fail today: no bindings.
  - *Note:* RED: failed to compile with T147, for the same reason.
- [x] T149 [A13] GREEN: in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml`, left of the `Breadcrumbs` items control, put a Back `SplitButton` (its main part bound to `GoBackCommand`; the list comes in A14) and a Forward `Button`, with named controls in `SystemMapView.axaml.cs`. In `Views/MainWindow.axaml.cs`, add Alt+Left and Alt+Right window key bindings to the map's commands, and a `PointerPressed` handler for `XButton1` and `XButton2` that runs them.
  - *Note:* The Alt+Left and Alt+Right bindings went in `MainWindow.axaml` next to the Ctrl+F one, bound to `Map.GoBackCommand` and `Map.GoForwardCommand`; the mouse buttons are a tunneling `PointerPressed` handler in `MainWindow.axaml.cs`. Button faces are `MapText.BackArrow` and `ForwardArrow`, with `Back` and `Forward` as tooltips. `MapMenuTests.ButtonRow_HasEditSystemAndRefreshAllCode` now skips the whole breadcrumb bar, as Back and Forward sit in it. UiTests: 176 pass.
- [x] T150 [A13] REFACTOR: tidy, then re-run `UiTests`.
  - *Note:* Nothing to tidy.

## Phase 16: A14 — Jump back several places from the list (request 9.8)

**Goal:** Back's drop-down lists the earlier places, newest first, and picking one goes straight
to it. **Test on its own:** history and map unit tests; one UI test.

- [x] T151 [P] [A14] RED (unit): `NavigationHistoryTests.BackPlaces_AreNewestFirst` and `BackTo_APlace_MakesThePlacesAfterItForward`. Fail today: no `BackPlaces` or `BackTo`.
  - *Note:* RED: failed to compile, as there was no `BackPlaces` or `BackTo`.
- [x] T152 [P] [A14] RED (unit): `SystemMapViewModelTests.GoBackTo_APlace_ShowsItsLevelWithItsSelection`. Fails today: no `GoBackToCommand`.
  - *Note:* RED: failed to compile, as there was no `GoBackToCommand`. `BackPlaceName_IsThatPlacesLastBreadcrumb`, moved here from T143, is in this task too.
- [x] T153 [A14] GREEN: `NavigationHistory.BackPlaces` and `BackTo(place)`. `SystemMapViewModel.BackPlaces` (raises change on every history move) and `GoBackToCommand(place)`, which does what `GoBack` does.
  - *Note:* `BackTo` finds the place by reference among the back places, so two visits that look the same stay apart. `NotifyHistoryCommands` became `NotifyHistoryChanged`, which also raises `BackPlaces`. Refactor: `GoBack`, `GoForward` and `GoBackTo` share one `MoveThroughHistory(move)` helper. DeskTests: 496 pass.
- [x] T154 [A14] RED (UI): `MapNavigationTests.BackDropDown_PickAnEarlierPlace_ShowsIt`. Fails today: the split button has no list.
  - *Note:* RED: `Back.Flyout` was null. The test finds the open list's `MenuFlyoutPresenter` among the window's visuals, since Avalonia 12 keeps `IPopupHostProvider` internal.
- [x] T155 [A14] GREEN: the Back `SplitButton`'s `Flyout` is a `MenuFlyout` whose items come from `BackPlaces`, showing `Name` and running `GoBackToCommand`.
  - *Note:* The menu items use a `ControlTheme` as `ItemContainerTheme`, and their command binds through `$parent[SplitButton]` to the map's `GoBackToCommand`.
- [x] T156 [A14] REFACTOR: tidy, then re-run `DeskTests` and `UiTests`.
  - *Note:* Nothing more to tidy. DeskTests 496 and UiTests 177 pass.

## Phase 17: A15 — A place that no longer exists (request 9.6; D7)

**Goal:** a place the map already knows is gone is refused before it's shown. Any other gone
place shows, then the map comes back where the architect was, with the same selection and view,
says so, and drops the place. Outside a history move, nothing changes. **Test on its own:**
history and map unit tests; one UI test.

- [x] T157 [P] [A15] RED (unit): `NavigationHistoryTests.Drop_APlace_NextBackMovesPastIt` and `Drop_TheCurrentPlace_KeepsTheOneBeforeCurrent`. Fail today: no `Drop`.
  - *Note:* RED: failed to compile, as there was no `Drop`. Added `Drop_APlace_DropsEveryVisitToItsLevel` and `ReturnTo_AForwardPlace_MakesItCurrent` for the two choices T161 made.
- [x] T158 [P] [A15] RED (unit): `MethodFlowLevelViewModelTests.Reload_MemberGone_SetsGoneReasonWithoutShowingAnError`. Fails today: the level shows the error itself.
  - *Note:* RED: failed to compile, as there was no `GoneReason`. It replaces `Reload_Refused_ShowsTheErrorMessage`, which held the old behavior. Added `Reload_GoodAfterGone_ClearsGoneReason`.
- [x] T159 [A15] RED (unit): in `SystemMapViewModelTests`: `GoBack_ToARemovedComponent_SaysSoAndStays` (refused, as its level is closed), `GoBack_ToACodeScopeGoneSinceThen_ComesBackWithItsViewAndSaysSo`, `GoBack_ToAPlannedMethodsFlowAfterThePlanClosed_ComesBackAndSaysSo`, and `GoBack_AfterAGonePlace_MovesPastIt`. Fail today: no gone-place handling.
  - *Note:* RED: failed to compile, as there was no `MapText.PlaceGone`. `MapWithOrdersAndBilling` gained an overload that hands back the dialogs.
- [x] T160 [A15] RED (unit): `SystemMapViewModelTests.CodeScopeGone_NotFromHistory_StillGoesUpToItsComponent` and `FlowCantShow_NotFromHistory_SaysCoresReason`. **Guard tests** for today's behavior. The second one breaks with T158's change unless T161 moves the message to the map.
  - *Note:* Guard tests. They could not run alone before T161, since the file failed to compile with T159; after T161, `FlowCantShow_NotFromHistory_SaysCoresReason` failed until `OpenFlowLevel` also says why when a new level's first read already failed (a new level reads in its constructor, before the map listens).
- [x] T161 [A15] GREEN: `NavigationHistory.Drop(place)`. `MapLevelViewModel.IsClosed` (set by `Close()`). `MethodFlowLevelViewModel.GoneReason`: set from the `DomainRuleException` message, cleared on a good reload, and no longer shows the error itself. In `SystemMapViewModel`:
  - *Note:* Choices the design left open: `Drop` matches by level and drops every visit to it, since a closed level is gone on every visit and a place's record is replaced when it's renamed. A new `NavigationHistory.ReturnTo(place)` makes the place the architect came from current again, whether it was before or after the gone one. `OnLevelChanged` now sets `IsShown` last, because showing can reload at once and move the map on. `ShowPlace` stops if the map already came back. `GoneReason` is raised on every failed read, even for the same reason. The arrival also ends on any level change that isn't a history move. DeskTests: 507 pass.
  - A history move first refuses a place whose level `IsClosed`: show `MapText.PlaceGone` (new), `Drop` it, stay.
  - Otherwise it shows the place and keeps a pending arrival (the place left, with its view).
  - In `OnCodeLevelPropertyChanged` (`IsScopeGone`) and `OnFlowLevelPropertyChanged` (`GoneReason`): if the level is the pending arrival, close the gone level, go back to the place left with its selection and view, show `PlaceGone`, and `Drop` the place. If not, keep today's behavior: go up to the component for a code level, or show Core's reason for a flow level.
  - A good reload (`Path` set) ends the pending arrival.
- [x] T162 [A15] RED (UI): `MapNavigationTests.GoBack_ToATypeRemovedByARefresh_ComesBackAndSaysSo`. Fails before T161.
  - *Note:* Written after T161. It passed; with the return logic switched off it failed (the map went up to the component), so it does test T161.
- [x] T163 [A15] REFACTOR: tidy the pending-arrival logic into one private method, then re-run `DeskTests` and `UiTests`.
  - *Note:* `ReturnIfArriving(level)` holds the pending-arrival check for both level kinds. DeskTests 507 and UiTests 178 pass.

## Polish (feedback)

- [x] T164 [P] Apply the "Feedback of 2026-12-04" section of `architecture/doc-changes.md` to `docs/architecture/` (`services.md`, desktop `conventions.md`, `modules/VizArchitect.Core.Api.md`, `modules/VizArchitect.Core.md`).
  - *Note:* Applied as planned. The desktop conventions say a place whose level is already closed is refused, and that a flow that can't show sets `GoneReason` for the map to act on.
- [x] T165 [P] Apply the request's feedback domain changes: in `docs/domain/map/code/flow/method-flow.md` **Rules**, replace the "starts fully drawn" rule and add the class box rule, as `request.md` **Domain changes** says. In `docs/domain/map/code/type.md` **Related**, add "which scopes to the type's level when double-clicked (the system's own types only)" to the Method Flow entry.
  - *Note:* Applied as planned.
- [x] T166 Run `dotnet test VizArchitect.sln`, then the performance suite in Release; fix any regression.
  - *Note:* Full suite: Core 699, Core integration 89, CodePort integration 39, CLI 138, desktop 507, UI 178, all pass. Performance suite in Release: 6 of 6 pass, including the 250 ms first read of a big flow. A first run failed because MiRead was briefly on SDK 10.0.400 (another piece of work); it passed once MiRead was back on .NET 8.

## Dependencies (action completion order)

```text
Setup → Foundational → A1 (read and save) → A2 (Core builds flow) ─┬→ A3 (desktop scope in) ─┬→ A4 (collapse)
                                                                   │                         ├→ A5 (highlight)
                                                                   │                         └→ A6 (open in editor)
                                                                   ├→ A7 (Core plan edits) → A8 (desktop plan edits; needs A3)
                                                                   └→ A9 (flow show) → A10 (flow edits; needs A7)
→ Polish

Feedback (T116–T166), on top of the above:
A11 (start collapsed) ─┐
A12 (class box)        ├→ Polish (feedback)
A13 (Back/Forward) ─┬→ A14 (list)
                    └→ A15 (gone places)
```

A11, A12 and A13 don't depend on each other. A14 and A15 need A13.

## Parallel examples

- **A1:** T031 and T032 (storage) alongside T012–T026 (adapter); T027–T030 once T007 is in.
- **A2:** `ClassBoxRunsTests` (T048–T049) alongside `ImplementationFinder` (T044–T045).
- **A3–A6:** A4, A5 and A6 in parallel once A3 is in; A6's Core half (T074–T075) can start after A2.
- **A7 / A9:** A9 (`flow show`) in parallel with A7.
- **Polish:** T112, T113, T114 in parallel.
- **A11:** T116–T121 (Core and CLI tests) alongside T126 (desktop tests), but T127 needs T122.
- **A12:** T130, T131, T132 together. The whole of A12 can run alongside A11 and A13.
- **A13:** T136 (history) alongside T139–T140 (viewport, level). T147 and T148 together.
- **A14 / A15:** T151 with T152, and T157 with T158. A14 and A15 can run in parallel once A13 is in.
- **Polish (feedback):** T164 and T165 together.

## Implementation strategy

1. **First increment: Setup, Foundational, A1, A2, A9.** A refresh reads flows and `flow show`
   prints them. This proves the reading and the tree on real code before any drawing.
2. **A3, then A4–A6:** the desktop view, then collapse, highlight and Open in Editor.
3. **A7, A8, A10:** plan editing in Core, then the desktop, then the command-line app.
4. **Polish:** docs and full runs.
5. **Feedback, first increment: A11.** It's the smallest change people will notice, and it makes
   every later flow read cheaper.
6. **A12**, then **A13** (history, then the map, then buttons and keys), then **A14** and **A15**.
7. **Polish (feedback):** docs, then the full and performance runs.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking:**
- C1: added A4 (collapse) as its own phase, since it has its own flow chart.
- C2: added `FlowUses` (T083–T084), the format version bump (T034–T035), `CodeBoxDto.HasFlow` (T053–T054), and `PlanItemRef.ForFlowStep` (T004, T086).
- C4: added a REFACTOR after the storage group (T038), and moved A2's REFACTOR (T057) after its performance GREEN.
- C5: added UI RED tasks for A4–A6 and A8, and performance RED tasks for `MethodFlowFor` (T055) and flow edits (T095).

**Fixed while checking (2026-12-04, T116–T166):**
- C2: added `MapViewport.SpotOf`/`MoveTo` (T139, T141), since D6's restore needs the map math.
  Added `MapText.Back`, `Forward`, `ExternalClassBoxReason` and `PlaceGone` to their GREEN tasks.
- C4: added T121 and T160 as guard tests, so the CLI and today's gone-scope behavior are held
  while Core and the flow level change under them.
- C5: added the performance task T124 for the first collapsed read, and a UI RED task for each
  action (T128, T134, T147–T148, T154, T162).

**Re-checked after `/mich-implement` (all 115 tasks done):** every check still passes. No tasks
were added; the changes made along the way are notes on their tasks. These guard tests passed as
soon as they were written: T087's merge tests, `Revert_CallsLinkEntry_KeepsTheStep`, T095 and
T104. Changes from the plan that the docs now record:
- the API tests are in `OpenSystemApiPlanTests`, and the plan file test is in
  `JsonSystemFolderStorePlanTests`;
- there's a new `FlowUseCount` record, and a member a plan adds gets an empty flow;
- the CLI option is `--step-text`, not `--text`, which is already the global readable-output
  switch.

**Re-checked after `/mich-implement` of the feedback (T116–T166, all done):** every check still
passes. No tasks were added. Changes from the plan, recorded as notes on their tasks:
- `NavigationHistory` gained `ReturnTo(place)`, and `Drop` drops every visit to the gone level
  (T161), each with its own unit test (T157).
- `OpenFlowLevel` also says why a new flow can't show when its first read already failed (T160).
- C4: T162's UI test was written after T161's GREEN. It was shown to fail with the return logic
  switched off.
- The Alt+Left and Alt+Right bindings are in `MainWindow.axaml`, next to Ctrl+F (T149).
