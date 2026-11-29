# Architecture doc changes

Two new modules (D1). Their docs are started by the init skill, which also lists each module in
`modules/README.md` and `services.md`. Everything else below is a change to an existing doc.

## New modules

```text
/mich-docs-init-module-architecture "VizArchitect.CodePort" src/Core/VizArchitect.CodePort
/mich-docs-init-module-architecture "VizArchitect.CodePort.Net" src/Adapters/VizArchitect.CodePort.Net
```

No new test suite: the adapter's tests are integration tests (real files on disk), so the new
`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` project joins the existing
**Integration Tests** suite (see below).

## `services.md`

**Deployed Services**, `VizArchitect.App.Desktop`:
- Purpose: "Desktop app for creating, opening, editing and saving systems, the external systems
  they talk to, their components and the components' build units, and for reading a build unit's
  C# code into a map of its namespaces or folders, files, types and members".
- Tech Stack: ".NET 10, Avalonia 12, CommunityToolkit.Mvvm, MSAGL, Roslyn (through
  VizArchitect.CodePort.Net)".

**Dev/CI-Only Tooling**, add a row:

| Project | Purpose | Source |
|---|---|---|
| VizArchitect.CodePort.Net.IntegrationTests | Integration tests of the C# adapter, reading sample C# projects from disk with the .NET SDK; no CI pipeline yet | `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` |

**Shared Libraries**:
- `VizArchitect.Core` Purpose: "Product logic shared by every front end: systems, their external
  systems, components, build units and the links between them, generating build units' code through
  language adapters and working out each code level of the map, the built-in integration catalog,
  unsaved changes, system folder and code location storage; implements `VizArchitect.Core.Api` and
  registers itself with `AddVizArchitectCore`". Referenced By: unchanged.
- `VizArchitect.Domain.Common` Purpose: add `CodeKey`, `CodeGrouping`, `CodeNodeKind` and
  `CodeOwnership` to the type list. Referenced By: add `VizArchitect.CodePort`.
- (`VizArchitect.CodePort` and `VizArchitect.CodePort.Net` rows come from the init skill.)

## `service-level-diagram.md`

**Internal Services & Data Stores**:

- The folder node becomes
  `SystemFolder[("System folder\nsystem.json + components/ + build-units/ + code/ + external-packages/ + external-systems/")]`.
- Add two nodes to `Stores`:
  `UserCode[("The user's code\n.csproj + .cs, read only")]` and
  `DotNetSdk[(".NET SDK\nfound by MSBuildLocator")]`.
- Add arrows:
  `DesktopApp -->|"local file I/O: read only, on Generate / Refresh"| UserCode` and
  `DesktopApp -.->|"MSBuild evaluates projects"| DotNetSdk`.

**Caveats**: add "The app reads the user's code only when they generate or refresh a build unit,
through the C# adapter (`VizArchitect.CodePort.Net`); it never writes it. Reading needs the .NET
SDK installed and the project restored."

**Relationship Reference**, add rows:

| From | To | Mechanism | Notes |
|---|---|---|---|
| VizArchitect.App.Desktop | The user's code | Local file I/O (read only) | `CSharpCodeAdapter` in `VizArchitect.CodePort.Net`, called by Core's `CodeGeneration`; path = code location + code path |
| VizArchitect.App.Desktop | .NET SDK | MSBuild in process (`MSBuildLocator`, `MSBuildWorkspace`) | Found on the machine; missing SDK → the build unit's "code not found" reason |

## `external-dependencies.md`

**Data Stores → System folder**: after the build unit sentence, add "one
`code/<component-id>.<build-unit-id>.json` per generated build unit, recording when it was last
generated, why its code wasn't found if it wasn't, its public namespaces, folders, files, types and
members (each by a key the language adapter makes, with its kind, kind label, name and its
namespace and folder parents), and the "calls", "inherits" and "implements" links that start in it;
and one `external-packages/<name>@<version>.json` per external package, recording its name, version,
whether it's a platform library, and only the namespaces, types and members the system's code
touches". In the `system.json` list, add "the code grouping (namespace or folder)". In the build
unit list, add "its language adapter's ID", and say its links may now be marked `fromCode` and may
point at a build unit in another component. Replace "`system.json`'s format version is 4; folders
written as version 1, 2 or 3 still open." with "`system.json`'s format version is 5; folders
written as version 1 to 4 still open, with no generated code."

**Data Stores**, add:

