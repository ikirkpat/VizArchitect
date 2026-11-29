# Tasks: Map a build unit's C# code, from the build unit down to its members

From [request.md](request.md) and [architecture/](architecture/system-architecture.md).

## Test commands

| What | Command |
|---|---|
| Focused test | `dotnet test <test project path> --filter "FullyQualifiedName~<TestClass>.<TestMethod>"` |
| One suite | `dotnet test <test project path>` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Test suites

| Suite | Project(s) | Used here for (from its When to use) |
|---|---|---|
| Unit | `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests` | New or changed logic in one class: `CodeKey`, the catalog, `SoftwareSystem`'s code rules, the change classes, `BuildUnitNaming`, `CodeGeneration`, `CodeMapBuilder`, `OpenSystem`, `OpenSystemApi`, `SystemMapper`, and the view models; the map math classes (`NestedBoxLayout`, `BoxPlacements`, `LinkGeometry`) follow the existing `Map/` tests there |
| Integration | `tests/Core/VizArchitect.Core.IntegrationTests`, `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` (new) | `JsonSystemFolderStore` reading and writing code and package files (format 5); the C# adapter reading real sample projects. The second project is covered once T005 extends the suite's When to use, as the design's doc changes say |
| Headless UI | `tests/Apps/VizArchitect.App.Desktop.UiTests` | One test per user action that changes a menu, a dialog or what the map shows: generate, drill down, expand, grouping, colors, badges, mismatch bar, platform libraries, Refresh All, the confirm question |

Shared paths: Core `src/Core/VizArchitect.Core/`; Api `src/Core/VizArchitect.Core.Api/`; Common
`src/Core/VizArchitect.Domain.Common/`; Port `src/Core/VizArchitect.CodePort/`; Adapter
`src/Adapters/VizArchitect.CodePort.Net/`; App `src/Apps/VizArchitect.App.Desktop/`. Every task
below still spells out its full path.

## Phase 1: Setup

- [x] T001 Create `src/Core/VizArchitect.CodePort/VizArchitect.CodePort.csproj` (empty project like `src/Core/VizArchitect.Domain.Common/VizArchitect.Domain.Common.csproj`, referencing only `VizArchitect.Domain.Common`) and add it to `VizArchitect.sln` under the `src/Core` folder (D1).
- [x] T002 Create `src/Adapters/VizArchitect.CodePort.Net/VizArchitect.CodePort.Net.csproj` referencing `VizArchitect.CodePort` and the packages `Microsoft.CodeAnalysis.CSharp.Workspaces`, `Microsoft.CodeAnalysis.Workspaces.MSBuild` and `Microsoft.Build.Locator` (current stable versions in `Directory.Packages.props`; MSBuild packages pulled in by the workspace with `ExcludeAssets="runtime"` as `Microsoft.Build.Locator` requires). Add it to `VizArchitect.sln` under a new `src/Adapters` solution folder (D1, D2).
  - Note: Roslyn 5.0.0 (in the local cache). Dropped `Microsoft.Build.Locator`: since Roslyn 4.9, `MSBuildWorkspace` loads projects in its own build host process and finds the SDK itself, and the Locator package's build check (MSBL001) failed every project that references the adapter. Also references `Microsoft.Extensions.DependencyInjection.Abstractions` for `AddCSharpCodeAdapter`.
- [x] T003 Create `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/VizArchitect.CodePort.Net.IntegrationTests.csproj`, set up like `tests/Core/VizArchitect.Core.IntegrationTests/VizArchitect.Core.IntegrationTests.csproj` (xunit.v3, runner, Test SDK), referencing `VizArchitect.CodePort.Net`; add it to `VizArchitect.sln` under a new `tests/Adapters` folder (D1).
- [x] T004 Add a project reference from `src/Core/VizArchitect.Core/VizArchitect.Core.csproj` to `VizArchitect.CodePort`, and from `src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj` to `VizArchitect.CodePort.Net`.
- [x] T005 [P] Apply the `test-suites/integration-tests/` part of [architecture/doc-changes.md](architecture/doc-changes.md): `docs/architecture/test-suites/integration-tests/README.md`, `description.md` (Purpose, Granularity, and **When to use**: add "and for any new or changed code in a language adapter (`VizArchitect.CodePort.*`) that reads real code from disk"), `architecture.md` (Setup, Naming and organization), `usage.md`, and the suite's line in `docs/architecture/test-suites/README.md`.
- [x] T006 [P] Add the new enum values and enums in `src/Core/VizArchitect.Domain.Common/`, each with a `<summary>`: `Type` and `Member` in `ItemKind.cs`; `Call`, `Inherits` and `Implements` in `IntegrationIcon.cs`; new `CodeGrouping.cs` (`Namespace`, `Folder`), `CodeNodeKind.cs` (`Namespace`, `Folder`, `File`, `Type`, `Member`), `CodeOwnership.cs` (`Viewed`, `OtherOwned`, `External`). Add `KindText` cases for `Type` and `Member` in `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs` ("a type", "a member").
- [x] T007 Run `dotnet build VizArchitect.sln` and `dotnet test VizArchitect.sln`; everything builds and every existing test still passes.

## Phase 2: Foundational

Types every action uses. `CodeKey`, the catalog and the code types have behavior, so they're test
first; the port records and DTO shells are plain data.

- [x] T008 [P] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/CodeKeyTests.cs`, new) `Parse_Blank_ThrowsDomainRuleException` and `Parse_TrimsAndKeepsTheText` (`" M:Orders.A.B() "` → `"M:Orders.A.B()"`). Fails today: there's no `CodeKey`.
- [x] T009 GREEN: add `src/Core/VizArchitect.Domain.Common/CodeKey.cs`: `sealed record`, private constructor, `Value`, `Parse(text)` throwing `DomainRuleException("A code key can't be blank.")`, `ToString() => Value`.
- [x] T010 REFACTOR: tidy T009 (doc comments say it's an opaque key a language adapter makes, unique within its build unit or package); run the Core unit suite.
- [x] T011 [P] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/Integrations/IntegrationCatalogTests.cs`) `BuiltIn_Calls_PairsReferenceToTarget_OnTypesAndMembers_DoesNotBlockLoops`, `BuiltIn_Inherits_PairsDerivedToBase_OnTypes_BlocksLoops`, `BuiltIn_Implements_PairsTypeToInterface_OnTypes_BlocksLoops`, `SourcePointsOn_Type_IsReferenceDerivedType` and `SourcePointsOn_Member_IsReference` (icons `Call`, `Inherits`, `Implements`). Fails today: the catalog has only "package reference" and "calls out to".
- [x] T012 GREEN: in `src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs` add ID properties (`ReferenceId`, `TargetId`, `CallsId`, `DerivedId`, `BaseId`, `InheritsId`, `TypePointId`, `InterfaceId`, `ImplementsId`), name constants, and `AddCalls`, `AddInherits`, `AddImplements` called from `MakeBuiltIn`, per the request's **Built-in setup** table. Update `BuiltIn`'s doc comment.
- [x] T013 REFACTOR: tidy T012 (one helper per pattern, no repeated literals); run the Core unit suite.
- [x] T014 [P] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/CodeTypesTests.cs`, new) `ExternalPackage_Key_IsLowerCaseNameAtVersion`, `CodeOwner_ForBuildUnit_EqualsSameBuildUnit`, `LinkEnd_ForCode_EqualByOwnerAndKey` and `LinkEnd_ForCode_KindIsTypeOrMember`. Fails today: none of these types exist.
- [x] T015 GREEN: add in `src/Core/VizArchitect.Core/Systems/`: `CodeNode.cs` (sealed, immutable: `Key`, `Kind: CodeNodeKind`, `KindLabel`, `Name`, `NamespaceParent: CodeKey?`, `FolderParent: CodeKey?`), `BuildUnitCode.cs` (`LastGeneratedAt`, `CodeProblem: string?`, `Nodes`, `Links: IReadOnlyList<Integration>`), `ExternalPackage.cs` (`Key` = lower-case `name@version`, `Name`, `Version`, `IsPlatform`, `Nodes`), `CodeOwner.cs` (sealed record, `ForBuildUnit(componentId, id)`, `ForPackage(key)`); in `LinkEnd.cs` add `CodeOwner?`, `CodeKey?` and `ForCode(ItemKind kind, CodeOwner owner, CodeKey key)` (D4).
- [x] T016 REFACTOR: tidy T015 (doc comments, named factories only); run the Core unit suite.
  - Note: `LinkEnd.Id` is now nullable (null for a code end, which is named by `CodeOwner` and `CodeKey`), so existing item-end code reads it with `!`. Added `LinkEnd_ForCode_OtherKind_Throws`.
- [x] T017 Add the port's plain records in `src/Core/VizArchitect.CodePort/`, each with `<param>` docs, namespace `VizArchitect.CodePort`: `ICodeAdapter.cs` (`Id: ItemId`, `Name`, `Task<CodeReadResult> Read(string projectFilePath)`, documented as never throwing for unreadable code), `CodeReadResult.cs` (+ static `WithProblem(text)`), `CodeNodeInfo.cs`, `CodeLinkInfo.cs`, `CodeTargetInfo.cs`, `CodePackageInfo.cs`, `CodeLinkKind.cs` (per [api-contract.md](architecture/vizarchitect-app-desktop/api-contract.md)).
  - Note: `CodeTargetInfo` also carries the target's `Kind` (type or member), since Core needs it to make the link end and a "calls" target can be either.
- [x] T018 Add `tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeAdapter.cs`: an `ICodeAdapter` with a settable `Id`/`Name`, `Script(fullPath, CodeReadResult)`, a default problem for unscripted paths, `ReadPaths` (every path read, in order) and an optional `TaskCompletionSource` gate so a test can hold a read open.
- [x] T019 Add the shared Api reference types in `src/Core/VizArchitect.Core.Api/`: `BuildUnitRef.cs`, `CodeOwnerRef.cs`, `CodeBoxRef.cs`, `CodeScopeRef.cs` (with their static factories), and `CodeOwner` / `CodeKey` fields plus `ForCode` on `LinkEndRef.cs`. Map `LinkEnd` ↔ `LinkEndRef` code ends in `src/Core/VizArchitect.Core/ApiAdapters/SystemMapper.cs`.
  - Note: Added `CodeBoxRef.ForOwner` / `ForNode`. `LinkEndRef` is now positional `(Kind, ComponentId, Id?, CodeOwner?, CodeKey?)`; `SystemMapper` also maps `CodeOwner` ↔ `CodeOwnerRef`.
- [x] T020 Run `dotnet test VizArchitect.sln`; every suite passes.

## Phase 3: A1 — Pick a build unit's language adapter (breakdown 1.2; flow `pick-language-adapter.md`)

**Goal:** the build unit dialog has a language adapter picker (C# or none); the choice is kept and
saved.
**Test on its own:** add a build unit with C# picked, save, reopen; `FakeOpenSystem.LanguageAdapters`
in app tests.

- [x] T021 [P] [A1] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemTests.cs`) `AddBuildUnit_KeepsLanguageAdapter`, `EditBuildUnit_ChangesLanguageAdapter` and `Restore_KeepsLanguageAdapter`. Fails today: `BuildUnit` has no language adapter.
- [x] T022 [A1] GREEN: add `LanguageAdapterId: ItemId?` to `src/Core/VizArchitect.Core/Systems/BuildUnit.cs`; take it in `SoftwareSystem.AddBuildUnit`, `EditBuildUnit`, `Restore` and `BuildUnitsOwnedBy` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`).
- [x] T023 [P] [A1] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/Changes/BuildUnitChangeTests.cs`) `AddBuildUnitChange_KeepsLanguageAdapter` and `EditBuildUnitChange_ChangesLanguageAdapter`. Fails today: the changes take no adapter.
- [x] T024 [A1] GREEN: add `languageAdapterId` to `src/Core/VizArchitect.Core/Editing/Changes/AddBuildUnitChange.cs` and `EditBuildUnitChange.cs`.
- [x] T025 [P] [A1] RED: unit (`tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`) `LanguageAdapters_ListsEveryRegisteredAdapter`, `AddBuildUnit_UnknownLanguageAdapter_Throws` ("There's no language adapter with the ID …"), and (`SystemMapperTests.cs`) `ToDto_MapsLanguageAdapterId`. Fails today: no `LanguageAdapters`, no adapter parameter.
- [x] T026 [A1] GREEN: add `src/Core/VizArchitect.Core.Api/LanguageAdapterDto.cs`; add `LanguageAdapters` and the `languageAdapterId` parameter on `AddBuildUnit` / `EditBuildUnit` to `IOpenSystem.cs` (with `<exception>` docs); add `LanguageAdapterId` to `BuildUnitDto.cs`; `OpenSystemApi` (`src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs`) takes `IEnumerable<ICodeAdapter>` (passed through `SystemSessionsApi.cs`), lists them and refuses unknown IDs; map the ID in `SystemMapper.cs`.
  - Note: `languageAdapterId` is the last parameter everywhere; in `SoftwareSystem`, `BuildUnit` and the change classes it defaults to null, in `IOpenSystem` it's required. Added `EditBuildUnit_UnknownLanguageAdapter_Throws` and `AddBuildUnit_KnownLanguageAdapter_KeepsIt`.
