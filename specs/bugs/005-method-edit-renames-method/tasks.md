# Tasks: Editing a member from the code keeps its signature (bug 005)

**Focused tests:** `dotnet test <test project> --filter "FullyQualifiedName~<TestClass>"`
(unit: `tests/Core/VizArchitect.Core.Tests`; integration: `tests/Core/VizArchitect.Core.IntegrationTests`,
`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`)
**Full suite:** `dotnet test VizArchitect.sln`

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Phase 3: A1 Change a member from the code (request 1, 1.1–1.5)

**Goal:** both apps start an edit from the member's real description and details, and an edit
rebuilds the member's name and key only when it changes the name, kind or a detail.
**Test on its own:** unit tests in `tests/Core/VizArchitect.Core.Tests` with a planned member
(details given by the plan) and a read member (fake help); no reader change needed.

- [x] T001 [A1] RED (unit): `CodeMapFor_MemberThePlanAddsWithDetails_GivesItsBoxTheDescriptionAndDetails` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`. Fails today: `CodeMapMapper` never sets `CodeBoxDto.Description` or `Details`, so both are null.
- [x] T002 [A1] GREEN: add `Description` and `Details` to `src/Core/VizArchitect.Core/CodeMaps/CodeMapBox.cs`, fill them from the `CodeNode` for every code node box in `src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs`, and pass them to `CodeBoxDto` in `src/Core/VizArchitect.Core/ApiAdapters/CodeMapMapper.cs`.
- [x] T003 [A1] REFACTOR: review T002's three additions; no cleanup needed (one field pair, filled in the one place node boxes are made).
- [x] T004 [A1] RED (unit): `EditCodeNode_AMemberFromTheCodeWithOnlyANewDescription_KeepsItsNameAndKey` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`: a description-only edit of the read property `Total` (with the box's own, empty, details). Fails today: `EditCodeNode` asks the help for a name first (the fake gives `Total()`), sees it differ and re-keys the member.
- [x] T005 [A1] GREEN: in `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs`, `EditCodeNode` keeps the member's name and key when the given name, kind label and details all match the node (`ChangesItsSignature`, compared before `NameFor`); otherwise it asks the help as today, still re-keying only when `ChangesItsKey` says so.
- [x] T006 [A1] REFACTOR: `ChangesItsSignature` and `ChangesItsKey` in `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs` have the same body; merge them into one `DiffersFrom(current, kindLabel, name, details)`, called with the typed name, then with the shown name. Re-run `OpenSystemApiPlanTests`.

## Phase 4: A2 Read a build unit's members with their parameters (request 1.1, 1.2; D1)

**Goal:** a member read from the code carries its `parameters` and `returnType`, in the planning
help's format, all the way to the saved code file, so an edit starts from them and an edit typed
back to the code matches the code.
**Test on its own:** read the `PlannedOverloads` sample; generate through `FakeCodeAdapter`; save
and load a code file.

- [x] T007 [A2] RED (integration): `Read_PlannedOverloads_GivesEachMemberItsParametersAndReturnType` in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs`. Fails today: `CodeNodeInfo` has no `Details` (won't compile).
- [x] T008 [A2] GREEN: add optional `Details` to `src/Core/VizArchitect.CodePort/CodeNodeInfo.cs`; add `src/Adapters/VizArchitect.CodePort.Net/MemberDetails.cs` (`parameters` lines and `returnType` for a member symbol, types shown as `NodeNames` shows them); call it from `SymbolReader.MemberNode` in `src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`.
- [x] T009 [A2] REFACTOR: in `src/Adapters/VizArchitect.CodePort.Net/MemberDetails.cs`, compute the parameter lines into a local before joining (no logic in argument lists). Re-run `CSharpCodeAdapterTests`.
- [x] T010 [A2] RED (integration, guard test): `NameForAndKeyFor_EveryMemberReadWithItsDetails_GiveBackItsNameAndKey` in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpPlanningHelpTests.cs`: reads `PlannedOverloads` and plans each member again from its read details. Guards that what `MemberDetails` writes parses back to the same name and key, so an unchanged member keeps its identity; may pass at once. Passed at once (guard). Members of generic types are left out: `CodeKeys.For` can't tell a generic type's own type parameters from type names (`Box<T>.Put(T)` plans as `Put(Shapes.T)`), a limit that was already there for planned members.
- [x] T011 [A2] RED (unit): `Run_KeepsEachMembersDetails` in `tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs`. Fails today: `ReadMapping.BuildUnitNodeOf` builds each `CodeNode` without the read node's details.
- [x] T012 [A2] GREEN: `src/Core/VizArchitect.Core/Generating/ReadMapping.cs` passes each read node's `Details` to its `CodeNode` (`BuildUnitNodeOf`, and `NodeOf` for package nodes).
- [x] T013 [A2] REFACTOR: review T012; no cleanup needed (one argument added to each of the two node constructors).
- [x] T014 [A2] RED (integration): `SaveThenLoad_KeepsEachMembersDetails` and `Save_CodeNodeWithNoDetails_WritesNoDetails` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs`. The first fails today: `CodeNodeFileDocument` has no `details`, so they're lost on save. The second is a guard test for the compact code files (passes today, must keep passing).
- [x] T015 [A2] GREEN: add optional `Details` to `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`; `src/Core/VizArchitect.Core/Storage/CodeFiles.cs` writes a node's details (null when it has none, so compact files leave them out) and reads them back.
- [x] T016 [A2] REFACTOR: in `src/Core/VizArchitect.Core/Storage/CodeFiles.cs`, replace the inline conditional with a `NullIfEmpty` overload for details, matching the existing one for lists. Re-run the storage tests.

## Phase 5: Polish

- [x] T017 Hand check with the command-line app on a scratchpad copy of `sample_systems/MiRead` (code location `/home/lydian/Projects/OAISD/MiRead`): refresh `MiRead.Business`; under a new plan, a description-only `code edit` of `DisplayText(string, string)` keeps its name and ID, records only the description, and leaves both `Compose` callers unchanged (bug 005); changing its parameters to three and back to `string text`, `string fallback` leaves no change in the plan (bug 006).

## Dependencies

- A1 (Phase 3) stands alone: it fixes description-only edits for every member and makes boxes
  carry details, tested with planned members and the fake help.
- A2 (Phase 4) builds on A1: read details are only useful once boxes carry them to the apps.
- Polish (T017) needs both, and a refresh of `MiRead.Business`.

**Parallel examples:** in A2, T007 (adapter) and T011 (Core read mapping) and T014 (storage) touch
different projects and can be written side by side; each GREEN follows its own RED.

**Implementation strategy:** A1 first (smallest useful fix: no more renames on description-only
edits), then A2 (members from the code carry their parameters, which also fixes bug 006), then
the hand check on MiRead.

**Suites not used:** headless UI (no menu, dialog or map drawing change; the panel fills from the
box as before, covered by view model tests), performance (one short field per member), release
(no dependency change).

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Checked after the run: A1 (edit-member flow) is Phase 3 and A2 (read-members flow) Phase 4 (C1).
`CodeMapBox`, `CodeMapBuilder`, `CodeMapMapper` (T002), `OpenSystemApi.EditCodeNode` (T005, T006),
`CodeNodeInfo`, `MemberDetails`, `SymbolReader` (T008), `ReadMapping` (T012), `CodeNodeFileDocument`,
`CodeFiles` (T015), D1 option A (T007–T016) and D2 "no check" (nothing to build) (C2). The
module docs and the Member domain doc were updated in the finish step. Built differently from the
plan: `EditCodeNode` keeps its key check on the shown name and adds a check on the typed name
before asking the help (T005), instead of only changing the key check's name; and members of
generic types are left out of the round-trip guard (T010).