> ### The user's code
> The code each build unit's code path points to, inside the system's code location: for C#, a
> `.csproj` and the `.cs` files it compiles. Read only, and only when the user generates or
> refreshes a build unit; never written. Read by `CSharpCodeAdapter`
> (`src/Adapters/VizArchitect.CodePort.Net/`) through MSBuild and Roslyn. Its integration tests
> use sample projects in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/TestProjects/`.
> Used by VizArchitect.App.Desktop.

**External Systems**: replace "None. VizArchitect.App.Desktop makes no network calls and talks to
no outside system." with:

> ### .NET SDK
> The .NET SDK installed on the user's machine, found at run time by `Microsoft.Build.Locator` and
> used in process by `MSBuildWorkspace` to evaluate a C# project exactly as `dotnet build` does.
> No network calls. If it's missing, or the project hasn't been restored, the build unit gets a
> "code not found" reason instead of contents. Used by VizArchitect.App.Desktop through
> `VizArchitect.CodePort.Net`.

## `modules/VizArchitect.Core.md`

- **Intro**: the project file also references `VizArchitect.CodePort`, for `ICodeAdapter`.
- **Project layout**, add:
  - "**`Generating/`** — reading build units' code through language adapters. `CodeGeneration`
    runs one generation: it reads the requested build units, then every build unit their code
    uses that has never been generated, each at most once, adding missing ones with
    `BuildUnitNaming`, and applies the whole run as one `GenerateCodeChange`. It uses every
    `ICodeAdapter` (from `VizArchitect.CodePort`) registered in DI and never a specific one."
  - "**`CodeMaps/`** — working out what one code level of the map shows. `CodeMapBuilder` turns a
    scope, the expanded boxes and the platform-libraries choice into boxes and lines: children in
    the system's grouping, only the touched nodes of other build units and packages, links rolled
    up to the nearest shown boxes with a count, boxes at the edge for far ends, mismatches and the
    breadcrumb path. `CodeIndex` indexes nodes and links for it; `OpenSystemApi` keeps one until
    the next `Changed`. Read only; it changes nothing."
  - `Systems/`: add `BuildUnitCode` (a build unit's generated contents: last generated time, "code
    not found" reason, `CodeNode`s and the code links that start in it), `CodeNode`,
    `ExternalPackage` (held in `SoftwareSystem.ExternalPackages`) and `CodeOwner`, with the code
    members in the partial file `SoftwareSystem.Code.cs`. `LinkEnd` can now name a code node
    (`ForCode`). The catalog sentence adds "`calls`, `inherits` and `implements` between types and
    members".
  - `Editing/Changes/`: add `GenerateCodeChange` and `SetCodeGroupingChange`.
  - `Storage/`: `ItemRef` also names a build unit's code file and an external package's file. Add
    `BuildUnitCodeFileDocument`, `CodeNodeFileDocument`, `CodeLinkFileDocument` and
    `ExternalPackageFileDocument` to the file shapes.
- **Every change goes through `OpenSystem.Apply`**: add "`GenerateCodeChange` writes the code file
  of each build unit it read, the build unit files of build units it added or whose
  generated "source reference" links changed, and the files of the external packages it touched,
  and deletes the files of packages nothing uses any more. Removing or re-IDing a build unit or
  component deletes or renames its code files too. Reading code is slow, so `CodeGeneration` reads
  before the change is made and `ApplyTo` only applies what was read."
- **Write methods return nothing**: add `GenerateCode`, `RefreshAllCode` and `SetCodeGrouping`. A
  run's problems are saved on each build unit (`CodeProblem`) for screens to read, not returned.
  Add `OpenSystem.MarkedNew` and `IsGenerating` as session state that's never saved.
- **Domain rules**, add:
  - "A build unit's language adapter, if set, must be one that's registered."
  - "A build unit's generated contents come only from `GenerateCodeChange`; no other change
    touches them."
  - "Code links follow their own rules, checked in `SetBuildUnitCode`: the source node is in that
    build unit, the pattern pairs the points, the points are allowed on the ends' kinds (`Type`,
    `Member`), one link per pair. A "calls" link may join a node to itself. A far end that isn't
    found is allowed; it's a mismatch, worked out on read and never saved."
  - "Hand-made links can't touch code nodes (`FromCodeOnlyReason`), and links found in code can't
    be removed by hand. "Source reference" links found in code (`IsFromCode`) may join build units
    in different components; a refresh replaces them, leaving hand-made ones alone."
  - "A build unit added by generation goes in the component of the build unit that uses it, with
    `-2`, `-3`… on a taken ID and " 2", " 3"… on a taken name. A build unit with the same code path
    anywhere in the system is used instead."
- **The system folder**: add the `code/` and `external-packages/` files, with
  `CodeFolderName` and `ExternalPackagesFolderName` constants, and the external package file name
  rule (`<name>@<version>.json`, lower case). `FormatVersion` is now `5`; versions 1 to 4 still
  open.
- **Bad files**: add "a code file whose build unit isn't in the system, and an external package
  file whose name doesn't match its data" to the list of wrapped problems.
- **Testing**: add "`CodeGeneration` is unit tested with `FakeCodeAdapter`
  (`tests/Core/VizArchitect.Core.Tests/Fakes/`), which hands back scripted `CodeReadResult`s per
  path. `CodeMapBuilder` is unit tested in `CodeMaps/`. Code and package files are integration
  tested in `Storage/`."

## `modules/VizArchitect.Core.Api.md`

- **Project layout**: add the DTOs `BuildUnitRef`, `LanguageAdapterDto`, `ExternalPackageDto`,
  `CodeOwnerRef`, `CodeMapRequest`, `CodeScopeRef`, `CodeBoxRef`, `CodeMapDto`, `CodeBoxDto`,
  `CodeLineDto`, `MismatchDto` and `CodeCrumbDto`.
- **One method per user action; writes return nothing**: add `GenerateCode` and `RefreshAllCode`
  (writes returning `Task`) and `SetCodeGrouping`. Add `LanguageAdapters`, `IsGenerating` and
  `CodeMapFor` to the reads. Add: "`CodeMapFor` is a read that does the map's thinking: the app
  passes what's shown and expanded, and draws what comes back."
- **Testing**: `FakeOpenSystem` gains scripted `CodeMapDto`s per request and records
  `GenerateCode` calls.

## `modules/VizArchitect.Domain.Common.md`

- **Project layout**: add `CodeKey` (an opaque, non-empty key a language adapter gives a code
  node), `CodeGrouping` (namespace or folder), `CodeNodeKind` (namespace, folder, file, type,
  member) and `CodeOwnership` (viewed, other owned, external). `ItemKind` also has type and member;
  `IntegrationIcon` also has call, inherits and implements.
- **Value types check themselves**: add `CodeKey.Parse`, which throws `DomainRuleException` on a
  blank key.

## `test-suites/integration-tests/`

- `README.md`: the intro becomes "The integration tests check the code that reads and writes real
  files: `VizArchitect.Core`'s JSON system folder store and machine code-location settings
  (`tests/Core/VizArchitect.Core.IntegrationTests`), and the C# adapter, which reads real C#
  projects (`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`)." Running: add
  `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`, which needs the .NET SDK.
- `description.md` → **Purpose**: add "that the C# adapter reads the right public nodes, both
  parents, calls (including through hidden members), inheritance, project references and touched
  package nodes from a real project". **Granularity**: "one adapter read of one sample project".
- `architecture.md` → **Setup**: "Adapter tests read sample projects kept under
  `TestProjects/<case>/` in the test project, copied to the output folder and restored once per
  test run by a fixture (`SampleProjectsFixture`) that runs `dotnet restore`." **Naming and
  organization**: "one test class per adapter (`CSharpCodeAdapterTests`), one sample project per
  case (`NestedTypes`, `PartialTypes`, `CallsThroughPrivate`, `Inheritance`, `ProjectReferences`,
  `PackageReferences`, `NotCSharp`)."
- `usage.md` → **Running the tests**: add the adapter project's command and that it needs the .NET
  SDK and a network or local package cache for the first restore.

## `components/vizarchitect-app-desktop/conventions.md`

- **The screen → One main window, one menu bar**: the Edit menu also has Refresh All Code; the View
  menu also has Group Code by Folder and Show Platform Libraries (both checkable).
- **The map has levels**: add "Double-clicking a build unit, or picking Open in its menu, drills
  into its code: its top namespaces or folders, depending on the grouping. Any box with contents
  (build unit, external package, namespace, folder, file, type) opens the same way; members don't.
  Opening a box of another build unit goes to that build unit's levels. The breadcrumbs grow with
  each step: World › system › component › build unit › namespace › type. A box with contents can
  also be expanded in place (Expand in its menu, its +/− toggle, or Ctrl+E), showing its contents
  inside it; several can be, and inside each other. Expanded boxes are screen state."
- **Right-click menus**: build unit adds Open, Generate code / Refresh code, Expand / Collapse; code
  boxes have Open and Expand / Collapse only; a line with a mismatch has Refresh. Code levels have
  no Add, Rename or Remove.
- **Items are linked by dragging**: add "Types and members show their points' icons on hover too,
  but code links come only from the code: they can't be drawn or removed by hand."
- **Boxes show who owns them**: "The viewed build unit's boxes, and every owned box on levels
  above it, are very light blue; other build units of the system shown on a code level are a
  slightly darker light blue; external systems and external packages are gray."
- **Menu items have shortcuts**: add Refresh All Code (R). Expand / Collapse is Ctrl+E (Cmd+E) on
  the map.
- **The status bar / boxes show facts**: add "A build unit's box shows when its code was last
  generated, or "Never generated", a "code not found" badge with the reason in its tooltip, and a
  "new" badge on build units added or generated along the way, until the system closes. While code
  is generating, the map shows a busy overlay and editing is disabled."
- **Layers → Startup**: "makes the dependency injection container for Core (`AddVizArchitectCore`)
  and the C# adapter (`AddCSharpCodeAdapter`)". **Thematic rules**: "its direct uses of Core and
  `VizArchitect.CodePort.Net` are `AddVizArchitectCore` and `AddCSharpCodeAdapter` in startup."
- **View models → One view model per map level**: add `CodeLevelViewModel`, one per code scope
  visited, which shows a `CodeMapDto` from `IOpenSystem.CodeMapFor` and keeps its expanded boxes.
  "Levels don't work out roll-ups or which nodes show; Core does."
- **Views → Custom-drawn controls**: add `NestedBoxLayout`, which lays out an expanded box's
  children inside it with `BoxLayout`.

## `components/vizarchitect-app-desktop/components.md`

- **Composition root**: `App.CreateMainWindow` also calls `services.AddCSharpCodeAdapter()` (from
  `VizArchitect.CodePort.Net`) before building the provider.
- **Windows and dialogs**: `MainWindow` row adds the new menu items; `SystemMapView` row adds the
  Refresh all code button, the mismatch bar with Refresh, the busy overlay and the Ctrl+E binding;
  `BuildUnitDialog` row adds the language adapter picker.
- **Map drawing**: `MapCanvas` fills by `Ownership` with a new `OtherOwnedBoxFill` (`#CFDDF0`),
  draws nested children, kind labels, type and member shapes, the +/− toggle, the status and badge
  text, self-loops and warning markers; `NestedBoxLayout.cs` is new; `IntegrationIcons` draws the
  call, inherits and implements icons; `LinkGeometry` places self-loops; `BoxPlacements` keys
  nested boxes by full key.