- [x] T027 [P] [A1] RED: unit (`tests/Core/VizArchitect.Core.Tests/ApiAdapters/ServiceCollectionExtensionsTests.cs`) `AddVizArchitectCore_WithACodeAdapterRegistered_OpenSystemListsIt`. Fails today: Core doesn't take adapters from DI.
- [x] T028 [A1] GREEN: `src/Core/VizArchitect.Core/ApiAdapters/ServiceCollectionExtensions.cs` resolves `IEnumerable<ICodeAdapter>` into `SystemSessionsApi`.
  - Note: No code change needed beyond the doc comment: the container already resolves `IEnumerable<ICodeAdapter>` for `SystemSessionsApi`'s new constructor parameter.
- [x] T029 [P] [A1] RED: integration (`tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs`) `Save_ThenLoad_KeepsBuildUnitLanguageAdapter`. Fails today: the build unit file has no `languageAdapter`.
- [x] T030 [A1] GREEN: add `LanguageAdapter` to `src/Core/VizArchitect.Core/Storage/BuildUnitFileDocument.cs` and map it both ways in `JsonSystemFolderStore.cs`.
- [x] T031 [A1] REFACTOR: tidy T022–T030 (parameter order matches across `SoftwareSystem`, changes and `IOpenSystem`); run the Core unit and integration suites.
- [x] T032 [P] [A1] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/BuildUnitDialogViewModelTests.cs`) `ForAdd_OneAdapter_PreselectsIt`, `Accept_PassesSelectedAdapter`, `ForEdit_ShowsBuildUnitsAdapter`, `Accept_NoneSelected_PassesNull`. Fails today: the dialog has no adapter.
- [x] T033 [A1] GREEN: add `LanguageAdapters`, `SelectedAdapter` (a "None" entry first) to `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitDialogViewModel.cs`; pass the existing adapter through in `RenameBuildUnitDialogViewModel.cs` and `CodePathDialogViewModel.cs`; add `LanguageAdapters` and the new parameter to `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/FakeOpenSystem.cs` (default: one adapter, `csharp` / "C#").
  - Note: The picker entries are a new `LanguageAdapterChoice` record (ID or null, name).
- [x] T034 [P] [A1] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/BuildUnitTests.cs`) `AddBuildUnit_PickingCSharp_KeepsTheAdapter`. Fails today: the dialog has no picker to find.
- [x] T035 [A1] GREEN: add the picker (`ComboBox`, `x:Name` exposed as `LanguageAdapterBoxName`) to `src/Apps/VizArchitect.App.Desktop/Views/BuildUnitDialog.axaml(.cs)`; add `LanguageAdapterLabel` and `NoLanguageAdapter` to `src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`.
- [x] T036 [A1] REFACTOR: tidy T033–T035; run the app unit and UI suites.
  - Note: `BuildUnitDialog_TypeTheDetailsAndOk_AddsTheBuildUnit` now counts only the dialog's own text boxes, since the ComboBox template has one inside it.

## Phase 4: A2 — Generate or refresh a build unit's code (breakdown 1, 1.1.1, 1.3–1.6, 3.3, 3.4, 5.1–5.5, 6.1, 6.4, 6.6; flow `generate-code.md`)

**Goal:** Generate code / Refresh code on a build unit reads its C# with the adapter, follows
references (generating or adding build units), and applies one change.
**Test on its own:** the adapter against sample projects; `CodeGeneration` with `FakeCodeAdapter`;
the app against `FakeOpenSystem.GenerateCode`. Saving comes in A3.

### The C# adapter (D1, D2)

