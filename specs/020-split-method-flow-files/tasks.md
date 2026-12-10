# Tasks: Keep each member's method flow in its own file

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md),
[architecture/core/class-diagram.md](architecture/core/class-diagram.md),
[architecture/core/flows/](architecture/core/flows/), decisions D1 (readable name plus hash),
D2 (`flows/` folder per build unit), D3 (minify and drop empties).

**Test commands**

- Focused, integration: `dotnet test tests/Core/VizArchitect.Core.IntegrationTests --filter "FullyQualifiedName~JsonSystemFolderStoreTests"`
- Focused, unit: `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~FlowFileNamesTests"`
- Performance (explicit only): `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only`
- Full suite: `dotnet test VizArchitect.sln`

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Shared test setup:** integration tests go in
`tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` and reuse its
`TempFolder`, `ShopWithOrdersApiAndCore()`, `AllFilesOf(system)`, `OrdersId` and `ApiId`. The
code file under test is `code/orders.api.json`; its flows folder is `flows/orders.api/`. The member
with a flow is `M:Orders.Service.Place`, built as in the existing
`Save_MemberWithFlow_LoadsTheSameFlowBack`.

---

## Phase 1: Setup

Goal: a speed baseline from today's layout, so the "not noticeably slower" requirement can be
checked after the change.

- [x] T001 Add a public `FolderPath` property to `MiReadCopy` (returns its private `folderPath`) in `tests/Core/VizArchitect.Core.PerformanceTests/MiReadCopy.cs`, so a timing test can call `JsonSystemFolderStore` on the copy directly.
- [x] T002 RED (performance suite, **guard test**): add `tests/Core/VizArchitect.Core.PerformanceTests/FolderTimingTests.cs` with `[Fact(Explicit = true)] Load_TheMiReadSystemFolder_StaysUnderTheTarget`: open `MiReadCopy.Open()`, then time `new JsonSystemFolderStore().Load(miRead.FolderPath)` (second run, after one warm-up), and assert it's under `LoadTarget`. Run it on today's code with `sample_systems/MiRead` as it is now, and set `LoadTarget` to the measured time × 1.25, rounded up to the next 100 ms, with a comment giving the measured time and date. It passes today by design.
- [x] T003 RED (performance suite, **guard test**): in the same file, `[Fact(Explicit = true)] Save_TheBiggestBuildUnitsCode_StaysUnderTheTarget`: load the copy with `JsonSystemFolderStore.Load`, then time `Save(system, miRead.FolderPath, new[] { ItemRef.ForBuildUnitCode(core, miread-business) }, Array.Empty<ItemRef>())` and assert it's under `SaveCodeTarget`, set the same way as T002 (measured × 1.25, rounded up to 100 ms). It passes today by design.
- [x] T004 Run the performance suite once and write both measured times into the test comments.
  - Note: load ≈ 1,220 ms → `LoadTarget` 1,600 ms; save ≈ 60 ms → `SaveCodeTarget` 100 ms. The comments give the baseline without a date, since `docs/conventions/code-style.md` bans dates in comments.

## Phase 2: Foundational

Goal: the flow file naming rule (D1), which saving, loading and deleting all use.

- [x] T005 [P] RED (unit suite): add `tests/Core/VizArchitect.Core.Tests/Storage/FlowFileNamesTests.cs` with `NameOf_AMethodKey_IsTypeDotMemberDashTwelveHexDotJson`: for `M:Orders.Service.Place(System.String,System.Int32)` it returns `Service.Place-<first 12 lowercase hex of SHA-256 of the full key, UTF-8>.json` (compute the expected hash in the test with `SHA256.HashData`). Fails today: `FlowFileNames` doesn't exist (doesn't compile).
- [x] T006 [P] RED (unit suite): `NameOf_OverloadsOfOneMember_GiveDifferentNames`: `M:Orders.Service.Place(System.String)` and `M:Orders.Service.Place(System.Int32)` give names with the same `Service.Place-` start and different hashes. Fails today: no `FlowFileNames`.
- [x] T007 [P] RED (unit suite): `NameOf_UnsafeCharacters_BecomeUnderscores`: a key whose last two parts hold `` ` ``, `{`, `}`, `~`, `#`, `@`, `[` or `]` (e.g. `M:Orders.Box``1.op_Implicit~Orders.Box{System.Int32}` → check the readable part holds only `A–Z a–z 0–9 . _ -`). Fails today: no `FlowFileNames`.
  - Note: the test key is `M:Orders.Box`1.op#Implicit~Box{T}[]@` (no dots after the member name, as in real keys, where dots after it sit inside the dropped parameter list); it expects `Box_1.op_Implicit_Box_T____`.