- **View models → Main window and map**: `SystemMapViewModel` adds code levels, `OpenCode`,
  `GenerateCode`, `RefreshAllCode`, `IsGenerating` and `ShowsPlatformLibraries`, and longer
  breadcrumbs; `MainWindowViewModel` adds Group Code by Folder, Show Platform Libraries and Refresh
  All Code; `MapLevelViewModel` adds expand and collapse; `ComponentLevelViewModel` opens build
  units, generates code, shows external packages and code lines, and offers to generate after add or
  a code path change; add a `CodeLevelViewModel` row; `MapBoxViewModel` swaps `IsExternal` for
  `Ownership` and adds kind label, shape, children, expand state and status; `MapLineViewModel`
  adds `Count` and `Mismatch`.
- **Dialog view models**: `BuildUnitDialogViewModel` adds `LanguageAdapters` and
  `SelectedAdapter`.
- **External packages**: add "Roslyn (`Microsoft.CodeAnalysis.CSharp.Workspaces`,
  `Microsoft.CodeAnalysis.Workspaces.MSBuild`) and `Microsoft.Build.Locator`, used only by
  `VizArchitect.CodePort.Net`, with versions in `Directory.Packages.props`."

## `components/vizarchitect-app-desktop/component-diagram.md`

**Static View**: add