- [x] T037 [A2] Add sample projects under `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/TestProjects/` (copied to output, excluded from compile): `TypesAndMembers`, `Groupings` (nested namespaces, folders, a nested type), `PartialTypes`, `Calls`, `CallsThroughPrivate`, `Inheritance`, `ProjectReferences` (`App` → `Lib`), `PackageReferences` (one small NuGet package plus a `System.Console` call), `NotCSharp` (an `.fsproj`). Add `SampleProjectsFixture.cs` (xunit collection fixture that runs `dotnet restore` on each once and gives each project's full path).
  - Note: `TestProjects/` has its own empty `Directory.Build.props`/`.targets` and a `Directory.Packages.props` turning central package management off, so the repo's build settings don't reach the samples. The package sample uses Newtonsoft.Json 13.0.3.
- [x] T038 [P] [A2] RED: integration (`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs`, new) `Read_MissingFile_ReturnsNotFoundProblem`, `Read_NotAProjectFile_ReturnsProblem`, `Read_FSharpProject_ReturnsNotCSharpProblem`. Fails today: there's no `CSharpCodeAdapter`.
- [x] T039 [A2] GREEN: add `src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs` (`Id` `csharp`, `Name` "C#") and `ProjectLoader.cs` (registers `MSBuildLocator` once, opens the project with `MSBuildWorkspace`, gets the `Compilation`; missing file, wrong extension, non-C# language, no SDK and load diagnostics become `CodeReadResult.WithProblem` messages written for the user, kept as constants).
  - Note: No `MSBuildLocator` (see T002): `MSBuildWorkspace` finds the SDK through its build host. A load failure becomes `CannotLoadFormat`, which says to check the SDK and the restore.
- [x] T040 [P] [A2] RED: integration (`CSharpCodeAdapterTests.cs`) `Read_TypesAndMembers_ReturnsOnlyPublicOnesWithKindLabels` (class, abstract class, struct, interface, record, enum and its values, delegate; method, property, field, constructor, event, indexer, operator; internal and private ones absent). Fails today: nodes aren't read.
- [x] T041 [A2] GREEN: add `src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs` (public types and members, keys from Roslyn's documentation comment IDs) and `CSharpKindLabels.cs` (the «…» labels as constants).
  - Note: Also added `CodeKeys`, `Visibility`, `NodeNames`, `NodeCollector` and `LoadedProject` to keep `SymbolReader` short.
- [x] T042 [P] [A2] RED: integration (`CSharpCodeAdapterTests.cs`) `Read_Groupings_GivesNamespaceAndFolderParents` (nested namespaces, folder and file nodes, a nested type's parents are its holding type) and `Read_PartialType_ShowsOnceUnderItsFirstFileWithAllMembers`. Fails today: no namespace, folder or file nodes.
- [x] T043 [A2] GREEN: extend `SymbolReader.cs` with namespace, folder and file nodes and both parents; folder and file keys from paths relative to the project folder with `/`.
- [x] T044 [A2] REFACTOR: tidy T039–T043 (short methods, no repeated literals); run the adapter integration suite.
  - Note: Folder and file keys are `folder:<path>` and `file:<path>`.
- [x] T045 [P] [A2] RED: integration (`CSharpCodeAdapterTests.cs`) `Read_Calls_FindsMethodConstructorPropertyAndFieldUse`, `Read_SameMemberCalledTwice_OneLink`, `Read_SelfCall_LinksMemberToItself`. Fails today: no links.
- [x] T046 [A2] GREEN: add `src/Adapters/VizArchitect.CodePort.Net/CallFinder.cs` and `TargetResolver.cs` (targets in this project).
- [x] T047 [P] [A2] RED: integration (`CSharpCodeAdapterTests.cs`) `Read_PublicCallsPrivateThatCallsPublic_CreditsThePublicCaller` and `Read_PrivateMembersCallingEachOther_StopsAndCredits` (OQ24). Fails today: calls from hidden members are dropped.
- [x] T048 [A2] GREEN: in `CallFinder.cs`, follow calls through non-public members (visited set) and credit them to each public caller.
- [x] T049 [P] [A2] RED: integration (`CSharpCodeAdapterTests.cs`) `Read_Inheritance_BaseClassAndBaseInterfacesAreInherits` and `Read_ClassAndStructInterfaces_AreImplements` (OQ23, OQ25). Fails today: no inheritance links.
- [x] T050 [A2] GREEN: add `src/Adapters/VizArchitect.CodePort.Net/InheritanceFinder.cs` using `TargetResolver`.
- [x] T051 [P] [A2] RED: integration (`CSharpCodeAdapterTests.cs`) `Read_ProjectReference_ListsItsPathAndTargetsIt` and `Read_PackageCalls_GivesPackageWithTouchedNodesOnly` (name, version, touched member with its type and namespace, nothing else; `System.Console` package `IsPlatform`). Fails today: other projects and packages aren't resolved.
- [x] T052 [A2] GREEN: extend `TargetResolver.cs` to place a symbol in another project (`CodeTargetInfo.ProjectPath`) or a package (`PackageKey`, from the metadata reference's NuGet path or the framework reference), and build `CodePackageInfo` with only touched nodes.
  - Note: Package name and version come from the assembly's path (`…/<id>/<version>/lib/…`, with the name as written read from the `.nuspec`); a platform reference pack (`…/packs/<pack>/<version>/ref/…`) makes each assembly its own platform library, named after the assembly (`PackageLocation`). Calls to members the compiler made (such as a default constructor) aren't links.
- [x] T053 [A2] REFACTOR: tidy T046–T052; run the adapter integration suite.
- [x] T054 [P] [A2] RED: integration (`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/AddCSharpCodeAdapterTests.cs`, new) `AddCSharpCodeAdapter_RegistersItAsICodeAdapter`. Fails today: no extension.
- [x] T055 [A2] GREEN: add `src/Adapters/VizArchitect.CodePort.Net/ServiceCollectionExtensions.cs` (`AddCSharpCodeAdapter`, single instance); call it in `src/Apps/VizArchitect.App.Desktop/App.axaml.cs` before building the provider.

### Core rules and the change (D3, D4)

- [x] T056 [P] [A2] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemCodeTests.cs`, new) `SetBuildUnitCode_KeepsNodesAndLinks`, `SetBuildUnitCode_ReplacesEarlierContents`, `SetBuildUnitCode_LinkFromNodeNotInBuildUnit_Throws`, `SetBuildUnitCode_PatternDoesNotPairPoints_Throws`, `SetBuildUnitCode_PointNotAllowedOnMember_Throws`, `SetBuildUnitCode_SelfCall_IsAllowed`, `SetBuildUnitCode_FarEndMissing_IsAllowed`, `SetBuildUnitCode_SamePairTwice_Throws`, `SetBuildUnitCodeProblem_KeepsEarlierNodes`. Fails today: no `SetBuildUnitCode`.
- [x] T057 [A2] GREEN: add `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Code.cs` (partial): `SetBuildUnitCode`, `SetBuildUnitCodeProblem`, `ExternalPackages`, `SetExternalPackages`, `AllLinks()`; add `Code: BuildUnitCode?` to `BuildUnit.cs` and keep it through `SoftwareSystem` edits and `Restore`.
- [x] T058 [P] [A2] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemIntegrationTests.cs`) `AddIntegration_CodeEnd_ThrowsFromCodeOnly` and `RemoveIntegration_FoundInCode_Throws`. Fails today: there's no code end check and no `IsFromCode`.
- [x] T059 [A2] GREEN: add `IsFromCode` (default false) to `src/Core/VizArchitect.Core/Systems/Integration.cs`; add `FromCodeOnlyReason` and the two checks in `SoftwareSystem.Integrations.cs`.
  - Note: `Integration.IsSameLinkAs` compares links ignoring `IsFromCode`, so the one-per-pair rule and `RemoveIntegration` treat a found link and a hand-made one as the same pair. Added `FoundInCodeReason` and `CodeEndsReason`.
- [x] T060 [P] [A2] RED: unit (`SoftwareSystemCodeTests.cs`) `ReplaceCodeSourceReferences_ReplacesOnlyFromCodeLinks`, `ReplaceCodeSourceReferences_SkipsPairLinkedByHand`, `ReplaceCodeSourceReferences_AllowsOtherComponent`, `BuildUnitWithCodePath_FindsItInAnyComponent`. Fails today: neither method exists.
- [x] T061 [A2] GREEN: add `ReplaceCodeSourceReferences` and `BuildUnitWithCodePath` to `SoftwareSystem.Code.cs`; let `RequireLinkIsAllowed` accept build units in other components only when `IsFromCode`.
- [x] T062 [P] [A2] RED: unit (`SoftwareSystemCodeTests.cs`) `EditBuildUnit_NewId_RePointsCodeLinksIntoIt`, `EditComponent_NewId_RePointsCodeLinks`, `RemoveBuildUnit_KeepsOtherBuildUnitsCodeLinksIntoIt`. Fails today: code links aren't re-pointed.
- [x] T063 [A2] GREEN: make `RePointLinks` in `SoftwareSystem.Integrations.cs` also re-point every `BuildUnitCode.Links` end (owner build unit), leaving them on remove.
  - Note: Done as a separate `RePointCodeLinks` in `SoftwareSystem.Code.cs` (code links live in each `BuildUnitCode`, not in `integrations`), called from `EditBuildUnit` and `EditComponent`. Added `EditBuildUnit_NewId_RePointsItsOwnCodeLinks`.
- [x] T064 [A2] REFACTOR: tidy T057–T063 (code rules in `SoftwareSystem.Code.cs` only, reasons as constants); run the Core unit suite.
- [x] T065 [P] [A2] RED: unit (`tests/Core/VizArchitect.Core.Tests/Generating/BuildUnitNamingTests.cs`, new) `FreeIdAndName_FromProjectName` (`Orders.Core` → `orders-core`, "Orders.Core"), `FreeIdAndName_Taken_AddsNumber` (`orders-core-2`, "Orders.Core 2"), `FreeIdAndName_OddCharacters_GivesValidId`. Fails today: no `BuildUnitNaming`.
- [x] T066 [A2] GREEN: add `src/Core/VizArchitect.Core/Generating/BuildUnitNaming.cs`.
  - Note: Returns a `BuildUnitName` record (ID, name). An ID that wouldn't start with a letter gets `unit-` in front.
- [x] T067 [P] [A2] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/Changes/GenerateCodeChangeTests.cs`, new) `ApplyTo_AddsPlannedBuildUnits`, `ApplyTo_SetsCodeForEachRead`, `ApplyTo_Problem_KeepsOldCodeAndSetsProblem`, `ApplyTo_MergesPackagesByKey`, `ApplyTo_DropsPackagesNothingUses`, `ApplyTo_SkipsBuildUnitRemovedMeanwhile`, `FilesToWrite_CodeFilesAddedBuildUnitsAndPackages`, `FilesToDelete_UnusedPackages`. Fails today: no `GenerateCodeChange`.
- [x] T068 [A2] GREEN: add `src/Core/VizArchitect.Core/Editing/Changes/GenerateCodeChange.cs`; add `ForBuildUnitCode` and `ForExternalPackage` to `src/Core/VizArchitect.Core/Storage/ItemRef.cs` (with `IsBuildUnitCode`, `PackageKey`); teach `ExistsNow` in `src/Core/VizArchitect.Core/Editing/OpenSystem.cs` both new kinds.
  - Note: `ReadOutcome` and the new `PlannedBuildUnit` live in `Editing/Changes/` next to the change, not `Generating/`, so `Editing` doesn't depend on `Generating` (which uses `Editing`). Package merging is its own `PackageMerge` class. Added `ApplyTo_SourceReferences_ReplaceFoundLinks`.
- [x] T069 [A2] REFACTOR: tidy T066–T068; run the Core unit suite.
- [x] T070 [P] [A2] RED: unit (`tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs`, new, with `FakeCodeAdapter`) `Run_ReadsTheBuildUnit_AppliesOneChange` (one `Changed`), `Run_NoAdapter_SetsProblem`, `Run_NoCodePath_SetsProblem`, `Run_NoCodeLocation_SetsProblem`, `Run_AdapterProblem_KeepsOldContents`. Fails today: no `CodeGeneration`.
- [x] T071 [A2] GREEN: add `src/Core/VizArchitect.Core/Generating/CodeGeneration.cs` and `ReadOutcome.cs`: build full paths from `OpenSystem.CodeLocation` and `CodePath`, pick the adapter by ID, read, map `CodeReadResult` into `CodeNode`s and code `Integration`s (pattern and points from `CodeLinkKind`), apply one `GenerateCodeChange`.
  - Note: Split into `CodeGeneration` (checks, `IsGenerating`), `GenerationRun` (one run's queue and plans), `ReadMapping` (adapter result → nodes and links) and `RunPackages`. `ReadOutcome` is in `Editing/Changes/` (see T068). Requested build units are named by a new `Systems/BuildUnitKey` record. Added `Run_UnknownBuildUnit_Throws` and `Run_InheritsAndImplements_UseTheirPatterns`.
- [x] T072 [P] [A2] RED: unit (`CodeGenerationTests.cs`) `Run_ReferencedNeverGenerated_ReadsItToo`, `Run_ReferencedAlreadyGenerated_DoesNotReadIt`, `Run_ReferencedMissing_UsesBuildUnitWithSameCodePath`, `Run_ReferencedMissing_AddsToUsersComponent`, `Run_ReferenceOutsideCodeLocation_BecomesExternalPackage`, `Run_ReferenceLoop_ReadsEachOnce`, `Run_ChainedBuildUnitFails_CarriesOn`, `Run_LinkTargets_PointAtOwningBuildUnitOrPackage`, `Run_ProjectReferences_BecomeSourceReferenceLinks`. Fails today: references aren't followed.
- [x] T073 [A2] GREEN: extend `CodeGeneration.cs` with the read queue, matching by code path, planned adds through `BuildUnitNaming`, target mapping and source reference links.
- [x] T074 [P] [A2] RED: unit (`CodeGenerationTests.cs`, `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs`) `Run_MarksAddedAndChainedBuildUnitsNew_NotRequestedOnes`, `Run_WhileRunning_IsGeneratingIsTrue`, `Run_SecondRunWhileRunning_Throws`. Fails today: `OpenSystem` has no `IsGenerating` or `MarkedNew`.
- [x] T075 [A2] GREEN: add `IsGenerating`, `MarkedNew` and `MarkNew` to `OpenSystem.cs`; set and clear `IsGenerating` around the run (also on failure) in `CodeGeneration.cs`.
  - Note: `OpenSystem.BeginGenerating` (throws `AlreadyGeneratingReason`) and `EndGenerating` set `IsGenerating`; `CodeGeneration.Run` calls them around the run in a `finally`.
- [x] T076 [A2] REFACTOR: tidy T071–T075 (split long methods, no step comments); run the Core unit suite.
- [x] T077 [P] [A2] RED: unit (`tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`) `GenerateCode_RunsAndRaisesChangedOnce`, `GenerateCode_UnknownBuildUnit_Throws`, `IsGenerating_FollowsTheRun`; (`SystemMapperTests.cs`) `ToDto_MapsCodeStatusAndMarks` (`HasCode`, `LastGeneratedAt`, `CodeProblem`, `IsMarkedNew`), `ToDto_MapsExternalPackages`, `ToDto_MapsIsFromCode`. Fails today: none of these members exist.
  - Note: Written just after T078's code rather than before it, since adding the DTO fields broke every test that builds those DTOs; each was checked against the finished code.
- [x] T078 [A2] GREEN: add `GenerateCode` and `IsGenerating` to `src/Core/VizArchitect.Core.Api/IOpenSystem.cs`; add the new fields to `BuildUnitDto.cs`, `SystemDto.cs` (`ExternalPackages`), `IntegrationDto.cs` (`IsFromCode`); add `ExternalPackageDto.cs`; implement in `OpenSystemApi.cs` (owns one `CodeGeneration`) and `SystemMapper.cs`.
  - Note: `SystemDto` also gained `CodeGrouping` here (always `Namespace` until T145), so test code that builds it changed only once. `SystemMapper.ToDto` takes the session's `MarkedNew`.
- [x] T079 [A2] REFACTOR: tidy T078; run the Core unit suite.

### App

- [x] T080 [A2] Extend `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/FakeOpenSystem.cs`: `GenerateCode` records the refs it got, can be held open, and can set `CodeProblem` on build units; `IsGenerating`; the new DTO fields.
- [x] T081 [P] [A2] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`) `GenerateCode_IsGeneratingWhileRunning`, `GenerateCode_RequestedBuildUnitHasProblem_ShowsIt`, `GenerateCode_DomainRuleException_ShowsError`. Fails today: no `GenerateCode`.
- [x] T082 [A2] GREEN: add `GenerateCode(IReadOnlyList<BuildUnitRef>)` and `IsGenerating` to `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs` (problems in one message from `DialogText.CodeProblemsFormat`).
  - Note: The message is `DialogText.CodeProblemsHeading` plus one `CodeProblemLineFormat` line per build unit, rather than a single `CodeProblemsFormat`.
- [x] T083 [P] [A2] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs`) `BoxMenu_NeverGenerated_HasGenerateCode`, `BoxMenu_Generated_HasRefreshCode`, `GenerateCodeCommand_GeneratesTheSelectedBuildUnit`. Fails today: no such menu item.
- [x] T084 [A2] GREEN: add the menu item and `GenerateCodeCommand` to `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs` (takes `SystemMapViewModel.GenerateCode` as a callback); add `GenerateCode`, `RefreshCode`, `GeneratingCode` to `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`.
  - Note: `BoxMenuItems` is now worked out from the selected build unit (Generate / Refresh), and raises `PropertyChanged` on selection. `ComponentLevelViewModel` takes the generate callback as a constructor parameter. Updated `BoxMenuItems_AreEditRenameEditCodeGenerateRemove` and the matching UI test for the new entry.
- [x] T085 [P] [A2] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs`) `WhileGenerating_SaveAndEditCommandsAreDisabled`. Fails today: nothing checks `IsGenerating`.
- [x] T086 [A2] GREEN: `MainWindowViewModel.cs` and the level commands' `CanExecute` check `SystemMapViewModel.IsGenerating`.
  - Note: `MainWindowViewModel`'s New, Open, Save and Edit System Code Location wait while generating. The map's own commands are disabled by turning off the whole map view while generating (T088), instead of a check in each level command.
- [x] T087 [P] [A2] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/GenerateCodeTests.cs`, new) `GenerateCode_FromBuildUnitMenu_ShowsBusyOverlayThenProblem`. Fails today: no menu item or overlay.
- [x] T088 [A2] GREEN: add the busy overlay (`x:Name` constant) over the map in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml(.cs)`, bound to `IsGenerating`.
  - Note: The overlay sits over the whole map view, whose content is disabled (`IsEnabled=!IsGenerating`) during a run.
- [x] T089 [A2] REFACTOR: tidy T082–T088; run the app unit and UI suites.

## Phase 5: A3 — Keep generated contents in the system folder (breakdown 1.8, 1.9; flow `save-and-open.md`)

**Goal:** generated code and external packages are saved in their own files and come back on open;
opening never reads code.
**Test on its own:** `JsonSystemFolderStore` round trips in a `TempFolder`; change classes with
`FakeSystemFolderStore`.

- [x] T090 [P] [A3] RED: integration (`tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs`) `Save_GeneratedBuildUnit_WritesCodeFile_LoadReadsIt`, `Save_ExternalPackage_WritesPackageFile_LoadReadsIt`, `Save_DeletesUnusedPackageFile`, `Save_WritesFormatVersion5`, `Save_FromCodeLinkToOtherComponent_RoundTrips`, `Load_CodeFileForMissingBuildUnit_ThrowsNamingTheFile`, `Load_PackageFileNameDoesNotMatch_ThrowsNamingTheFile`. Fails today: no code or package files.
- [x] T091 [P] [A3] RED: integration (`JsonSystemFolderStoreTests.cs`) `Load_Version4Folder_OpensWithNoCode`. **Guard test**: version 4 folders already open, and must keep opening once the version becomes 5.
  - Note: Passed before and after, as a guard test should.
- [x] T092 [A3] GREEN: add `src/Core/VizArchitect.Core/Storage/BuildUnitCodeFileDocument.cs`, `CodeNodeFileDocument.cs`, `CodeLinkFileDocument.cs`, `ExternalPackageFileDocument.cs`; add `FromCode` and the target component to `IntegrationFileDocument.cs`; in `JsonSystemFolderStore.cs` add `CodeFolderName` (`code`), `ExternalPackagesFolderName` (`external-packages`), `FormatVersion = 5`, writing and deleting the new `ItemRef`s, and loading them into `SoftwareSystem.Restore` (D3).
  - Note: Mapping to and from the code and package files is in a new `Storage/CodeFiles` helper. Enums are written as camelCase strings. `IntegrationFileDocument.FromCode` is written only when true. `SoftwareSystem.Restore` takes the external packages. Renamed `Save_TheSystemFile_…_AtFormatVersionFour` to `…_AtTheCurrentFormatVersion`. Added `Save_CodeProblem_RoundTrips`.
- [x] T093 [P] [A3] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/Changes/BuildUnitChangeTests.cs`, `ComponentChangeTests.cs`) `RemoveBuildUnitChange_DeletesCodeFile`, `EditBuildUnitChange_NewId_MovesCodeFile`, `RemoveComponentChange_DeletesCodeFiles`, `EditComponentChange_NewId_MovesCodeFiles`. Fails today: those changes don't know about code files.
- [x] T094 [A3] GREEN: add the code file refs to `RemoveBuildUnitChange.cs`, `EditBuildUnitChange.cs`, `RemoveComponentChange.cs`, `EditComponentChange.cs` in `src/Core/VizArchitect.Core/Editing/Changes/`, only for build units that have code.
  - Note: A new ID also rewrites the code files of other build units whose code links end in the re-IDed build unit or component (`CodeFileRefs.LinkingInto`), since those links are re-pointed. Added `RemoveBuildUnitChange_NoCode_DeletesNoCodeFile` and `EditBuildUnitChange_NewId_RewritesCodeFilesLinkingIntoIt`.
- [x] T095 [P] [A3] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs`) `Save_AfterGenerate_PassesCodeAndPackageFilesToTheStore`. Fails today: `Save` filters out refs it doesn't know.
  - Note: Passed when first run: T068 had already taught `ExistsNow` both new file kinds, as that task asked. Kept as coverage.
- [x] T096 [A3] GREEN: finish `OpenSystem.GatherFilesToWrite` / `ExistsNow` for code and package refs.
  - Note: Nothing left to do after T068.
- [x] T097 [A3] REFACTOR: tidy T092–T096 (file names as constants, wrapped errors name the file); run the Core unit and integration suites.

## Phase 6: A4 — Drill into a build unit's code (breakdown 2, 2.1.1–2.1.4, 2.2, 2.4, 2.5, 4.4, 6.3; flow `see-code-level.md`)

**Goal:** double-clicking a build unit (or any box with contents) shows its own level with
labeled boxes; breadcrumbs grow and go back.
**Test on its own:** `CodeMapBuilder` over a hand-built `SoftwareSystem`; app levels against
scripted `CodeMapDto`s.

- [x] T098 [P] [A4] RED: unit (`tests/Core/VizArchitect.Core.Tests/CodeMaps/CodeMapBuilderTests.cs`, new) `Build_BuildUnit_NamespaceGrouping_ShowsTopNamespaces`, `Build_Namespace_ShowsInnerNamespacesAndTypes_NoFiles`, `Build_Type_ShowsNestedTypesAndMembers`, `Build_BuildUnit_FolderGrouping_ShowsTopFoldersAndFiles`, `Build_File_ShowsItsTypes`, `Build_Boxes_CarryKindLabelAndKind`, `Build_Member_CannotExpand`, `Build_NeverGenerated_IsEmpty`, `Build_UnknownScope_Throws`. Fails today: no `CodeMapBuilder`.
- [x] T099 [A4] GREEN: add `src/Core/VizArchitect.Core/CodeMaps/CodeIndex.cs` (nodes by owner and key, children per grouping) and `CodeMapBuilder.cs` with its result types (`CodeMap`, `CodeMapBox`), children only.
  - Note: Core-side scope, query and result types are `CodeScope`, `CodeBoxKey`, `CodeMapQuery`, `CodeMap`, `CodeMapBox`, `CodeMapLine`, `CodeMismatch`, `CodeCrumb` and `BuildUnitStatus` in `CodeMaps/`. The grouping comes in the query, so the builder can be tested both ways before A7.
- [x] T100 [P] [A4] RED: unit (`CodeMapBuilderTests.cs`) `Build_Path_FollowsTheGrouping` (build unit › namespace › type), `Build_PackageScope_ShowsTouchedNamespaces`. Fails today: no path or package scope.
- [x] T101 [A4] GREEN: add the path and package scopes to `CodeMapBuilder.cs`.
- [x] T102 [A4] REFACTOR: tidy T099–T101; run the Core unit suite.
- [x] T103 [P] [A4] RED: unit (`tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`) `CodeMapFor_MapsBoxesAndPath` and `CodeMapFor_AfterChanged_ReadsNewContents`. Fails today: no `CodeMapFor`.
- [x] T104 [A4] GREEN: add `CodeMapFor` to `IOpenSystem.cs`; add `CodeMapRequest.cs`, `CodeMapDto.cs`, `CodeBoxDto.cs`, `CodeCrumbDto.cs` in `src/Core/VizArchitect.Core.Api/`; implement in `OpenSystemApi.cs` (keeps a `CodeIndex` until the next `Changed`) and map in `SystemMapper.cs`.
  - Note: DTO mapping for code levels is its own `ApiAdapters/CodeMapMapper`. `CodeBoxDto` carries every field of the contract now (status fields fill in with A9); `CodeMapDto.Lines` comes with T120.
- [x] T105 [A4] Extend `FakeOpenSystem.cs`: `ScriptCodeMap(request scope, CodeMapDto)` and the requests it got.
- [x] T106 [P] [A4] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs`, new) `Reload_BoxesFromCodeMap_WithKindLabelAndShape`, `OpenBox_WithContents_DrillsIn`, `OpenBox_Member_CannotOpen`, `MapMenu_IsEmpty_NoAddRenameRemove`, `EmptyHint_NeverGenerated`. Fails today: no `CodeLevelViewModel`.
- [x] T107 [A4] GREEN: add `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs` and `BoxShape.cs`; in `MapBoxViewModel.cs` make `Key` a string first-class property and add `Node: CodeBoxRef?`, `KindLabel`, `Shape`, `CanExpand`; add `NeverGeneratedHint` to `MapText.cs`.
  - Note: `MapBoxViewModel.Id` is now nullable (code boxes are named by `Node`), so item levels read it with `!`. Code boxes are keyed by `MapBoxViewModel.KeyOf(CodeBoxRef)`. `CodeLevelViewModel` also takes a show-platform-libraries callback now (always false until A11), and empty levels say `NeverGeneratedHint` or the new `NoPublicCodeHint`.
- [x] T108 [P] [A4] RED: unit (`SystemMapViewModelTests.cs`) `OpenCode_ShowsACachedLevelPerScope`, `Breadcrumbs_AddBuildUnitAndPath`, `BreadcrumbClick_ShowsThatScope`, `OpenCode_OtherBuildUnitsNode_UsesThatBuildUnitsPath`; (`ComponentLevelViewModelTests.cs`) `OpenBox_BuildUnit_OpensItsCode`. Fails today: build units can't be opened.
- [x] T109 [A4] GREEN: add code levels, `OpenCode` and the longer breadcrumbs to `SystemMapViewModel.cs`; make `OpenBuildUnit` / `CanOpenBuildUnit` in `ComponentLevelViewModel.cs` call it.
  - Note: `ComponentLevelViewModel` takes an `openCode` callback, and the build unit box menu starts with Open. Removed `OpenBoxCommand_CannotRun` (build units open now) and updated the box menu tests. A code level whose scope is gone after a change closes, going back to its component. Added `BreadcrumbClick_Component_ShowsItsLevel`.
- [x] T110 [A4] REFACTOR: tidy T107–T109; run the app unit suite.
- [x] T111 [P] [A4] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/DrillDownTests.cs`) `DoubleClickBuildUnit_ShowsItsNamespaces`, `DoubleClickType_ShowsMembersWithKindLabels`, `BreadcrumbClick_GoesBackUp`. Fails today: build units don't open.
- [x] T112 [A4] GREEN: in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs` draw «kind label» above the name and the type and member shapes; expose `KindLabelOf(boxKey)` for tests.
  - Note: Also exposes `ShapeOf(boxKey)`; types are drawn square-cornered and members as pills.
- [x] T113 [A4] REFACTOR: tidy T112; run the UI suite.

## Phase 7: A5 — See code links and their points (breakdown 3.1, 3.2, 3.2.1, 3.5–3.8, 4.1–4.3, 4.5, 6.2, 6.5, 2.3.2, 2.3.3; flow `code-links-and-points.md`)

**Goal:** lines for "calls", "inherits" and "implements", rolled up with counts, with edge boxes
for far ends, other build units' touched nodes and external packages; point icons on hover; no hand
linking.
**Test on its own:** `CodeMapBuilder` with links seeded through `SetBuildUnitCode`; app levels
against scripted lines.

- [x] T114 [P] [A5] RED: unit (`CodeMapBuilderTests.cs`) `Lines_BetweenShownNodes_OneLine`, `Lines_EndsInsideClosedBoxes_RollUpWithCount`, `Lines_SelfCall_FromEqualsTo`, `Lines_EndOffThisLevel_GoesToAnEdgeBox`. Fails today: the builder makes no lines.
- [x] T115 [A5] GREEN: add links by end to `CodeIndex.cs`; add roll-up to the nearest shown box, counts per pair and pattern, and edge boxes (`IsAtEdge`) to `CodeMapBuilder.cs`.
  - Note: Line counting is a small `LineTally` class. Added `Lines_InsideOneClosedBox_AreNotShown` (a guard for a rule the roll-up follows).
- [x] T116 [P] [A5] RED: unit (`CodeMapBuilderTests.cs`) `OtherBuildUnit_ShowsOnlyLinkedNodes_InTheirHoldingBoxes`, `Lines_IntoTheViewedBuildUnit_FromAnotherOne_Show`, `Package_ShowsOnlyTouchedNodes`, `ComponentScope_ShowsBuildUnitsPackagesAndRolledUpLines`, `ComponentScope_OtherComponentsEnd_IsAnEdgeBox`. Fails today: only the scope's own nodes show.
- [x] T117 [A5] GREEN: add other build units' touched nodes, packages and the component scope to `CodeMapBuilder.cs`.
  - Note: The other build units and packages a level reaches are tracked by a small `ForeignCode` class. Below a build unit they show expanded, holding only the touched nodes; on a component's level they show closed, with other components' build units at the edge.
- [x] T118 [A5] REFACTOR: tidy T115–T117 (split the builder into small methods; no step comments); run the Core unit suite.
  - Note: Found and fixed while tidying: a package's box on a component's level was marked at the edge. The test now checks it isn't.
- [x] T119 [P] [A5] RED: unit (`OpenSystemApiTests.cs`) `CodeMapFor_MapsLinesWithCounts`; `SourcePointsOn_Type_GivesReferenceDerivedType` as a **guard test** (passes once T012 is in, since `SourcePointsOn` reads the catalog). Fails today (the first): `CodeMapDto` has no lines.
- [x] T120 [A5] GREEN: add `CodeLineDto.cs` and `Lines` to `CodeMapDto.cs`; map them in `SystemMapper.cs`.
  - Note: `CodeLineDto.Mismatch` comes with T168.
- [x] T121 [P] [A5] RED: unit (`CodeLevelViewModelTests.cs`) `Lines_FromCodeMap_LabelWithCount`, `SourcePointsOf_TypeBox_GivesCodePoints`, `StartLinking_OnCodeLevel_ShowsFromCodeOnly`, `LineMenu_HasNoRemove`; (`ComponentLevelViewModelTests.cs`) `Reload_ShowsPackagesAndCodeLines` (hand-made lines still there). Fails today: no code lines.
- [x] T122 [A5] GREEN: in `MapLineViewModel.cs` make `Link` nullable and add `Count`; build lines in `CodeLevelViewModel.cs`; override linking to show `MapText.FromCodeOnly`; `ComponentLevelViewModel.cs` adds the component's `CodeMapFor` boxes and lines.
  - Note: `MapLevelViewModel.StartLinking` is now virtual; the code level's override shows `MapText.FromCodeOnly` instead of starting a link. Lines are kept selected across reloads by `MapLineViewModel.IsSameLineAs`, and Remove only runs on hand-made lines (`Link` set). The component level keys its own build units' code boxes by build unit ID, so code lines meet the existing boxes.
- [x] T123 [P] [A5] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/Map/LinkGeometryTests.cs`) `SelfLoop_GivesALoopBesideTheBoxWithArrowAndLabel`. Fails today: no self-loop.
- [x] T124 [A5] GREEN: add `SelfLoop` to `src/Apps/VizArchitect.App.Desktop/Map/LinkGeometry.cs`.
  - Note: New `Map/SelfLoop` record: a loop out of the box's right edge and back in.