- [x] T008 [P] RED (unit suite): `NameOf_AVeryLongKey_KeepsTheNameUnder80Characters`: a key with a 900-character member name gives a name of at most 78 characters whose readable part is 60 characters. Fails today: no `FlowFileNames`.
- [x] T009 [P] RED (unit suite): `NameOf_KeysDifferingOnlyInCase_GiveDifferentNames`: `M:Orders.Service.Place` and `M:Orders.Service.place` give names that differ ignoring case (by their hash). Fails today: no `FlowFileNames`.
- [x] T010 GREEN: add `src/Core/VizArchitect.Core/Storage/FlowFileNames.cs`, a `public static class FlowFileNames` with `public static string NameOf(CodeKey memberKey)`: take the key's text, drop the `X:` prefix and anything from the first `(`, keep the last two `.`-separated parts, turn every character outside `A–Z a–z 0–9 . _ -` into `_`, cut to 60 characters, then append `-`, the first 12 lowercase hex characters of `SHA256.HashData(UTF-8 key)` and `.json`. Use the item file extension constant rather than a new `".json"` literal if one is reachable; otherwise a private const.
  - Note: `JsonSystemFolderStore.ItemFileExtension` became `internal` so `FlowFileNames` reuses it. A key without an `X:` kind prefix is used whole. XML doc comment in plain English. Make T005–T009 pass.
- [x] T011 REFACTOR: tidy `FlowFileNames` (named constants for 60 and 12, no magic numbers, per `docs/conventions/csharp-code-style.md`), then re-run the unit suite focused filter.

## Phase 3: A1 Save a build unit's code and flows

