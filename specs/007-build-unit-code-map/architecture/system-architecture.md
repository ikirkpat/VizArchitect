# System architecture: Map a build unit's C# code, from the build unit down to its members

Still one deployed service, `VizArchitect.App.Desktop`, in one process on the user's machine. Two
new modules join it (D1): `VizArchitect.CodePort`, the language-neutral port for reading code, and
`VizArchitect.CodePort.Net`, the C# adapter, which loads a project with MSBuild and Roslyn (D2).
Core runs generation, keeps the generated contents in their own files (D3) with the code links that
start in them (D4), and works out each code level for the app: which boxes show, and which lines
roll up. The app gains the code levels, expand and collapse, the grouping toggle, the darker owned
color and the mismatch warning.

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [CHANGED]<br/>code levels, expand, grouping toggle,<br/>generate / refresh, mismatch bar, darker owned fill"]
    Api["VizArchitect.Core.Api [CHANGED]<br/>GenerateCode, RefreshAllCode, CodeMapFor,<br/>SetCodeGrouping, LanguageAdapters"]
    Core["VizArchitect.Core [CHANGED]<br/>Generating/, CodeMaps/, BuildUnitCode,<br/>ExternalPackage, 3 patterns, format v5"]
    Common["VizArchitect.Domain.Common [CHANGED]<br/>CodeKey, CodeGrouping, CodeNodeKind;<br/>ItemKind + Type, Member; IntegrationIcon + 3"]
    Port["VizArchitect.CodePort [NEW]<br/>ICodeAdapter + read result records"]
    Net["VizArchitect.CodePort.Net [NEW]<br/>CSharpCodeAdapter (MSBuildWorkspace)"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder [CHANGED]<br/>+ code/*.json, external-packages/*.json")]
    Settings[("Machine settings<br/>unchanged")]
    Code[("The user's C# code [NEW use]<br/>.csproj + .cs, read only")]
    Sdk[(".NET SDK [NEW use]<br/>found by MSBuildLocator")]
  end

  User --> App
  App -->|calls| Api
  App -->|AddCSharpCodeAdapter at startup| Net
  Core -.->|implements| Api
  Core -->|ICodeAdapter| Port
  Net -.->|implements| Port
  Port --> Common
  App --> Common
  Api --> Common
  Core --> Common
  Core --> Folder
  Core --> Settings
  Net -->|read on Generate / Refresh only| Code
  Net --> Sdk
```

New module references: Core → CodePort; CodePort.Net → CodePort; App → CodePort.Net (startup
only, like its use of Core). CodePort references only Domain.Common. New NuGet packages, all in
CodePort.Net: `Microsoft.CodeAnalysis.CSharp.Workspaces`,
`Microsoft.CodeAnalysis.Workspaces.MSBuild`, `Microsoft.Build.Locator`.

Nuances:

- **The adapter only reads; Core decides** (D1, design note D4.1). `ICodeAdapter.Read(fullPath)`
  returns a `CodeReadResult`: language-neutral nodes, the links that start at them, the projects
  and packages the code references, and a `Problem` text when the code can't be read. Everything
  else (which build units to read, adding missing ones, matching projects to build units, saving)
  is Core's. The app registers the adapter with `services.AddCSharpCodeAdapter()` next to
  `AddVizArchitectCore`; Core receives every `ICodeAdapter` through DI.
- **Nothing about C# reaches Core** (non-functional "fits other languages later"). A node has a
  neutral `CodeNodeKind` (`Namespace`, `Folder`, `File`, `Type`, `Member`), which decides its shape
  and points, plus a `KindLabel` string the adapter writes («abstract class», «record», «indexer»).
  A node has two parents: `NamespaceParent` and `FolderParent`. A TypeScript adapter can give the
  same tree for both (request 2.1.5). A type split over several files gets its first file as
  `FolderParent` (OQ8); a nested type has its holding type as both parents (OQ5).
- **Code nodes are named by a `CodeKey`**, an opaque, non-empty string the adapter makes (for C#,
  Roslyn's documentation ID, for example `M:Orders.OrderService.Save(Orders.Order)`). It's stable
  across machines and only has to be unique within its build unit or package. `ItemId` isn't used,
  since its format (`a-z`, `0-9`, `-`) exists for file names and can't hold code names.
- **Public only, with calls credited upward** (OQ6, OQ24). The adapter reads every member, follows
  calls through non-public members, and hands back only public nodes and the links between them.
  Core never sees a hidden member.
- **Generated contents and their links live on the build unit** (D3, D4). `BuildUnit.Code` is a
  `BuildUnitCode`: `LastGeneratedAt`, `CodeProblem` ("code not found" reason or null), `Nodes` and
  `Links` (the "calls", "inherits" and "implements" links that start in it). Each is saved in
  `code/<component>.<build-unit>.json`. External packages are `SoftwareSystem.ExternalPackages`,
  one per name and version (OQ20), each in `external-packages/<name>@<version>.json`, holding only
  touched nodes, and `IsPlatform` for the platform's own libraries (OQ21).
- **Link ends reach code.** `LinkEnd.ForCode(owner, key)` names a node by its owner (a build unit,
  or an external package by its key) and its `CodeKey`. `ItemKind` gains `Type` and `Member`, so the
  catalog can say which points go on which nodes. Hand-made links still can't touch code
  (`AddIntegration` refuses code ends with `FromCodeOnlyReason`, OQ14). Code links follow their own
  rules, checked in `SoftwareSystem.SetBuildUnitCode`: the source node is in this build unit, the
  pattern pairs the points, the points are allowed on the ends' kinds, one link per pair. A "calls"
  link may join a node to itself (OQ13). "Inherits" and "implements" can't loop in compiled code, so
  no loop search runs on code links.
- **Mismatch is worked out on read, never saved** (5.2). A code link whose far end isn't in the
  other build unit's current contents is mismatched; `CodeMapFor` marks its line with the other
  build unit, its name and its `LastGeneratedAt`. Refreshing that build unit (the line's Refresh
  button) clears it on its own (5.2.1). A link into a build unit that can't be generated stays
  mismatched with "Never generated" or its last time (OQ16).
- **One run, one change.** `CodeGeneration.Run` (Core, `Generating/`) reads the requested build
  units, then every build unit their code uses that has never been generated, adding missing ones
  (5.3, 5.4), each at most once (5.3.1). It then applies one `GenerateCodeChange` holding every
  added build unit, every read result and every problem, so screens reload once. Reading is the slow
  part and happens before the change; `ApplyTo` stays quick and pure. `IOpenSystem.IsGenerating` is
  true during a run, and a second run is refused.
- **Matching a project to a build unit** (5.4, OQ17). Core turns each referenced project's full
  path into a `CodePath` with `CodePathFor` and looks for a build unit with that code path anywhere
  in the system. If there's none, it adds one to the component of the build unit that uses it: ID
  and name from the project file name (`Orders.Core.csproj` → `orders-core`, "Orders.Core"),
  `-2` / " 2" and up when taken, the C# adapter, that code path. A project outside the code location
  can't be a build unit (code paths stay inside it), so it's kept as an external package named after
  the project.
- **"Source reference" links found in code share the hand-made list.** `Integration` gains
  `IsFromCode`. A run replaces the build unit's `IsFromCode` links with the ones found, skipping a
  pair the user already linked by hand (OQ18). These may join build units in different components;
  hand-made ones still may not.
- **Telling the user why** (1.3.1). A run returns nothing (code style: writes return nothing).
  Problems are saved as `CodeProblem` on each build unit and shown on its box. After a run, the app
  re-reads `Current` and, for the build units the user asked for, shows any problems in one message
  box.
- **New marks are session-only** (OQ19). `OpenSystem` keeps the set of build units added or
  generated along the way (not the ones the user asked for). `BuildUnitDto.IsMarkedNew` reads it.
  It goes away with the `OpenSystem`, so closing the app or opening another system clears it.
- **Core works out each code level** (design note D4, Q42). `IOpenSystem.CodeMapFor(request)`
  takes the scope shown (a component, a build unit or a code node), the expanded boxes, and whether
  platform libraries show. It uses the system's grouping and returns the boxes (nested where
  expanded), the lines rolled up to the nearest shown boxes with counts (OQ11), boxes for far ends
  placed at the edge (2.3.3), the other owned build units' touched nodes (4.3, OQ15), external
  packages (6.5), mismatches, and the breadcrumb path to the scope. `CodeMapBuilder` does this in
  `CodeMaps/`; `OpenSystemApi` keeps its node and link index until the next `Changed`.
- **The app draws; it doesn't decide.** One new level class, `CodeLevelViewModel` (`Depth` 3 and
  down, one per scope visited), shows a `CodeMapDto`. `ComponentLevelViewModel` also asks
  `CodeMapFor` for its component, to show external packages, rolled-up code lines and expanded build
  units next to its own boxes and hand-made lines. Expanded boxes are screen state, kept per level
  until the system closes. Drilling into another owned build unit's node opens that build unit's
  level at that node (OQ15).
- **Grouping is saved; platform libraries are not.** `SoftwareSystem.CodeGrouping` (`Namespace`
  by default) is in `system.json` and changed with `SetCodeGroupingChange` (unsaved work, OQ7). Show
  Platform Libraries is a View menu toggle kept in `SystemMapViewModel`, like zoom: never saved
  (OQ21 only asks for the toggle).
- **Colors stay in the app** (request 8). `MapBoxViewModel.IsExternal` becomes `Ownership`
  (`Owned`, `OtherOwned`, `External`), set from `CodeBoxDto.Ownership`. `MapCanvas` adds
  `OtherOwnedBoxFill`, a slightly darker light blue (`#CFDDF0`); the looks stay border-only.
- **Expanded boxes are laid out inside out.** `NestedBoxLayout` (new, `Map/`) lays out an expanded
  box's children with the existing `BoxLayout`, sizes the box around them, then lays out the level.
  `BoxPlacements` keys children by their full key, so dragged spots stay while the system is open.
- **Busy while generating.** `SystemMapViewModel.IsGenerating` shows a "Generating code…" overlay
  on the map and disables the map's commands and the menus that edit, so the system can't change
  under a run. `GenerateCodeChange.ApplyTo` also skips a build unit that's no longer there.
- **Opening never reads code** (Q21). `Load` reads `code/` and `external-packages/` files; only
  Generate, Refresh, Refresh All and the confirm-after-add path call the adapter.
- **External systems are untouched** (request 7, OQ22). No flow; nothing links code to the world
  view in this request.
- **Tests** follow the existing suites. Core unit tests: `CodeGeneration` with a `FakeCodeAdapter`,
  `GenerateCodeChange`, the code link rules, naming of added build units, `CodeMapBuilder` (roll-up,
  edge boxes, touched nodes, mismatches, both groupings). Core integration tests: code and package
  files, v4 folders opening. A new integration test project for the adapter reads sample C#
  projects in `TestProjects/` (nested, partial, records, calls through private members, inherits,
  implements, project and package references, a non-C# project). App unit tests:
  `CodeLevelViewModel`, `NestedBoxLayout`, breadcrumbs, the confirm prompt. Headless UI tests: drill
  down, expand, grouping toggle, mismatch Refresh, colors.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where does the code that reads C# live, and may we add projects for it? | [new-projects](decisions/new-projects/question.md) | Decided: Port + adapter projects |
| D2 | How does the C# adapter load a project? | [project-loading](decisions/project-loading/question.md) | Decided: MSBuild workspace |
| D3 | Where in the system folder are generated contents saved? | [code-storage](decisions/code-storage/question.md) | Decided: Own files |
| D4 | Where are the "calls", "inherits" and "implements" links kept? | [code-link-home](decisions/code-link-home/question.md) | Decided: With the generated contents |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C1: request 7 (external systems) has no flow, since it's out of scope (OQ22); noted above
  instead. Added `build-unit-status.md` for 1.7 and 5.6 (last generated, code not found, new
  mark), and `save-and-open.md` for 1.8 and "opening never reads code".
- C2: Language Adapter is `ICodeAdapter` plus `LanguageAdapterDto`; Namespace, Code Folder, Code
  File, Type and Member are one `CodeNode` with a `CodeNodeKind`; External Package, Actual State
  and System Folder appear as `SoftwareSystem` lists and the store's file documents.
- C3: the app has no HTTP endpoints. The C# contract lists every new or changed `IOpenSystem`
  member, and each is used in a flow (`GenerateCode`, `RefreshAllCode`, `CodeMapFor`,
  `SetCodeGrouping`, `LanguageAdapters`, `IsGenerating`, `AddBuildUnit`, `EditBuildUnit`,
  `AddIntegration`, `Current`).
- C4: added two module inits, the integration test suite's new project, the Core, Core.Api and
  Domain.Common module docs, the app's component docs, `services.md`, the service-level diagram
  and `external-dependencies.md` (the user's code and the .NET SDK are new things the app reads).
- C5: moved roll-up and the "which nodes show" logic out of the app into Core (`CodeMapBuilder`),
  since the app's conventions keep product logic in Core. Kept show-platform-libraries as screen
  state, not a Core rule. Kept every user-facing string in `MapText`, `WindowText`, `DialogText`.