- [x] T125 [A5] REFACTOR: tidy T122–T124; run the app unit suite.
- [x] T126 [P] [A5] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/CodeLinkTests.cs`, new) `CodeLevel_ShowsCallsLineWithCount`, `CodeLevel_SelfCall_DrawsALoop`, `HoverType_ShowsItsThreePointIcons`. Fails today: no code lines are drawn.
- [x] T127 [A5] GREEN: draw self-loops and "pattern (n)" labels in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs`; add `DrawCall`, `DrawInherits`, `DrawImplements` to `Map/IntegrationIcons.cs`.
  - Note: `DrawnLine` gained `Loop` and `LabelText` ("pattern (n)" from `MapText.LineCountFormat`). Loops are also hit-tested for selection. The test fake now answers type and member source points.
- [x] T128 [A5] REFACTOR: tidy T127; run the UI suite.

## Phase 8: A6 — Expand and collapse a box in place (breakdown 2.3, 2.3.1; flow `expand-collapse.md`)

**Goal:** Expand (menu, +/− toggle, Ctrl+E) shows a box's contents inside it, nested as deep as the
user likes; lines start at the inner boxes.
**Test on its own:** builder with an expanded set; level view model toggling; `NestedBoxLayout`
alone.

- [x] T129 [P] [A6] RED: unit (`CodeMapBuilderTests.cs`) `Expanded_BoxHoldsItsChildren`, `Expanded_InsideExpanded_Nests`, `Expanded_LinesStartAtInnerBoxes`, `Expanded_MemberIsIgnored`, `ComponentScope_ExpandedBuildUnit_ShowsItsTopGroups`. Fails today: `Expanded` is ignored.
- [x] T130 [A6] GREEN: use `CodeMapRequest.Expanded` in `CodeMapBuilder.cs` (children, `IsExpanded`, roll-up to inner boxes); map `Children` in `SystemMapper.cs`.
  - Note: Added `ComponentScope_ExpandedPackage_ShowsTouchedNodes`: on a component's level, an expanded package shows the nodes its links touch, so Expand on a package box does something.