```text
subgraph PORT["VizArchitect.CodePort  (src/Core/VizArchitect.CodePort)"]
  CodePort["ICodeAdapter\nCodeReadResult, CodeNodeInfo, ..."]
end
subgraph NET["VizArchitect.CodePort.Net  (src/Adapters/VizArchitect.CodePort.Net)"]
  CSharp["CSharpCodeAdapter\nProjectLoader, SymbolReader, CallFinder"]
end
UserCode[("The user's code\n.csproj + .cs, read only")]
```

and in `CORE` add `Generating["Generating\nCodeGeneration"]` and
`CodeMaps["CodeMaps\nCodeMapBuilder"]`, with arrows `Composition -->|"AddCSharpCodeAdapter"| CSharp`,
`Adapters --> Generating`, `Adapters --> CodeMaps`, `Generating -->|"via ICodeAdapter"| CodePort`,
`CSharp -.->|"implements"| CodePort`, `CSharp -->|"read on Generate / Refresh"| UserCode`, and the
`MainVm` label adds "GenerateCode, CodeMapFor". The `SystemFolder` node adds `code/*.json,
external-packages/*.json`. Caveats: add "The app references `VizArchitect.CodePort.Net` only for
`AddCSharpCodeAdapter`; all work with the adapter goes through Core."

## `components/vizarchitect-app-desktop/README.md`

**At a Glance** table, add rows:

| Layer folder | Holds |
|---|---|
| `VizArchitect.CodePort` (separate module) | The language-neutral port Core reads code through: `ICodeAdapter` and the read result records. |
| `VizArchitect.CodePort.Net` (separate module) | The C# adapter (Roslyn, MSBuild). The app references it only to call `AddCSharpCodeAdapter`. |
