# Tasks: Let each pattern name the pattern its links roll up into

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (D1:
two plain settings, amended — `Origin` `Explicit` / `RollUpOnly`, `NeedsCodeEnd`).

**Test commands** (run from the repository root):

| What | Command |
|---|---|
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| App unit tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| Headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| One class / one test | add `--filter "FullyQualifiedName~<Class>[.<Test>]"` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites used (from each suite's **When to use**): **unit** for every Core, Domain.Common and view
model change; **headless UI** for each action that changes what the map shows or a menu / dialog.
**Integration**: none — nothing that reads or writes files changes (patterns and lines are never
saved).

Before every GREEN or REFACTOR task that touches code, follow `mich-write-code` (load the
conventions).

## Phase 1: Setup

- [x] T001 Run the full suite (`dotnet test VizArchitect.sln`) and note any test already failing, so later failures can be told apart.

## Phase 2: Foundational (blocks every action)

Goal: the new item kinds, `PatternOrigin`, and the three new pattern settings exist, with every
built-in pattern set to today's behavior (`Explicit`, no code end, no roll-up).

- [x] T002 RED (unit): in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemCodeTests.cs` add `ItemKindOf_NamespaceFolderAndFile_AreTheirOwnKinds` (theory: `CodeNodeKind.Namespace` → `ItemKind.Namespace`, `Folder` → `CodeFolder`, `File` → `CodeFile`; `Type` → `Type`, `Member` → `Member`). Fails today: the new `ItemKind` values don't exist (compile error), and `ItemKindOf` maps namespaces, folders and files to `Type`.
- [x] T003 RED (unit): in `tests/Core/VizArchitect.Core.Tests/Systems/Integrations/IntegrationCatalogTests.cs` add `BuiltIn_ExistingPatterns_AreExplicit_AndNeedNoCodeEnd` (package reference, calls out to, calls, inherits, implements: `Origin == PatternOrigin.Explicit`, `NeedsCodeEnd == false`). Fails today: `PatternOrigin`, `Origin` and `NeedsCodeEnd` don't exist.
- [x] T004 GREEN: add `Namespace`, `CodeFolder`, `CodeFile`, `ExternalPackage` to `src/Core/VizArchitect.Domain.Common/ItemKind.cs` (doc comment each); add `src/Core/VizArchitect.Domain.Common/PatternOrigin.cs` (`Explicit`, `RollUpOnly`, doc comments); map the new node kinds in `SoftwareSystem.ItemKindOf` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Code.cs`); give every `KindText(ItemKind)` / switch over `ItemKind` (search `src/` for `ItemKind.` switches) a case for the new values.
- [x] T005 GREEN: add `Origin: PatternOrigin`, `NeedsCodeEnd: bool` and `RollsUpInto: ItemId?` to `src/Core/VizArchitect.Core/Systems/Integrations/IntegrationPattern.cs` (constructor parameters with doc comments); pass `PatternOrigin.Explicit`, `false`, `null` for every pattern in `IntegrationCatalog.MakeBuiltIn` (`src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs`), threading them through `AddCodePattern`.
  - Note: the setting is `DoesNeedCodeEnd` in code (the code style asks booleans to start with is/has/does…); the design's `NeedsCodeEnd` means the same thing.