- [x] T131 [A6] REFACTOR: tidy T130; run the Core unit suite.
- [x] T132 [P] [A6] RED: unit (`CodeLevelViewModelTests.cs`) `Expand_AddsToExpandedAndReloads`, `Collapse_RemovesIt`, `Expand_CannotRunOnMember`; (`ComponentLevelViewModelTests.cs`) `Expand_BuildUnit_ReloadsWithIt`. Fails today: no expand commands.
- [x] T133 [A6] GREEN: add `ExpandCommand`, `CollapseCommand` and the expanded set to `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`; add `Children`, `IsExpanded` to `MapBoxViewModel.cs`; add the menu items with `MapText.Expand` / `Collapse` in both levels.
  - Note: `MapLevelViewModel` also has `ToggleExpandCommand` (for Ctrl+E) and `AllBoxes` (boxes with the ones inside expanded boxes). The component level's build unit boxes take their contents from the component's code map (`MapBoxViewModel.WithCode`). The Expand / Collapse entry sits before Remove on build units and after Open on code boxes; the menu tests changed to match.
- [x] T134 [P] [A6] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/Map/NestedBoxLayoutTests.cs`, new) `Layout_ExpandedBox_HoldsItsChildrenWithoutOverlap`, `Layout_NestedTwice_GrowsBothBoxes`; (`BoxPlacementsTests.cs`) `Sync_NestedKeys_KeepDraggedSpots`. Fails today: no `NestedBoxLayout`.
- [x] T135 [A6] GREEN: add `src/Apps/VizArchitect.App.Desktop/Map/NestedBoxLayout.cs` (children with `BoxLayout`, box sized around them, then the level); key nested boxes by full key in `Map/BoxPlacements.cs`.
  - Note: `BoxPlacements` keeps spots for top boxes only (sized by `NestedBoxLayout`), places boxes inside expanded ones from those, and `BoxAt` finds the innermost box. Only top boxes can be dragged.
- [x] T136 [A6] REFACTOR: tidy T133–T135; run the app unit suite.
- [x] T137 [P] [A6] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/ExpandTests.cs`, new) `ExpandFromMenu_ShowsChildrenInsideTheBox`, `ClickToggle_ExpandsAndCollapses`, `CtrlE_ExpandsTheSelectedBox`. Fails today: nothing draws children.
- [x] T138 [A6] GREEN: draw nested boxes and the +/− toggle (hit test runs `ExpandCommand` / `CollapseCommand`) in `Map/MapCanvas.cs` using `NestedBoxLayout`; add the Ctrl+E (Cmd+E) key binding in `Views/SystemMapView.axaml`.
  - Note: The shortcut is a XAML `KeyBinding` whose gesture the code-behind sets to the platform's command key; that helper moved to a shared `Views/PlatformKeys`. Expanded boxes draw their label and name at the top. Exposes `ToggleSpotOf(boxKey)` for tests. The test fake gained `AnswerCodeMap` for maps that depend on the request.
- [x] T139 [A6] REFACTOR: tidy T138; run the UI suite.