Goal: writing `ItemRef.ForBuildUnitCode` writes each member's flow to `flows/<c>.<b>/<name>.json`
(only that member's steps, naming the members it uses), removes stale flow files, writes the code
file last without flows and with `hasFlowFiles: true`; code, flow and external package files are
minified with empty values left out (D3); other files stay indented; format version 10. Loading a
new-layout folder reads the flows back, so the round trip holds.

Tested on its own: save a system with one member with a flow into a temp folder, inspect the files
on disk, and load it back.

- [x] T012 [A1] RED (integration suite): `Save_MemberWithFlow_WritesItsFlowToItsOwnFileUnderFlows`: after saving, `flows/orders.api/<FlowFileNames.NameOf(place.Key)>` exists, parses to an object whose `member` is `M:Orders.Service.Place` and whose `steps` keys are `0`, `1`, `2`; there is no other file in `flows/orders.api/` (the member `Load` has no flow). Fails today: flows are written inline in the code file and there's no `flows/` folder.
  - Note: the new A1, A3 and A2 flow tests live in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreFlowTests.cs` (with their own small setup), following the topic split `JsonSystemFolderStorePlanTests.cs` uses; renamed existing tests stay in `JsonSystemFolderStoreTests.cs`. Place's flow is a use of Load then a decision, so its keys are `0`, `1`.
- [x] T013 [A1] RED (integration suite): `Save_MemberWithFlow_CodeFileHoldsNoFlowAndHasFlowFiles`: `code/orders.api.json` has no `flow` property on any node, has `"hasFlowFiles": true`, and has no `hasFlows` property. Fails today: nodes carry `flow` and the file has `hasFlows`.
- [x] T014 [A1] RED (integration suite): `Save_AFlowThatUsesAnotherMember_NamesItAndHoldsNoCopyOfItsFlow`: give both `Place` and `Load` a flow, with `Place`'s step `0` a member use of `Load`; after saving, `Place`'s flow file's step `0` has `uses` = `M:Orders.Service.Load` and no `branches`, and `Load`'s steps appear only in `Load`'s own flow file. Fails today: there are no flow files. (Guards request goal 3.)
- [x] T015 [A1] RED (integration suite): `Save_GeneratedFiles_AreMinifiedWithoutEmptyValues`: after saving a build unit's code and an external package, `code/orders.api.json`, the flow file and the package file each hold no line break and no `null` and no `[]`. Fails today: they're indented and write `null`s.
- [x] T016 [A1] RED (integration suite): `Save_FilesPeopleRead_StayIndented`: the system file `shop.vas`, `components/orders.json` and `build-units/orders.api.json` still hold line breaks with two-space indenting. **Guard test**: passes today; it stops `CompactJsonOptions` from spreading.
- [x] T017 [A1] RED (integration suite): `Save_RefreshWithoutAMembersFlow_DeletesItsStaleFlowFile`: save with `Place` having a flow, then set the build unit's code again with `Place` having no flow and save `ForBuildUnitCode` again; `flows/orders.api/` no longer holds `Place`'s file. Fails today: no flow files.
- [x] T018 [A1] RED (integration suite): rename `Save_WritesFormatVersion9` to `Save_WritesFormatVersion10` and change its expected value to `10`. Fails today: the store writes `9`.
  - Note: `Save_NewSystem_SystemFileHoldsTheSystemDocument` and the package groups round-trip test also check the current format version; both now expect `10`.
- [x] T019 [A1] RED (integration suite, **guard test**): keep `Save_MemberWithFlow_LoadsTheSameFlowBack` unchanged as the round-trip check. It passes today, breaks while T020–T022 are half done, and must pass again after T023.
- [x] T020 [A1] GREEN: change the file shapes in `src/Core/VizArchitect.Core/Storage/`: `FlowFileDocument(string Member, IReadOnlyList<FlowStepFileDocument>? Steps)`; remove the `Flow` parameter from `CodeNodeFileDocument`; replace `bool HasFlows = false` with `bool HasFlowFiles = false` in `BuildUnitCodeFileDocument`. Update the XML doc comments.
- [x] T021 [A1] GREEN: in `src/Core/VizArchitect.Core/Storage/CodeFiles.cs`: `ToDocument(BuildUnit, BuildUnitCode)` writes nodes without flows and `HasFlowFiles: code.HasFlows`; add `FlowDocumentsOf(BuildUnitCode code)` returning one `FlowFileDocument(node.Key.Value, steps)` per node with a `Flow`; write empty step and branch lists as `null` (D3); change `FromDocument(BuildUnitCodeFileDocument, IReadOnlyDictionary<string, FlowFileDocument> flowsByMember, CodeOwner, string filePath)` to attach each node's flow from `flowsByMember` and set `HasFlows` from `document.HasFlowFiles`.
- [x] T022 [A1] GREEN: in `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`: set `FormatVersion = 10`; add `private const string FlowsFolderName = "flows"` and create it in `Save`; add `CompactJsonOptions` (as `JsonOptions` but `WriteIndented = false` and `DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull`) and use it in `SerializeItem` for build unit code and external package files; in `WriteItem`, for `item.IsBuildUnitCode`: create `flows/<c>.<b>/`, write each flow document through `SafeFileWriter.Write` to `FlowFileNames.NameOf(...)` (refusing with a `SystemFolderException` naming both members if two names collide), delete every `*.json` in that folder not written this time, then write the code file last. Update the class's summary comment to list `flows/`.
- [x] T023 [A1] GREEN: in `JsonSystemFolderStore.AddCode`/`WithCodeFrom`: when a code document has `HasFlowFiles`, read every `*.json` in `flows/<c>.<b>/` (if the folder exists) into a dictionary by `Member` and pass it to `CodeFiles.FromDocument`. Make T012–T019 pass.
  - Note: `CodeFiles.FromDocument` takes the flows already mapped (`IReadOnlyDictionary<string, MethodFlow>`) rather than `FlowFileDocument`s, so a bad flow step's error names its flow file; `CodeFiles.FlowOf` maps one flow file. Empty node and link lists are also written as `null`.
- [x] T024 [A1] REFACTOR: pull the flow folder writing and reading into small private methods (`WriteFlowFiles`, `ReadFlowFiles`, `FlowsFolderOf`) in `JsonSystemFolderStore`, keep file names in constants, then re-run the integration suite focused filter.
- [x] T025 [A1] Update the other tests that read `hasFlows` or a node's inline `flow` from a saved file so they read the new layout (search `tests/` for `"hasFlows"` and `"flow"` used with `JsonNode`/`JsonDocument`), then run the full suite.
  - Note: the only one was `Load_CodeFileWithoutHasFlows_HasFlowsFalse`, renamed here as T026 plans. Full suite: all pass.

## Phase 4: A3 Load a system's code and flows

Goal: old-layout folders open with their flows reading as not refreshed (BC3); a misnamed flow
file, a flow file for a member that isn't in the build unit, and a flows folder with no code file
are refused with a message naming the file.

Tested on its own: save a system, edit the files on disk to the case under test, then load.

- [x] T026 [A3] RED (integration suite, **guard test**): rename `Load_CodeFileWithoutHasFlows_HasFlowsFalse` to `Load_CodeFileWithoutHasFlowFiles_HasFlowsFalse` and remove `hasFlowFiles` (instead of `hasFlows`) from the saved code file before loading. It already passes once A1 is in; it guards the new field.
- [x] T027 [A3] RED (integration suite): `Load_AFormat9CodeFileWithInlineFlows_OpensWithFlowsNotRefreshed`: write `code/orders.api.json` by hand in the version 9 shape (indented, `"hasFlows": true`, `Place` with an inline `flow`) and the system file at `formatVersion` 9; loading succeeds, the build unit's `Code.HasFlows` is false and `loaded.FlowOf(api, place.Key)` is null. Fails today: version 9 inline flows load with `HasFlows` true.
  - Note: once A1 was in, this passed on first run (a code file without `hasFlowFiles` reads no flows), so it stands as a guard test.
- [x] T028 [A3] RED (integration suite): `Load_AFormat9Folder_MethodFlowSaysRefreshThisBuildUnit`: open the same hand-written version 9 folder through `OpenSystem`/`IOpenSystem` as other integration tests do, ask `MethodFlowFor` the `Place` member, and assert the refusal is today's not-refreshed message ("Refresh this build unit to see its method flows."). Fails today: the flow is returned.
  - Note: likewise a guard test after A1; it opens the folder through `AddVizArchitectCore` and `ISystemSessions`.
- [x] T029 [A3] RED (integration suite): `Load_AFlowFileNamedAfterAnotherMember_ThrowsNamingTheFile`: after saving, rename `Place`'s flow file to `wrong-000000000000.json`; `Load` throws `SystemFolderException` whose message holds `wrong-000000000000.json` and the name it should have. Fails today: no flow files are read.
- [x] T030 [A3] RED (integration suite): `Load_AFlowFileForAMemberNotInTheBuildUnit_ThrowsNamingTheFile`: after saving, write a flow file for `M:Orders.Service.Gone` (named by `FlowFileNames.NameOf`) into `flows/orders.api/`; `Load` throws `SystemFolderException` naming the file. Fails today: flow files aren't read.
- [x] T031 [A3] RED (integration suite): `Load_AFlowsFolderWithNoCodeFile_ThrowsNamingTheFolder`: after saving, delete `code/orders.api.json` and keep `flows/orders.api/`; `Load` throws `SystemFolderException` naming `orders.api`. Fails today: no flows folder is read.
- [x] T032 [A3] RED (integration suite): `Load_ANewerFormatVersion_ThrowsSystemFolderException` set to `formatVersion` 11. **Guard test**: confirm it still passes with the new version.
  - Note: no edit needed; the test already writes `FormatVersion + 1`.
- [x] T033 [A3] GREEN: in `JsonSystemFolderStore`: when reading flow files, check each file's name equals `FlowFileNames.NameOf(member)` and that the member is a node of the build unit, else throw `SystemFolderException` with a plain-English message naming the file (`"{file} holds the flow of {member}, so it should be named {expected}."`, `"{file} holds the flow of {member}, which isn't in \"{buildUnit}\" in \"{component}\"."`); after reading code files, refuse any `flows/<name>/` folder with no matching code file (`"flows/{name} holds method flows of a build unit with no generated code."`). Make T026–T032 pass.
  - Note: the folder check runs at the start of `AddCode` (`CheckEveryFlowsFolderHasACodeFile`); the file checks are `CheckFlowFile`. `CodeFiles.ParseKey` became `public` (the class stays internal) so the store reuses it.
- [x] T034 [A3] REFACTOR: keep the new messages as constants or message formats beside the existing ones in `JsonSystemFolderStore`, then re-run the integration suite focused filter.

## Phase 5: A2 Remove or re-ID a build unit

Goal: deleting `ItemRef.ForBuildUnitCode` deletes `flows/<c>.<b>/`, then the code file.

Tested on its own: save a build unit with flows, then save with its code file in `filesToDelete`.

- [x] T035 [A2] RED (integration suite): `Save_DeletingABuildUnitsCode_DeletesItsFlowsFolder`: save with `Place` having a flow, then `Save(system, temp.Path, Array.Empty<ItemRef>(), new[] { ItemRef.ForBuildUnitCode(OrdersId, ApiId) })`; neither `code/orders.api.json` nor `flows/orders.api/` exists. Fails today: only the code file is deleted.
- [x] T036 [A2] RED (integration suite): `Save_ReIdingABuildUnit_MovesItsFlowsToTheNewFolder`: save with flows, then apply `EditBuildUnitChange` with a new ID `api2` (as the existing re-ID tests do) and save its files; `flows/orders.api2/` holds `Place`'s flow file and `flows/orders.api/` is gone. Fails today: no flows folder.
  - Note: the test applies `EditBuildUnitChange` directly and saves its `FilesToWrite` and `FilesToDelete`.
- [x] T037 [A2] GREEN: in `JsonSystemFolderStore.Save`, replace the plain `File.Delete(FilePathOf(...))` loop with a private `DeleteItem(system, folderPath, item)` that, for `item.IsBuildUnitCode`, deletes `flows/<c>.<b>/` recursively if it exists, then the code file. Make T035–T036 pass.
- [x] T038 [A2] REFACTOR: tidy `DeleteItem`, then re-run the integration suite focused filter.

## Phase 6: A4 Notice another app's save

Goal: unchanged behavior: writing a flow file moves the folder's stamp, so the desktop reloads.

- [x] T039 [P] [A4] RED (integration suite, **guard test**): in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreStampTests.cs`, `StampOf_AFlowFileChanges_TheStampMoves`: save a system with a flow, take `StampOf`, rewrite the flow file with different content, take `StampOf` again; the two differ. Passes once Phase 3 is in (subfolders are already stamped).
- [x] T040 [A4] Run the integration suite; no GREEN needed if T039 passes. If it fails, make `StampOf` include files under `flows/` and add the matching REFACTOR.
  - Note: T039 passed; no code change.

## Phase 7: A5 See or plan a method flow

Goal: unchanged behavior: flows are in memory after loading, so the method flow view, `flow show`
and plan edits work as today.

- [x] T041 [A5] Run the full suite (`dotnet test VizArchitect.sln`); the existing method flow, `flow` command and plan flow step tests must pass unchanged. No RED task: this action changes no behavior.

## Phase 8: Polish

- [x] T042 Refresh `sample_systems/MiRead` in the new layout (`code refresh-all` through the command-line app on that folder, with its code location set to the MiRead source), and check `flows/` exists and no file in the folder is over 50 MB.
  - Note: the sample already used `/home/lydian/Projects/OAISD/MiRead` as its machine code location, so only `code refresh-all` ran. Result: format 10, 2,583 flow files, 74 MB → 44 MB, biggest file 16 MB → 6.5 MB.
- [x] T043 Run the performance suite (`dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only`); T002, T003 and the existing method flow timing tests must pass against the refreshed sample. If load or save misses its target, stop and report the times; don't raise the target.
  - Note: the first full run failed the save target (211 ms) because the new `FolderTimingTests` class ran in parallel with `MapActionTimingTests`, which was re-reading MiRead's code. Alone it took 89–90 ms (load 983–1,185 ms). Added `tests/Core/VizArchitect.Core.PerformanceTests/TestParallelization.cs` (`DisableTestParallelization = true`) so timing tests run one at a time; the whole suite then passed with the targets unchanged.
- [x] T044 [P] Apply the architecture doc changes from [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/modules/VizArchitect.Core.md`.
  - Note: also updated `docs/architecture/test-suites/performance-tests/architecture.md` for `FolderTimingTests`, `MiReadCopy.FolderPath` and the one-at-a-time rule, which the plan didn't foresee. The flow-file refusals went into the module doc's bad-files section.
- [x] T045 [P] Apply the domain changes from [request.md](request.md) **Domain changes** to `docs/domain/storage/system-folder.md` and `docs/domain/map/code/flow/method-flow.md` (Rules and In code → Data).
- [x] T046 [P] Update `docs/domain/map/code/flow/method-flow.md`'s and `docs/domain/storage/system-folder.md`'s **In code** sources to name `FlowFileNames.cs` and the `flows/` folder.
- [x] T047 Run the full suite (`dotnet test VizArchitect.sln`) once more and fix anything that fails.

---

## Dependencies

```text
Setup (T001–T004)  →  Foundational (T005–T011)  →  A1 Save (T012–T025)
                                                     ├→ A3 Load (T026–T034)
                                                     ├→ A2 Remove / re-ID (T035–T038)
                                                     └→ A4 Notice a save (T039–T040)
                                     A1, A3, A2, A4  →  A5 See a flow (T041)  →  Polish (T042–T047)
```

- The baseline (T001–T004) must run **before** any store change, on today's layout.
- A3, A2 and A4 each need A1's files on disk, and are independent of each other.

## Parallel examples

- **Foundational:** T005–T009 are separate tests in one new file; write them together.
- **A1:** T012–T018 are separate tests in one file; write them together, then T020–T023 in order.
- **After A1:** A3 (T026–T034), A2 (T035–T038) and A4 (T039–T040) can go in parallel. A2 and A3
  touch different methods of `JsonSystemFolderStore`, but the same file, so merge with care.
- **Polish:** T044, T045 and T046 touch different docs.

## Implementation strategy

1. **Smallest useful increment:** Setup, Foundational and A1. New saves write the split, minified
   layout and load it back. That alone fixes the push for a freshly refreshed folder.
2. Then A3, so old folders open safely and bad files are refused clearly.
3. Then A2, so removing or re-IDing a build unit leaves nothing behind.
4. Then A4 and A5 as checks that nothing else moved, then Polish: refresh the sample, check speed,
   update the docs.

## Summary

| | |
|---|---|
| Total tasks | 47 |
| Setup | 4 |
| Foundational | 7 |
| A1 Save | 14 |
| A3 Load | 9 |
| A2 Remove / re-ID | 4 |
| A4 Notice a save | 2 |
| A5 See a flow | 1 |
| Polish | 6 |

**Test suites:** unit (naming rule), integration (every store change), performance (load and save
timing). Headless UI and release tests aren't needed: no menu, dialog, map or packaging change.
Every suite's When to use section is filled in.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking (task planning):**

- The existing round-trip test would break between saving and loading the new layout, so reading
  flow files for a new-layout folder moved into A1 (T023). A3 keeps the old-folder and bad-file
  rules.
- `CodeFiles` is internal and Core has no `InternalsVisibleTo`, so its mapping is tested through
  the store in the integration suite. `FlowFileNames` is `public static`, like `FolderCheck`, so
  the unit suite can test it.
- The design's "not noticeably slower" requirement had no test, so Setup records a baseline on
  today's layout first (T002–T004), and Polish re-runs it on the refreshed sample (T043).

**Fixed while checking (implementation):** the one-at-a-time rule for timing tests
(`TestParallelization.cs`, noted under T043) traces to the speed requirement, and its test-suite doc
change is noted under T044. T027, T028 and T039 turned out to pass as soon as A1 was in, and are
recorded as guard tests. Every check still passes.