- [x] T006 REFACTOR: tidy `AddCodePattern` / `CodePatternShape` in `IntegrationCatalog.cs` so the new settings read clearly (no long parameter lists without names; the code style's explicit-over-clever rule). Run the Core unit tests.

## Phase 3: A1 — Patterns say what their links roll up into (flow: `pattern-roll-up-setting.md`)

Goal: calls, inherits and implements roll up into references; references into package reference;
the others into nothing; the catalog refuses a bad chain. Testable alone through
`IntegrationCatalogTests` (needs A2's "references" for the chain target, so A2's T013 pattern add
comes first inside this phase's GREEN — see dependencies).

- [x] T007 [A1] RED (unit): in `IntegrationCatalogTests.cs` add `BuiltIn_RollsUpInto_CallsInheritsImplementsIntoReferences_ReferencesIntoPackageReference_OthersNone`. Fails today: `RollsUpInto` is null on every pattern and there's no "references".
- [x] T008 [A1] RED (unit): in `IntegrationCatalogTests.cs` add `New_RollUpChainThatLoops_Throws` and `New_RollUpIntoAMissingPattern_Throws` and `New_RollUpIntoItself_Throws`, each building an `IntegrationCatalog` from hand-made patterns (make the constructor reachable from tests: `internal` + `InternalsVisibleTo`, as `LineTally` is, or public if the module doc allows). Fail today: the constructor checks nothing.
  - Note: the catalog constructor was made public (documented) so tests can build one; user-defined patterns will need it too. Core has no `InternalsVisibleTo`.
- [x] T009 [A1] GREEN: in `IntegrationCatalog.MakeBuiltIn` set `RollsUpInto` (calls, inherits, implements → `ReferencesId`; references → `PackageReferenceId`); in the constructor, check every `RollsUpInto` names a pattern in the catalog, isn't the pattern itself, and that following the chain never repeats a pattern; throw `InvalidOperationException` with a plain message if not. (Depends on T013.)
- [x] T010 [A1] REFACTOR: pull the chain check into one well-named private method; run the Core unit tests.

## Phase 4: A2 — The "references" pattern and its rules (flow: `references-pattern.md`)

Goal: "references" exists, pairs "referrer" → "referenced" on every code-level item, build unit and
external package, is `RollUpOnly` and `NeedsCodeEnd`; roll-up-only links are refused; its points
are never offered for drawing. Testable alone through catalog and `SoftwareSystem` unit tests.

- [x] T011 [A2] RED (unit): in `IntegrationCatalogTests.cs` add `BuiltIn_References_PairsReferrerToReferenced_IsRollUpOnly_NeedsCodeEnd_DoesNotBlockLoops`, and a theory `BuiltIn_ReferrerAndReferenced_AreOnEveryCodeItemBuildUnitAndPackage` over `Namespace, CodeFolder, CodeFile, Type, Member, BuildUnit, ExternalPackage`. Fail today: no such pattern or points.
- [x] T012 [A2] RED (unit): in `IntegrationCatalogTests.cs` add `SourcePointsOn_Namespace_IsEmpty` (fails today: `ItemKind.Namespace` doesn't exist before T004; after T004 it's a **guard test**). The existing `BuiltIn_SourcePointsOnBuildUnits_ArePackageManagerAndSourceReference` is the **guard test** that T013 breaks (it adds "referrer" on build units) and T014 must make green again.
- [x] T013 [A2] GREEN: in `IntegrationCatalog.cs` add `ReferencesId`, `ReferrerId`, `ReferencedId` and names as constants (no magic strings); add `AddReferences` (points on the seven kinds, `IntegrationIcon.Arrow`, automatic; pattern `RollUpOnly`, `NeedsCodeEnd: true`, does not block loops, `ArrowHeadStyle.Open`), called last in `MakeBuiltIn`.
- [x] T014 [A2] GREEN: `IntegrationCatalog.SourcePointsOn(kind)` keeps only points that start a pair of at least one `Explicit` pattern.
- [x] T015 [A2] RED (unit): in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemIntegrationTests.cs` add `AddIntegration_RollUpOnlyPattern_ThrowsRollUpOnly` (build unit → build unit, "referrer" → "referenced", "references"). Fails today: nothing refuses it (both ends are build units, the points sit on build units after T013).
- [x] T016 [A2] RED (unit): in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemCodeTests.cs` add `SetBuildUnitCode_LinkWithRollUpOnlyPattern_Throws` (type → type "references" link). Fails today: `RequireCodeLinkFits` checks only points and pair.
- [x] T017 [A2] GREEN: add `RollUpOnlyReason` (const, user-facing wording, e.g. "\"{0}\" lines only appear when links roll up; they can't be made.") to `SoftwareSystem`; refuse `RollUpOnly` patterns in `RequireLinkIsAllowed` (`SoftwareSystem.Integrations.cs`) and `RequireCodeLinkFits` (`SoftwareSystem.Code.cs`).
- [x] T018 [A2] RED (unit): in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs` add `IntegrationPatterns_IncludesReferences` (so View → Line Labels lists it). **Guard test** once T013 is in; write it before T013 so it fails first.
  - Note: covered by updating the existing `IntegrationPatterns_ListsTheBuiltInCatalogsPatterns` to expect "references", which failed after T013 for that reason, instead of adding a duplicate test.
- [x] T019 [A2] REFACTOR: share the "refuse roll-up-only" check between the two call sites if it's duplicated; run the Core unit tests.

## Phase 5: A3 — A hidden link picks the line it rolls up into (flow: `rolled-up-line.md`; also request 5)

Goal: rolled-up lines take the first pattern in the chain that can join the shown boxes
("references" between code boxes or code ↔ build unit/package, "package reference" between build
units/packages), labeled with a count; the plain line remains only when nothing fits. Testable
alone through catalog and `CodeMapBuilder` unit tests, and a code-level headless UI test.

- [x] T020 [A3] RED (unit): in `IntegrationCatalogTests.cs` add theory `RollUpFor_Calls_PicksTheFirstPatternThatJoinsTheBoxes` with rows: (Type, Type) → references; (Namespace, CodeFile) → references; (Namespace, BuildUnit) → references; (BuildUnit, Namespace) → references; (BuildUnit, BuildUnit) → package reference; (BuildUnit, ExternalPackage) → package reference; (ExternalPackage, ExternalPackage) → package reference only if a pair fits, else null — assert what the points give. Also `RollUpFor_PatternWithNoRollUp_IsNull` (package reference). Fails today: no `RollUpFor`.
  - Note: the design missed that "package reference" can't join a build unit to an external package (its points were on build units only), so a roll-up into a NuGet package would have been a plain line, against request 3.2. Fixed by putting the "package" target point on external packages too (`AddPackageReference`), tested by `BuiltIn_PackageTargetPoint_IsOnBuildUnitsAndExternalPackages_AndSourceCodeOnlyOnBuildUnits`. The Target Integration Point and External Package domain docs get this in T067.
- [x] T021 [A3] RED (unit): in `IntegrationCatalogTests.cs` add `CanJoin_References_TwoBuildUnits_IsFalse` and `CanJoin_References_TypeAndBuildUnit_IsTrue`. Fails today: no `CanJoin`.
- [x] T022 [A3] GREEN: add `CanJoin(pattern, fromKind, toKind)` (a pair whose source point `IsAllowedOn(fromKind)` and target point `IsAllowedOn(toKind)`; with `NeedsCodeEnd`, one kind is code-level) and `RollUpFor(patternId, fromKind, toKind)` (climb `RollsUpInto`, return the first that `CanJoin`, else null) to `IntegrationCatalog.cs`. Keep "is code-level" as one private helper over `Namespace, CodeFolder, CodeFile, Type, Member`.
- [x] T023 [A3] RED (unit): in `tests/Core/VizArchitect.Core.Tests/CodeMaps/CodeMapBuilderTests.cs` rewrite `Lines_EndsInsideClosedBoxes_OfEveryPattern_RollUpIntoOneLineWithNoPattern` as `Lines_EndsInsideClosedTypes_OfEveryPattern_RollUpIntoOneReferencesLine` (PatternId = references, `IsRollUp` true, Count = all links). Fails today: PatternId is null and `IsRollUp` doesn't exist.
- [x] T024 [A3] RED (unit): in `CodeMapBuilderTests.cs` rewrite `ComponentScope_ShowsBuildUnitsPackagesAndRolledUpLines` so the build unit → build unit and build unit → package roll-ups have PatternId = package reference; add `ComponentScope_ExpandedBuildUnitNamespaceToClosedBuildUnit_IsAReferencesLine`; add `BoxScope_ClosedNamespaceToEdgeBuildUnit_IsAReferencesLine`. Fail today: rolled-up lines have no pattern.
- [x] T025 [A3] RED (unit): in `CodeMapBuilderTests.cs` add `Lines_DirectLineBetweenOwnNodes_IsNotARollUp` (IsRollUp false, pattern calls) — **guard test** for the unchanged direct lines once `IsRollUp` exists; fails today only to compile.
- [x] T026 [A3] GREEN: in `src/Core/VizArchitect.Core/CodeMaps/CodeMapLine.cs` add `IsRollUp: bool` (doc: has links rolled up from inside closed boxes); in `LineTally.cs` key lines by (From, To, PatternId, IsRollUp) and pass `IsRollUp` through `Add`/`ToLine`; in `CodeMapBuilder.cs` add `KindOf(CodeBoxKey)` (owner box → `BuildUnit`/`ExternalPackage`; node box → `ItemKindOf(node.Kind)`; stand-in → `Type`/`Member` from the link end) and make `PatternOfLineFor` return `IntegrationCatalog.BuiltIn.RollUpFor(link.PatternId, KindOf(from), KindOf(to))?.Id` for rolled-up links. Update the `CodeMapBuilder` and `CodeMapLine` doc comments.
- [x] T027 [A3] REFACTOR: keep `AddLines` short (extract the "which line" choice into one method returning pattern + isRollUp); run the Core unit tests.
- [x] T028 [A3] RED (unit): in `OpenSystemApiTests.cs` add `CodeMapFor_RolledUpLine_HasItsPatternNameAndIsRollUp`. Fails today: `CodeLineDto.IsRollUp` doesn't exist and `PatternName` is null.
- [x] T029 [A3] GREEN: in `src/Core/VizArchitect.Core.Api/CodeLineDto.cs` add `IsRollUp: bool` (doc; `PatternName` doc: null only for the plain line); in `src/Core/VizArchitect.Core/ApiAdapters/CodeMapMapper.cs` set `PatternName` from the line's pattern whenever there is one, and `IsRollUp` from the line.
- [x] T030 [A3] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs` add `Reload_RolledUpReferencesLine_IsLabeledAndIsARollUp` (Label "references", Count, `IsRollUp`). Fails today: `LineFor` sets `IsRollUp` from `PatternName is null`.
- [x] T031 [A3] RED (headless UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/CodeLinkTests.cs` replace `CodeLevel_RolledUpLine_HasNoLabelAndAnOpenArrowHead` with `CodeLevel_RolledUpReferencesLine_ShowsLabelAndCount_WithAnOpenArrowHead`, and add `CodeLevel_PlainRolledUpLine_HasNoLabel` (DTO with null `PatternName`, `IsRollUp` true). Fails today: `IsLabelShown` is false for every roll-up.
- [x] T032 [A3] GREEN: in `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs` `LineFor(CodeLineDto)` takes `IsRollUp` from the DTO; in `MapLineViewModel.cs` update the `IsRollUp` doc (has rolled-up links; may still have a label); in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs` show the label when `Label` isn't empty and isn't hidden (`DrawnLine` count text unchanged).
- [x] T033 [A3] REFACTOR: check `IsSameLineAs` still tells a rolled-up line from a direct one of the same pattern (add `IsRollUp` to it if not); run the App unit and headless UI tests.

## Phase 6: A4 — Rolled-up "package reference" lines meet saved links (flow: `saved-links-merge.md`)

Goal: on a component's level, saved links come from Core and share their line with rolled-up
"package reference" links (copied onto both pairs' lines); a roll-up with no saved link between two
build units is marked missing-reference and warned. Testable alone through `CodeMapBuilder` and
component-level view model tests, and a headless UI test.

- [x] T034 [A4] RED (unit): in `CodeMapBuilderTests.cs` add `ComponentScope_SavedLinkAndRollUpBetweenTheSameBuildUnits_AreOneLine` (one line, `SavedLink` set, PatternId package reference, Count = rolled-up count, `IsRollUp` true). Fails today: saved links aren't on the code map.
- [x] T035 [A4] RED (unit): in `CodeMapBuilderTests.cs` add `ComponentScope_TwoSavedLinksBetweenTheSameBuildUnits_EachGetsTheRollUp` (package manager → package and source reference → source code; two lines, same Count each). Fails today: as T034.
- [x] T036 [A4] RED (unit): in `CodeMapBuilderTests.cs` add `ComponentScope_SavedLinkWithNoCodeLinks_IsItsOwnLine` (Count 1, `IsRollUp` false, `SavedLink` set) and `ComponentScope_SavedLinkToAnotherComponentsBuildUnit_EndsAtItsEdgeBox`. Fail today: as T034.
- [x] T037 [A4] RED (unit): in `CodeMapBuilderTests.cs` add `ComponentScope_RollUpBetweenBuildUnitsWithNoSavedLink_IsMissingReference` and `ComponentScope_RollUpIntoAPackage_IsNotMissingReference`. Fail today: no `IsMissingReference`.
- [x] T038 [A4] GREEN: in `CodeMapLine.cs` add `SavedLink: Integration?` and `IsMissingReference: bool`; in `LineTally.cs` add `AddSaved(from, to, link)` and make `All()` copy each rolled-up line's counts and breakdown onto every saved line with the same From, To and pattern, mark a rolled-up "package reference" line between two build-unit boxes with no saved line as missing-reference, and keep saved lines with nothing rolled up as Count 1; in `CodeMapBuilder.BuildComponentLevel` add `AddSavedLinks` for every `system.Integrations` link whose source is a build unit of the component (far build unit in another component placed like `PlaceOffComponentLevel`, so it gets its edge box).
- [x] T039 [A4] REFACTOR: keep `LineTally.All()` short (split the merge and the missing-reference mark into named methods); update `LineTally` doc comment; run the Core unit tests.
- [x] T040 [A4] RED (unit): in `OpenSystemApiTests.cs` add `CodeMapFor_Component_SavedLineCarriesItsLink_AndMissingReferenceIsMapped`. Fails today: `CodeLineDto.Link` / `IsMissingReference` don't exist.
- [x] T041 [A4] GREEN: in `CodeLineDto.cs` add `Link: IntegrationRef?` and `IsMissingReference: bool` (doc comments); map them in `CodeMapMapper.ToDto(CodeMapLine)` (link via the existing `SystemMapper` integration-ref mapping).
- [x] T042 [A4] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs` rewrite `Reload_MakesALinePerLinkInTheComponent` as `Reload_TakesEveryLineFromTheCodeMap` (fake `ScriptCodeMap` gives one line with a `Link`; the view model shows it once with that `Link`, label "package reference", no extra line from `Current.Integrations`). Fails today: the view model also adds a line per saved link, so there are two.
- [x] T043 [A4] RED (unit): in `ComponentLevelViewModelTests.cs` add `SelectedMissingReferenceLine_ShowsTheMissingReferenceText` (`MismatchText` names both build units). Fails today: no `IsMissingReference` on the line.
- [x] T044 [A4] GREEN: in `ComponentLevelViewModel.cs` `Reload` uses `codeMap.Lines` only and `LinesInThisComponent()` is removed; in `MapLevelViewModel.LineFor(CodeLineDto)` pass `Link` and `IsMissingReference`; add `IsMissingReference` to `MapLineViewModel.cs`; `MapLevelViewModel.MismatchText` returns `MapText.MissingReferenceFormat` (new const in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`, e.g. "The code of \"{0}\" uses \"{1}\", but no package reference joins them.") for a missing-reference line.
- [x] T045 [A4] REFACTOR: remove what `LinesInThisComponent` left unused in `ComponentLevelViewModel.cs` (`LineFor(IntegrationDto)` stays only if the system / world levels still use it); update other component-level tests that set `StartWithIntegrations` to expect lines only from the scripted code map; run the App unit tests.
  - Note: instead of changing each test, `FakeOpenSystem.CodeMapFor` now answers an unscripted component scope with one line per saved build-unit link, as Core does, so the existing linking and removal tests keep testing what they did. `Reload_ShowsPackagesAndCodeLines` was updated to expect lines only from the scripted map. `LineFor(IntegrationDto)` stays: the world level uses it.
- [x] T046 [A4] RED (headless UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/MismatchTests.cs` add `SelectMissingReferenceLine_ShowsBarWithoutRefresh_AndAMarker` (component level from a scripted `CodeMapDto` with an `IsMissingReference` line: the marker is drawn, the bar shows the text, `MismatchRefreshButton` isn't visible). Fails today: no marker or bar for it.
- [x] T047 [A4] RED (headless UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/LinkTests.cs` add `ComponentLevel_SavedLinkAndRollUp_DrawOneLabeledLineWithACount`. Fails today: two lines (saved + plain).
  - Note: written after T044 had already removed the app-side saved-link line, so it passed on first run; it stands as a **guard test** for the one-line drawing.
- [x] T048 [A4] GREEN: in `MapCanvas.Links.cs` draw the warning marker when `Mismatch` is set or `IsMissingReference`; in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml` bind `MismatchRefreshButton.IsVisible` to the selected line having a mismatch (a `MapLevelViewModel` bool such as `CanRefreshMismatch`, not logic in the view).
  - Note: the marker rule is `MapLineViewModel.HasWarning` (mismatch or missing reference); the Refresh button binds to `MapLevelViewModel.IsMismatchRefreshShown`.
- [x] T049 [A4] REFACTOR: run the headless UI tests; tidy any duplication between the mismatch and missing-reference text paths in `MapLevelViewModel`.

## Phase 7: A5 — Show what went into a rolled-up line (flow: `breakdown.md`)

Goal: Show Breakdown lists the saved link (if any), then each step below the line's pattern with
its count, with the found patterns under it. Testable alone through `CodeMapBuilder` and view model
tests.

- [x] T050 [A5] RED (unit): in `CodeMapBuilderTests.cs` add `ComponentScope_PackageReferenceBreakdown_IsReferencesWithItsFoundPatternsUnderIt` (one entry, references: N, parts calls / inherits) and `BoxScope_ReferencesBreakdown_IsTheFoundPatternsWithNoParts`. Fail today: the breakdown is flat by found pattern.
- [x] T051 [A5] RED (unit): in `IntegrationCatalogTests.cs` add `StepBelow_CallsUnderPackageReference_IsReferences` and `StepBelow_CallsUnderReferences_IsCalls`. Fails today: no `StepBelow`.
- [x] T052 [A5] GREEN: add `StepBelow(foundPatternId, linePatternId)` to `IntegrationCatalog.cs` (the pattern in the chain just below the line's pattern; the found pattern itself when it rolls straight into it); add `Parts: IReadOnlyList<CodePatternCount>` to `src/Core/VizArchitect.Core/CodeMaps/CodePatternCount.cs`; in `LineTally` count each link under its step and, when the step isn't the found pattern, under the found pattern inside it; `CodeMapBuilder` passes the step to `LineTally.Add`.
- [x] T053 [A5] GREEN: add `Parts` to `src/Core/VizArchitect.Core.Api/PatternCountDto.cs`; map them in `CodeMapMapper`. Covered by T050 through T054's API test.
- [x] T054 [A5] RED (unit): in `OpenSystemApiTests.cs` add `CodeMapFor_BreakdownParts_AreMapped`. Write before T053; fails today: no `Parts`.
- [x] T055 [A5] REFACTOR: keep `LineTally`'s counting readable (one small class per level if needed); run the Core unit tests.
- [x] T056 [A5] RED (unit): in `CodeLevelViewModelTests.cs` rewrite `ShowBreakdown_ShowsEachPatternsCountBetweenTheTwoBoxes` to a references line ("calls: 12", "implements: 1"); in `ComponentLevelViewModelTests.cs` add `ShowBreakdown_SavedLineWithRollUp_ListsTheSavedLinkThenNestedCounts` ("source reference → source code (saved)", "references: 2007 (calls: 2004, inherits: 3)"). Fails today: no saved-link line and no parts in the message.
- [x] T057 [A5] GREEN: in `MapLevelViewModel.ShowBreakdown` add the saved link line (point names looked up from `OpenSystem.Current.Integrations` by `Link`, or `IOpenSystem.SourcePointsOn`/target names) and format entries with parts; add `MapText.BreakdownSavedLinkFormat` and `MapText.BreakdownWithPartsFormat`; `ShowBreakdown` can run when `IsRollUp`.
  - Note: the saved link's point names come from Core as a new `CodeLineDto.LinkPoints` (`LinkPointNamesDto`), not looked up in the app: the Api has no target point names to look up. `OpenSystemApiTests.CodeMapFor_Component_SavedLineCarriesItsLink_AndMissingReferenceIsMapped` checks the mapping. The doc changes for `CodeLineDto` include it.
- [x] T058 [A5] REFACTOR: split message building into small methods; run the App unit tests.
- [x] T059 [A5] RED (headless UI): in `LinkTests.cs` add `ComponentLevel_ShowBreakdownOnASharedLine_ShowsTheSavedLinkAndNestedCounts` (right-click the line, Show Breakdown, the info dialog text). Fails today: the menu entry isn't on a saved line, and the text has no saved link or parts.
  - Note: written after T057, so it passed on first run; it stands as a **guard test** for the menu entries and the dialog text. T060 needed no change.
- [x] T060 [A5] GREEN: only if T059 still fails after T057: fix the view wiring it points to (`SystemMapView` line menu or `AvaloniaDialogService.ShowInfo`).

## Phase 8: A6 — Act on a line holding a saved link and rolled-up links (flow: `remove-shared-line.md`)

Goal: the shared line's menu offers Remove Integration and Show Breakdown; removing the saved link
leaves a warned rolled-up line; a roll-up-only line can't be removed. Testable alone through view
model and Core tests.

- [x] T061 [A6] RED (unit): in `ComponentLevelViewModelTests.cs` add `LineMenu_SharedLine_HasRemoveAndShowBreakdown` and `LineMenu_RollUpOnlyLine_HasShowBreakdownOnly`. **Guard tests**: today's menu already offers Remove when `Link` is set and Show Breakdown when `IsRollUp`, so once A4 gives a line both, these should pass; they pin request 7.
- [x] T062 [A6] GREEN: only if T061 fails: make `ComponentLevelViewModel.LineMenuItems` offer Remove Integration when `SelectedLine.Link` isn't null and Show Breakdown when `IsRollUp`, and `HasSelectedHandMadeLine` check `Link` only.
  - Note: T061 passed as expected, so no change was needed.
- [x] T063 [A6] RED (unit): in `CodeMapBuilderTests.cs` add `ComponentScope_AfterTheSavedLinkIsRemoved_TheRollUpIsMissingReference` (system with saved link + code links; remove the saved link; build again). **Guard test**: should pass once T038 is in; write it to prove 7.1.
- [x] T064 [A6] REFACTOR: run the App and Core unit tests.

## Phase 9: A7 — Lines stay right when code or links change (flow: `refresh.md`)

Goal: unchanged behavior (request 8, marked A). No new code.

- [x] T065 [A7] Run `ComponentLevelViewModelTests` and `CodeLevelViewModelTests` reload tests (`--filter "FullyQualifiedName~Reload"`) to confirm every level still reloads from `CodeMapFor` on `Changed`.

## Phase 10: Polish

- [x] T066 Update the architecture docs exactly as `architecture/doc-changes.md` says: `docs/architecture/modules/VizArchitect.Core.md`, `docs/architecture/modules/VizArchitect.Domain.Common.md`, `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, `docs/architecture/components/vizarchitect-app-desktop/components.md`.
- [x] T067 Update the domain docs exactly as `request.md` **Domain changes** says: `docs/domain/integration/integration-pattern.md`, `integration.md`, `source-integration-point.md`, `target-integration-point.md`, `docs/domain/map/code/type.md`, `member.md`, `namespace.md`, `code-folder.md`, `code-file.md`, `docs/domain/map/external-package.md`, `docs/domain/README.md`, `docs/domain/ontology.ttl` (follow `.claude/skills/mich-docs-init-domain-concept/ontology-format.md`).
- [x] T068 Run the full suite (`dotnet test VizArchitect.sln`); every test that passed in T001 passes.
- [x] T070 RED (unit): in `tests/Core/VizArchitect.Core.Tests/CodeMaps/CodeMapBuilderTests.cs` add `ComponentScope_SelfCallInsideAClosedBuildUnit_IsNotShown`. Fails today: a self call rolls up to its closed build unit's box as a self-loop, which now shows as a warned "package reference" line (found by T069 on MiRead: `core-api` and `miread-api-common`).
- [x] T071 GREEN: in `CodeMapBuilder.AddLines`, keep a self link only when it's drawn between its own node; a rolled-up one is inside one closed box and isn't shown. Refactor; run the Core unit tests.
- [x] T069 Open `sample_systems/MiRead` in the app (`run` skill) and check the Core Backend component level: one "package reference" line per linked pair with a count, Show Breakdown nested, a code level's rolled-up lines labeled "references".
  - Note: checked with a throwaway console app in the session scratchpad that loads `sample_systems/MiRead` with Core and builds the levels, instead of opening the desktop app by eye. Core Backend: 44 build-unit pairs, one line each, no plain lines, no missing-reference marks; MiRead.Business's own map: every roll-up is "references". It found the rolled-up self-link problem fixed by T070–T071.

## Dependencies

```text
Setup (T001) → Foundational (T002–T006)
  → A2 references (T011–T019)       needs ItemKind values and pattern settings
  → A1 roll-up setting (T007–T010)  T009 needs T013 (the "references" pattern to roll into)
  → A3 rolled-up line (T020–T033)   needs A1 + A2
  → A4 saved-link merge (T034–T049) needs A3
  → A5 breakdown (T050–T060)        needs A3; its saved-link line needs A4
  → A6 shared-line actions (T061–T064) needs A4 (+ A5 for Show Breakdown text)
  → A7 refresh check (T065)
  → Polish (T066–T069)
```

Action completion order: **A2 → A1 → A3 → A4 → A5 → A6 → A7**. (A1 and A2 share the catalog file;
do A2's T011–T014 first, then A1.)

## Parallel examples

- **Foundational:** T002 and T003 [different test files].
- **A2:** T015 (`SoftwareSystemIntegrationTests.cs`) ∥ T016 (`SoftwareSystemCodeTests.cs`) ∥ T018 (`OpenSystemApiTests.cs`).
- **A3:** T020/T021 (catalog tests) ∥ T023–T025 (builder tests); later T030 (App unit) ∥ T031 (UI).
- **A4:** T034–T037 (builder tests) ∥ T042–T043 (App unit) ∥ T046–T047 (UI tests), all RED before their GREENs.
- **A5:** T050 ∥ T051 ∥ T054 (three test files); T056 ∥ T059.
- **A6:** T061 ∥ T063.

## Implementation strategy

1. **First increment — A2 + A1 + A3 (T001–T033).** After this, every rolled-up line on every level
   carries a real pattern: "references" inside code, "package reference" between build units. On
   MiRead's component level each pair still shows two lines (saved + labeled roll-up), but both are
   labeled; nothing is lost and it's shippable on its own.
2. **A4 (T034–T049)** removes the double lines and adds the missing-reference warning — the user's
   original complaint.
3. **A5, A6 (T050–T064)** complete the breakdown and the shared line's menu.
4. **Polish** brings the docs in line and checks MiRead by eye.

## Report

- **Total tasks:** 69.
- **Per action:** Foundational 5, A1 4, A2 9, A3 14, A4 16, A5 11, A6 4, A7 1; Setup 1, Polish 4.
- **Tested alone:** A1/A2 by catalog and `SoftwareSystem` unit tests; A3 by catalog, builder, view
  model and code-level UI tests; A4 by builder, component view model and UI tests; A5 by builder,
  API and view model tests; A6 by view model menu tests and a builder guard test; A7 by re-running
  the reload tests.
- **Suites with a missing or `TBD` When to use:** none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

Fixed while checking (implementation run): added T070–T071 (a rolled-up self link drew a warned
"package reference" loop, found on MiRead by T069; unit test first, then the fix); noted the
changes to T005, T008, T018, T020, T045, T047, T048, T057, T059, T062 and T069 under each task.
Earlier: added T018 (`IntegrationPatterns` lists "references", from the API contract); added
T046–T048 (the warning marker and Refresh-button rule are map and window changes, so the headless
UI suite needs them); added T054 before T053 so the `Parts` mapping is test-first; added T059 (Show
Breakdown on a shared line is a menu/dialog change, so a headless UI test); added T066–T067 (doc
and domain changes from the design and request).