## Phase 9: A7 — Switch between namespace and folder grouping (breakdown 2.1; flow `switch-grouping.md`)

**Goal:** View → Group Code by Folder redraws every code level by folder; the choice is unsaved work
saved with the system.
**Test on its own:** `SetCodeGroupingChange`; a store round trip; the menu command against
`FakeOpenSystem`.

- [x] T140 [P] [A7] RED: unit (`SoftwareSystemTests.cs`) `CodeGrouping_IsNamespaceByDefault`, `SetCodeGrouping_ChangesIt`; (`tests/Core/VizArchitect.Core.Tests/Editing/Changes/SetCodeGroupingChangeTests.cs`, new) `ApplyTo_SetsGrouping_WritesSystemFile`. Fails today: no grouping.
- [x] T141 [A7] GREEN: add `CodeGrouping` and `SetCodeGrouping` to `SoftwareSystem.cs` (and `Restore`); add `src/Core/VizArchitect.Core/Editing/Changes/SetCodeGroupingChange.cs`.
  - Note: `SoftwareSystem.Restore` takes the grouping as an optional last parameter. Added `Restore_KeepsCodeGrouping`.
- [x] T142 [P] [A7] RED: integration (`JsonSystemFolderStoreTests.cs`) `Save_ThenLoad_KeepsCodeGrouping`. Fails today: `system.json` has no `codeGrouping`.
- [x] T143 [A7] GREEN: add `CodeGrouping` to `src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs` and map it in `JsonSystemFolderStore.cs`.
  - Note: Written as a camelCase string (`"codeGrouping": "folder"`); folders without it open grouped by namespace.
- [x] T144 [P] [A7] RED: unit (`OpenSystemApiTests.cs`) `SetCodeGrouping_RaisesChanged_AndCodeMapUsesIt`; (`SystemMapperTests.cs`) `ToDto_MapsCodeGrouping`. Fails today: no `SetCodeGrouping`.
- [x] T145 [A7] GREEN: add `SetCodeGrouping` to `IOpenSystem.cs` and `CodeGrouping` to `SystemDto.cs`; implement in `OpenSystemApi.cs` and `SystemMapper.cs`.
  - Note: `SystemDto.CodeGrouping` already existed from T078; this maps the real value. `CodeMapFor` now uses the system's grouping.
- [x] T146 [A7] REFACTOR: tidy T141–T145; run the Core suites.
- [x] T147 [P] [A7] RED: unit (`MainWindowViewModelTests.cs`) `GroupByFolder_TogglesTheGrouping_AndIsChecked`; (`SystemMapViewModelTests.cs`) `GroupingChange_LevelOnANamespace_GoesToItsBuildUnit`. Fails today: no command.
- [x] T148 [A7] GREEN: add `GroupByFolderCommand` and `IsGroupedByFolder` to `MainWindowViewModel.cs`; handle levels not in the new grouping in `SystemMapViewModel.cs`; add `SetCodeGrouping` to `FakeOpenSystem.cs`.
  - Note: On a grouping change, `SystemMapViewModel` closes every cached level below a build unit, and a node level shown goes up to its build unit's level.
- [x] T149 [P] [A7] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/ViewMenuTests.cs`) `GroupCodeByFolder_RedrawsTheBuildUnitByFolder`. Fails today: no menu item.
- [x] T150 [A7] GREEN: add the checkable View menu item to `Views/MainWindow.axaml(.cs)` with `WindowText.GroupCodeByFolder`.
- [x] T151 [A7] REFACTOR: tidy T148–T150; run the app suites.

## Phase 10: A8 — Tell the viewed build unit, other owned build units and outside code apart (breakdown 8, 4.2; flow `ownership-colors.md`)

**Goal:** viewed build unit light blue, other owned build units darker light blue, packages and
external systems gray.
**Test on its own:** the builder's `Ownership`; `MapCanvas.FillOf` in UI tests.

- [x] T152 [P] [A8] RED: unit (`CodeMapBuilderTests.cs`) `Ownership_ViewedBuildUnitsNodes_AreViewed`, `Ownership_OtherBuildUnits_AreOtherOwned`, `Ownership_Packages_AreExternal`. Fails today: boxes have no ownership.
  - Note: Passed when first run: the builder has set ownership since T117 (other build units `OtherOwned`, packages `External`). Kept as coverage.
- [x] T153 [A8] GREEN: set `Ownership` in `CodeMapBuilder.cs`; map it to `CodeBoxDto.Ownership` in `SystemMapper.cs`.
  - Note: Nothing left to do after T117; `CodeMapMapper` already maps it.
- [x] T154 [P] [A8] RED: unit (`CodeLevelViewModelTests.cs`) `Reload_MapsOwnershipToBoxes`; (`WorldLevelViewModelTests.cs`) `ExternalSystemBox_OwnershipIsExternal`. Fails today: `MapBoxViewModel` has only `IsExternal`.
- [x] T155 [A8] GREEN: add `src/Apps/VizArchitect.App.Desktop/ViewModels/BoxOwnership.cs`; replace `IsExternal` with `Ownership` in `MapBoxViewModel.cs` and every user (`WorldLevelViewModel.cs`, `Map/MapCanvas.cs`, tests).
  - Note: `MapBoxViewModel`'s item constructor takes a `BoxOwnership` (default `Owned`) in place of `isExternal`; code boxes map `CodeOwnership` to it.
- [x] T156 [P] [A8] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/OwnershipColorTests.cs`) `OtherBuildUnitsBox_IsDarkerLightBlue`, `PackageBox_IsGray`. Fails today: no darker fill.
- [x] T157 [A8] GREEN: add `OtherOwnedBoxFill` (`#CFDDF0`) to `Map/MapCanvas.cs` and fill by `Ownership`.
- [x] T158 [A8] REFACTOR: tidy T155–T157; run the app suites.

## Phase 11: A9 — See a build unit's last-generated time and marks (breakdown 1.3.1, 1.7, 5.6; flow `build-unit-status.md`)

**Goal:** build unit boxes show "Generated …" or "Never generated", a "code not found" badge with
the reason, and a "new" badge until the system closes.
**Test on its own:** level view models against DTO fields; badges in UI tests.

- [x] T159 [P] [A9] RED: unit (`CodeMapBuilderTests.cs`) `BuildUnitBox_CarriesLastGeneratedProblemAndNewMark`. Fails today: code boxes have no status.
- [x] T160 [A9] GREEN: fill `LastGeneratedAt`, `CodeProblem`, `IsMarkedNew` on build unit boxes in `CodeMapBuilder.cs` and `SystemMapper.cs`.
  - Note: Build unit boxes on any code level (the component's own, other components' at the edge, and other build units below a build unit) carry a `BuildUnitStatus`; `CodeMapMapper` already mapped it to the DTO.
- [x] T161 [P] [A9] RED: unit (`ComponentLevelViewModelTests.cs`) `Box_NeverGenerated_SaysSo`, `Box_Generated_ShowsLocalTime`, `Box_CodeProblem_IsCodeNotFound`, `Box_MarkedNew_IsMarkedNew`; same for build unit boxes in `CodeLevelViewModelTests.cs`. Fails today: no status on boxes.
- [x] T162 [A9] GREEN: add `StatusText`, `IsCodeNotFound`, `CodeProblem`, `IsMarkedNew` to `MapBoxViewModel.cs`; fill them in both levels; add `GeneratedFormat`, `NeverGenerated`, `CodeNotFound`, `New` to `MapText.cs`.
  - Note: The three facts are one `BoxStatus` record on `MapBoxViewModel` (with `StatusText`, `CodeProblem`, `IsCodeNotFound`, `IsMarkedNew` read from it). The test fake gained `MarkNew`.
- [x] T163 [P] [A9] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/BuildUnitStatusTests.cs`, new) `BuildUnitBox_ShowsNeverGenerated`, `BuildUnitBox_CodeNotFound_ShowsBadgeWithReason`, `BuildUnitBox_MarkedNew_ShowsNewBadge`. Fails today: nothing drawn.
- [x] T164 [A9] GREEN: draw the status line and badges (tooltip with the reason) in `Map/MapCanvas.cs`; expose `StatusTextOf` / `BadgesOf(boxKey)` for tests.
  - Note: Drawn in a new partial file `Map/MapCanvas.Status.cs`; badges are `ShownBadge` records, and the "code not found" badge's tooltip is the reason.
- [x] T165 [A9] REFACTOR: tidy T162–T164; run the app suites.

## Phase 12: A10 — See and fix a link that doesn't match the other build unit's code (breakdown 5.2, 5.2.1, 5.3.2; flow `mismatch-refresh.md`)

**Goal:** a link whose far end isn't in the other build unit shows a warning with that build
unit's last-generated time and a Refresh button that clears it.
**Test on its own:** builder with a missing far end; the Refresh command against
`FakeOpenSystem.GenerateCode`.

- [x] T166 [P] [A10] RED: unit (`CodeMapBuilderTests.cs`) `Mismatch_FarEndNotFound_LineHasMismatchAndStandInBox`, `Mismatch_NeverGenerated_HasNoTime`, `Mismatch_BuildUnitGone_CannotRefresh`. Fails today: no mismatch.
- [x] T167 [P] [A10] RED: unit (`CodeMapBuilderTests.cs`) `Mismatch_FarEndNowFound_IsGone`. **Guard test** once T166's GREEN is in: worked out on read, so a refreshed build unit clears it.
  - Note: Passed before T168 too: with no mismatch logic, no line was marked.
- [x] T168 [A10] GREEN: work out mismatches and stand-in boxes (named from the key) in `CodeMapBuilder.cs`; add `MismatchDto.cs` and `CodeLineDto.Mismatch`; map in `SystemMapper.cs`.
  - Note: A stand-in sits inside its build unit's box, or at the edge when the build unit is gone (named by its ID, can't be refreshed). Stand-ins are labeled `«type not found»` / `«member not found»` and named from the key without its prefix.
- [x] T169 [P] [A10] RED: unit (`CodeLevelViewModelTests.cs`) `SelectedMismatchedLine_RefreshGeneratesThatBuildUnit`, `LineMenu_Mismatched_HasRefresh`, `LineMenu_CannotRefresh_HasNone`. Fails today: lines carry no mismatch.
- [x] T170 [A10] GREEN: add `Mismatch` to `MapLineViewModel.cs`; add `RefreshMismatchedCommand` and the line menu item to `MapLevelViewModel.cs`; add `MismatchFormat`, `NeverGenerated` reuse and `Refresh` to `MapText.cs`.
  - Note: `MapLevelViewModel` also has `MismatchText` (the bar's warning, with `MismatchGoneFormat` for a build unit that's gone) and a `GenerateBuildUnit` hook the code and component levels fill in. Line menus are worked out from the selected line: Refresh only on a mismatch that can be refreshed, Remove only on hand-made lines.
- [x] T171 [P] [A10] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/MismatchTests.cs`, new) `SelectMismatchedLine_ShowsBarWithTime_RefreshGenerates`. Fails today: no bar.
- [x] T172 [A10] GREEN: add the warning bar (`x:Name` constants) to `Views/SystemMapView.axaml(.cs)`, shown for the selected line's `Mismatch`; draw the warning marker on the line in `Map/MapCanvas.Links.cs`.
  - Note: `ButtonRow_HasOnlyEditSystem` now counts only visible buttons, and `RightClickALine_Remove_RemovesIt` reads the menu header before clicking, since line menus are rebuilt on selection.
- [x] T173 [A10] REFACTOR: tidy T168–T172; run the Core unit and app suites.

## Phase 13: A11 — Show or hide platform libraries (breakdown 6.7; flow `platform-libraries.md`)

**Goal:** platform libraries are hidden until View → Show Platform Libraries is checked.
**Test on its own:** builder with a platform package; the toggle against `FakeOpenSystem`.

- [x] T174 [P] [A11] RED: unit (`CodeMapBuilderTests.cs`) `PlatformPackage_Hidden_LeavesOutItsBoxAndLines` and `PlatformPackage_Shown_Appears`. Fails today: `ShowsPlatformLibraries` is ignored.
- [x] T175 [A11] GREEN: filter `IsPlatform` packages and their links in `CodeMapBuilder.cs`.
  - Note: `CodeIndex.IsPlatform` tells platform packages apart; any link into or out of one is skipped unless the query asks for them, so its box never appears either.
- [x] T176 [P] [A11] RED: unit (`SystemMapViewModelTests.cs`) `ShowsPlatformLibraries_FalseByDefault_LevelsPassIt`; (`MainWindowViewModelTests.cs`) `ShowPlatformLibraries_TogglesIt`. Fails today: no such state.
- [x] T177 [A11] GREEN: add `ShowsPlatformLibraries` to `SystemMapViewModel.cs` (levels read it into every `CodeMapRequest` and reload on change) and `ShowPlatformLibrariesCommand` to `MainWindowViewModel.cs`.
  - Note: `ComponentLevelViewModel` takes the show-platform-libraries callback too; `MapLevelViewModel.Refresh()` reloads a level for this screen-state change.
- [x] T178 [P] [A11] RED: headless UI (`ViewMenuTests.cs`) `ShowPlatformLibraries_ShowsThePlatformBox`. Fails today: no menu item.
- [x] T179 [A11] GREEN: add the checkable View menu item to `Views/MainWindow.axaml(.cs)` with `WindowText.ShowPlatformLibraries`.
- [x] T180 [A11] REFACTOR: tidy T175–T179; run the suites touched.

## Phase 14: A12 — Refresh all code (breakdown 1.1.2; flow `refresh-all-code.md`)

**Goal:** Edit → Refresh All Code (Ctrl+R) and a button above the map generate or refresh every
build unit with an adapter and a code path, and set the system's last-refreshed time.
**Test on its own:** `CodeGeneration` with `FakeCodeAdapter`; the command against `FakeOpenSystem`.

- [x] T181 [P] [A12] RED: unit (`CodeGenerationTests.cs`) `RunAll_ReadsEveryBuildUnitWithAdapterAndPath`, `RunAll_SetsLastRefreshedAt`. Fails today: no Refresh All.
- [x] T182 [A12] GREEN: add the Refresh All path to `CodeGeneration.cs` and `LastRefreshedAt` to `GenerateCodeChange.cs` (writes `system.json`); add a `SetLastRefreshedAt` method to `SoftwareSystem.cs`.
  - Note: `GenerateCodeChange` takes an `isRefreshAll` flag (default false) and then sets `LastRefreshedAt` to the run's time. `CodeGeneration.Run` and `RunAll` share one private `RunFor`. Added `Run_DoesNotSetLastRefreshedAt`.
- [x] T183 [P] [A12] RED: unit (`OpenSystemApiTests.cs`) `RefreshAllCode_RunsAndRaisesChangedOnce`. Fails today: no `RefreshAllCode`.
- [x] T184 [A12] GREEN: add `RefreshAllCode` to `IOpenSystem.cs` and `OpenSystemApi.cs`; record it in `FakeOpenSystem.cs`.
- [x] T185 [P] [A12] RED: unit (`MainWindowViewModelTests.cs`) `RefreshAllCode_RunsAndShowsProblems`, `RefreshAllCode_NoSystemOpen_IsDisabled`. Fails today: no command.
- [x] T186 [A12] GREEN: add `RefreshAllCode` to `SystemMapViewModel.cs` and `RefreshAllCodeCommand` to `MainWindowViewModel.cs`.
  - Note: `SystemMapViewModel`'s `GenerateCode` and `RefreshAllCode` share a private `RunGeneration` (busy state and rule errors).
- [x] T187 [P] [A12] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/MainWindowTests.cs`) `EditMenu_RefreshAllCode_HasCtrlR_AndRuns`; (`MapNavigationTests.cs`) `RefreshAllCodeButton_Runs`. Fails today: no menu item or button.
- [x] T188 [A12] GREEN: add the Edit menu item and its shortcut to `Views/MainWindow.axaml(.cs)` (`WindowText.RefreshAllCode`) and the button to `Views/SystemMapView.axaml` (`MapText.RefreshAllCode`).
  - Note: `ButtonRow_HasOnlyEditSystem` became `ButtonRow_HasEditSystemAndRefreshAllCode`.
- [x] T189 [A12] REFACTOR: tidy T182–T188; run the suites touched.

## Phase 15: A13 — Offer to generate when a build unit is added or its code path is set (breakdown 1.1.3; flow `confirm-generate-on-add.md`)

**Goal:** after adding a build unit, or changing its code path, with an adapter and a code path,
the app asks "Generate its code now?"; Yes generates it, No does nothing.
**Test on its own:** `ComponentLevelViewModel` with `ScriptedDialogService` answers.

- [x] T190 [P] [A13] RED: unit (`ComponentLevelViewModelTests.cs`) `AddBuildUnit_WithAdapterAndPath_AsksThenGenerates`, `AddBuildUnit_Declined_DoesNotGenerate`, `AddBuildUnit_NoCodePath_DoesNotAsk`, `EditCode_PathChanged_Asks`, `EditCode_PathUnchanged_DoesNotAsk`. Fails today: nothing asks.
- [x] T191 [A13] GREEN: after the add, edit and Edit Code dialogs' OK in `ComponentLevelViewModel.cs`, call `Dialogs.Confirm(DialogText.GenerateNowTitle, DialogText.GenerateNowQuestion, DialogText.Generate)` when it applies, then the generate callback; add the three texts to `DialogText.cs`.
  - Note: The add, edit and Edit Code commands share one `OfferToGenerate`. It asks only when the build unit has an adapter and a code path different from before. `RightClickEmptySpace_AddBuildUnit_PutsTheBoxWhereYouClicked` now answers the new question with No.
- [x] T192 [P] [A13] RED: headless UI (`BuildUnitTests.cs`) `AddBuildUnit_ConfirmGenerate_Yes_Generates`. Fails today: no question.
  - Note: Passed when first run, since T191 was in and `AvaloniaDialogService.Confirm` already worked.
- [x] T193 [A13] GREEN: make sure the confirm path runs in the real window (`AvaloniaDialogService.Confirm` already exists; fix anything the test shows).
  - Note: Nothing to fix: the test passed in the real windows.
- [x] T194 [A13] REFACTOR: tidy T191–T193; run the app suites.

## Phase 16: Polish

- [x] T195 [P] Run `/mich-docs-init-module-architecture "VizArchitect.CodePort" src/Core/VizArchitect.CodePort` and `/mich-docs-init-module-architecture "VizArchitect.CodePort.Net" src/Adapters/VizArchitect.CodePort.Net`.
  - Note: Wrote `docs/architecture/modules/VizArchitect.CodePort.md` and `VizArchitect.CodePort.Net.md`, and listed both in `modules/README.md` and `services.md`. No `docs/architecture/open-questions.md` exists, so no open questions were recorded there.
- [x] T196 [P] Apply the rest of [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/services.md`, `service-level-diagram.md`, `external-dependencies.md`, `modules/VizArchitect.Core.md`, `modules/VizArchitect.Core.Api.md`, `modules/VizArchitect.Domain.Common.md`, and `components/vizarchitect-app-desktop/` (`conventions.md`, `components.md`, `component-diagram.md`, `README.md`).
  - Note: Applied as planned, except that the .NET SDK is described as found by `MSBuildWorkspace` rather than `MSBuildLocator` (see T002).
- [x] T197 [P] Run `/mich-docs-init-domain-concept` for Language Adapter (`Adapters`), Namespace, Code Folder, Code File, Type, Member (`Map/Code`) and External Package (`Map`), then apply the request's **Domain changes** to `docs/domain/map/build-unit.md`, `integration/integration.md`, `integration/integration-pattern.md`, `integration/source-integration-point.md`, `integration/target-integration-point.md`, `map/actual-state.md`, `map/component.md`, `map/system.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl`.
  - Note: Added `docs/domain/adapters/language-adapter.md`, `map/code/namespace.md`, `code-folder.md`, `code-file.md`, `type.md`, `member.md` and `map/external-package.md`; applied every Redefines change; updated `README.md` and `ontology.ttl` (7 classes, 31 arrows). There's no `docs/architecture/open-questions.md`, so two places where the product notes differ from the code went into the docs' Watch out notes: an External Package keeps its touched types, and adapter features planned in the notes aren't built.
- [x] T198 Remove anything left unused (search the repo for `IsExternal`, the old `AddBuildUnit` / `EditBuildUnit` signatures and `CanOpenBuildUnit => false`), and check the working tree for stray files.
  - Note: No `IsExternal` or `CanOpenBuildUnit` left. Made `Visibility.IsPublicAllTheWayOut` and `CodeIndex.ParentOf` private, since only their own classes use them. No stray files.
- [x] T199 Run `dotnet test VizArchitect.sln`; every suite passes.
  - Note: Core unit 353, Core integration 43, app unit 230, headless UI 103, adapter integration 16: all pass.
- [x] T200 Hand check in the app with the `run` skill: set a code location on a real multi-project C# repo, add one build unit with C#, accept the generate question, check the new marks and added build units, drill down, expand, switch grouping, show platform libraries, refresh another build unit to clear a mismatch, save, reopen without reading code.
  - Note: Run 2026-11-29 on this repo, with the real `MainWindow`, Core, C# adapter and files, driven off-screen (Avalonia headless with Skia, screenshots captured) so no window opened on the desktop. Picked C# (preselected), set the code path to `src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj` and accepted the generate question. The busy overlay showed. The run added and generated its 5 project references in the same component, each marked new, plus 20 packages (8 of them platform libraries) and 12 "source reference" links. Drilling down to `ViewModels` (crumbs World › VizArchitect › App › Desktop app › VizArchitect › App › Desktop › ViewModels) showed 138 boxes and 551 rolled-up lines. Expanding `SystemMapViewModel` showed 16 members. Folder grouping went back up to the build unit and showed its folders and files. Show Platform Libraries took the build unit level from 11 to 16 boxes. Save wrote 6 code files and 20 package files; reopening read no code and kept the generated contents. **Finding:** on real code a build unit's level is hard to read. The other build units and packages show as large expanded boxes of touched nodes, and Fit to View can't zoom out far enough (minimum zoom 0.25) to show them all. The component level reads fine. This needs a design decision (for example, showing other build units and packages closed until expanded).
- [x] T201 Measure generation time on that repo (first generate and a refresh) and write the numbers in this file under T200, for the speed target the request leaves open (G2).
  - Note: Speed on this repo (6 C# projects, this machine, warm NuGet cache): first generate of the desktop app with its 5 chained projects 12.8 s; refreshing one build unit (VizArchitect.Core) 2.3 s; reopening the saved system 0.49 s, with no code read.

## Dependencies

```mermaid
flowchart LR
  S[Setup] --> F[Foundational]
  F --> A1[A1 Pick adapter]
  A1 --> A2[A2 Generate]
  A2 --> A3[A3 Save and open]
  A2 --> A4[A4 Drill down]
  A4 --> A5[A5 Code links]
  A5 --> A6[A6 Expand]
  A4 --> A7[A7 Grouping]
  A5 --> A8[A8 Colors]
  A2 --> A9[A9 Status and marks]
  A5 --> A10[A10 Mismatch]
  A5 --> A11[A11 Platform libraries]
  A2 --> A12[A12 Refresh all]
  A2 --> A13[A13 Confirm on add]
  A3 --> P[Polish]
  A6 --> P
  A7 --> P
  A8 --> P
  A9 --> P
  A10 --> P
  A11 --> P
  A12 --> P
  A13 --> P
```

- A2 needs A1's adapter ID on the build unit to pick an adapter.
- A3 saves what A2 makes; ship them together.
- A5's roll-up and edge boxes need A4's builder and code level; A6, A8, A10 and A11 all work on A5's
  lines and other build units' boxes.
- A9's code-level badges use A4's code boxes; its component-level part could start right after A2.

## Parallel examples

| Action | Can run together |
|---|---|
| Setup | T005, T006 |
| Foundational | T008, T011, T014; then T017, T018, T019 |
| A1 | T021, T023, T025, T027, T029; then T032, T034 |
| A2 | adapter RED tasks T038–T051 in turn alongside Core T056–T074; T081, T083, T085, T087 |
| A3 | T090, T091, T093, T095 |
| A4 | T098, T100, T103; T106, T108; T111 |
| A5 | T114, T116, T119; T121, T123; T126 |
| A6 | T129; T132, T134; T137 |
| A7 | T140, T142, T144; T147, T149 |
| A8 | T152, T154, T156 |
| A9 | T159, T161, T163 |
| A10 | T166, T167, T169, T171 |
| A11 | T174, T176, T178 |
| A12 | T181, T183, T185, T187 |
| A13 | T190, T192 |
| Polish | T195, T196, T197 |

Across actions: the adapter half of A2 (T037–T055) and the Core half (T056–T079) can be built by
different people at once. After A5, A6, A8, A10 and A11 can run alongside each other; A9, A12 and
A13 can run alongside A4 onward.

## Implementation strategy

1. **First increment: Setup, Foundational, A1, A2, A3.** A build unit with C# picked can be
   generated, its code (and every project it uses) read and saved, and reopened. Nothing new is
   drawn yet beyond the menu item, busy overlay and problems message, but the data is real and
   tested end to end. Don't ship A2 without A3: generated code would be lost on save.
2. **A4 then A5.** Drill into the code and see the links: the core of the feature.
3. **A6, A8, A10, A11** in any order: expand, colors, mismatch, platform libraries.
4. **A7, A9, A12, A13** in any order: grouping toggle, status badges, Refresh All, the confirm
   question.
5. **Polish** last: docs, domain docs, cleanup, full suite, a hand check on a real repo, and the
   speed measurement.

## Report

- **Total tasks:** 201.
- **Per action:** Setup 7, Foundational 13, A1 16, A2 53, A3 8, A4 16, A5 15, A6 11, A7 12, A8 7,
  A9 7, A10 8, A11 7, A12 9, A13 5, Polish 7.
- **Parallel opportunities:** most RED tasks in each action (table above); the adapter and Core
  halves of A2; A6/A8/A10/A11 after A5; A9/A12/A13 alongside A4 onward.
- **How each action is tested on its own:** the "Test on its own" line in each phase.
- **Suggested first increment:** Setup + Foundational + A1 + A2 + A3.
- **Suites with a missing or `TBD` When to use:** none. But no suite's When to use covers the new
  adapter project (`VizArchitect.CodePort.Net`) yet; T005 extends the integration suite's, as the
  design's doc changes say, before the adapter's tests are written.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking (planning, 2026-11-28):**
- C1: the 13 flows map to A1–A13; request 7 (external systems) has no flow, as it's out of scope.
- C2: added T019 for the shared Api reference types, T018 for `FakeCodeAdapter`, T105 for scripting
  `CodeMapFor` in `FakeOpenSystem`, T182 for `LastRefreshedAt` (used in `refresh-all-code.md`),
  T094 for the build unit and component changes that move or delete code files, and T201 for the
  open speed target (non-functional "speed to be measured").
- C3: the integration suite doc update (T005) traces to the design's doc changes; the sample
  projects (T037) to D2's "read real projects" tests.
- C4: marked T091 (version 4 folders still open) and T167 (mismatch clears on read) as guard tests;
  marked the `SourcePointsOn` part of T119 as a guard test.
- C5: gave A3 no headless UI test, since saving changes no menu, dialog or map; gave A7 an
  integration test for the grouping in `system.json` (T142).

**Re-checked after implementing (2026-11-29):**
- C2: the build added small supporting types the tasks didn't name (for example `GenerationRun`,
  `ReadMapping`, `RunPackages`, `PackageMerge`, `CodeFileRefs`, `ForeignCode`, `LineTally`,
  `CodeMapMapper`, `NestedBoxLayout`, `BoxStatus`, `ShownBadge`,
  `MapCanvas.Status.cs`); each is noted under the task that added it.
- C3: every test added beyond the planned ones (noted under its task) covers the same task's design.
- C4: T152, T095 and T192 passed when first run, because an earlier task (T117, T068, T191) had
  already built that behavior; each is noted and kept as coverage. T077's tests were written just
  after T078's code, as noted. Every GREEN task was followed by a refactor pass.
- C5: unchanged; every new behavior has tests in the suites its When to use calls for.

## Dependencies

```mermaid
flowchart LR
  S[Setup] --> F[Foundational]
  F --> A1[A1 Pick adapter]
  A1 --> A2[A2 Generate]
  A2 --> A3[A3 Save and open]
  A2 --> A4[A4 Drill down]
  A4 --> A5[A5 Code links]
  A5 --> A6[A6 Expand]
  A4 --> A7[A7 Grouping]
  A5 --> A8[A8 Colors]
  A2 --> A9[A9 Status and marks]
  A5 --> A10[A10 Mismatch]
  A5 --> A11[A11 Platform libraries]
  A2 --> A12[A12 Refresh all]
  A2 --> A13[A13 Confirm on add]
  A3 --> P[Polish]
  A6 --> P
  A7 --> P
  A8 --> P
  A9 --> P
  A10 --> P
  A11 --> P
  A12 --> P
  A13 --> P
```

- A2 needs A1's adapter ID on the build unit to pick an adapter.
- A3 saves what A2 makes; ship them together.
- A5's roll-up and edge boxes need A4's builder and code level; A6, A8, A10 and A11 all work on A5's
  lines and other build units' boxes.
- A9's code-level badges use A4's code boxes; its component-level part could start right after A2.

## Parallel examples

| Action | Can run together |
|---|---|
| Setup | T005, T006 |
| Foundational | T008, T011, T014; then T017, T018, T019 |
| A1 | T021, T023, T025, T027, T029; then T032, T034 |
| A2 | adapter RED tasks T038–T051 in turn alongside Core T056–T074; T081, T083, T085, T087 |
| A3 | T090, T091, T093, T095 |
| A4 | T098, T100, T103; T106, T108; T111 |
| A5 | T114, T116, T119; T121, T123; T126 |
| A6 | T129; T132, T134; T137 |
| A7 | T140, T142, T144; T147, T149 |
| A8 | T152, T154, T156 |
| A9 | T159, T161, T163 |
| A10 | T166, T167, T169, T171 |
| A11 | T174, T176, T178 |
| A12 | T181, T183, T185, T187 |
| A13 | T190, T192 |
| Polish | T195, T196, T197 |

Across actions: the adapter half of A2 (T037–T055) and the Core half (T056–T079) can be built by
different people at once. After A5, A6, A8, A10 and A11 can run alongside each other; A9, A12 and
A13 can run alongside A4 onward.

## Implementation strategy

1. **First increment: Setup, Foundational, A1, A2, A3.** A build unit with C# picked can be
   generated, its code (and every project it uses) read and saved, and reopened. Nothing new is
   drawn yet beyond the menu item, busy overlay and problems message, but the data is real and
   tested end to end. Don't ship A2 without A3: generated code would be lost on save.
2. **A4 then A5.** Drill into the code and see the links: the core of the feature.
3. **A6, A8, A10, A11** in any order: expand, colors, mismatch, platform libraries.
4. **A7, A9, A12, A13** in any order: grouping toggle, status badges, Refresh All, the confirm
   question.
5. **Polish** last: docs, domain docs, cleanup, full suite, a hand check on a real repo, and the
   speed measurement.

## Report

- **Total tasks:** 201.
- **Per action:** Setup 7, Foundational 13, A1 16, A2 53, A3 8, A4 16, A5 15, A6 11, A7 12, A8 7,
  A9 7, A10 8, A11 7, A12 9, A13 5, Polish 7.
- **Parallel opportunities:** most RED tasks in each action (table above); the adapter and Core
  halves of A2; A6/A8/A10/A11 after A5; A9/A12/A13 alongside A4 onward.
- **How each action is tested on its own:** the "Test on its own" line in each phase.
- **Suggested first increment:** Setup + Foundational + A1 + A2 + A3.
- **Suites with a missing or `TBD` When to use:** none. But no suite's When to use covers the new
  adapter project (`VizArchitect.CodePort.Net`) yet; T005 extends the integration suite's, as the
  design's doc changes say, before the adapter's tests are written.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking:**
- C1: the 13 flows map to A1–A13; request 7 (external systems) has no flow, as it's out of scope.
- C2: added T019 for the shared Api reference types, T018 for `FakeCodeAdapter`, T105 for scripting
  `CodeMapFor` in `FakeOpenSystem`, T182 for `LastRefreshedAt` (used in `refresh-all-code.md`),
  T094 for the build unit and component changes that move or delete code files, and T201 for the
  open speed target (non-functional "speed to be measured").
- C3: the integration suite doc update (T005) traces to the design's doc changes; the sample
  projects (T037) to D2's "read real projects" tests.
- C4: marked T091 (version 4 folders still open) and T167 (mismatch clears on read) as guard tests;
  marked the `SourcePointsOn` part of T119 as a guard test.
- C5: gave A3 no headless UI test, since saving changes no menu, dialog or map; gave A7 an
  integration test for `codeGrouping` in `system.json` (T142), since it's a Storage change.
