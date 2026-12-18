# VizArchitect.CodePort.Net Development Conventions

Applies on top of [Code Style](../../conventions/code-style.md),
[C# Code Style](../../conventions/csharp-code-style.md) and
[Service Architecture](../../conventions/service-architecture.md) — those still govern general C#
style and the rules for adding projects. This doc covers what's specific to
`VizArchitect.CodePort.Net` (`src/Adapters/VizArchitect.CodePort.Net`), the C# language adapter:
`CSharpCodeAdapter` implements [VizArchitect.CodePort](VizArchitect.CodePort.md)'s `ICodeAdapter`
by loading a `.csproj` with MSBuild and reading it with Roslyn. Core reaches it only through the
port; the desktop app references it only to call `AddCSharpCodeAdapter` at startup. Why it's a
separate module, and why it uses an MSBuild workspace, is in decisions
[D1](../../../specs/007-build-unit-code-map/architecture/decisions/new-projects/question.md) and
[D2](../../../specs/007-build-unit-code-map/architecture/decisions/project-loading/question.md) of
request 007.

The project file (`VizArchitect.CodePort.Net.csproj`) references `VizArchitect.CodePort` and these
external NuGet packages, with versions in `Directory.Packages.props`:
`Microsoft.CodeAnalysis.CSharp.Workspaces` and `Microsoft.CodeAnalysis.Workspaces.MSBuild`
(Roslyn, [dotnet/roslyn](https://github.com/dotnet/roslyn)), and
`Microsoft.Extensions.DependencyInjection.Abstractions` (for `AddCSharpCodeAdapter`). It doesn't use
`Microsoft.Build.Locator`: `MSBuildWorkspace` runs MSBuild in its own build host process and finds
the installed .NET SDK itself (see task T002 in
[request 007's tasks](../../../specs/007-build-unit-code-map/tasks.md)).

## Project layout

- **The project root** — every type is in the root folder and the `VizArchitect.CodePort.Net`
  namespace. Only `CSharpCodeAdapter`, `CSharpPlanningHelp` (C# planning help: kinds, details and planned
  keys), `CSharpKindLabels` and `ServiceCollectionExtensions` are public; everything else is `internal`.
- **Entry and loading** — `CSharpCodeAdapter` (checks the path, loads, reads), `ProjectLoader`
  (opens the project and compiles it with `MSBuildWorkspace`, a new one per read, so several reads
  can run at once; the `CancellationToken` goes to `OpenProjectAsync` and `GetCompilationAsync`,
  and `ReadProgress` checks it between members) and `LoadedProject` (the project and
  compilation, or why it couldn't be loaded).
- **Reading** — `ProjectReader` runs one read: `SymbolReader` (public and internal nodes and both parents),
  `CallFinder` ("calls" links) and `InheritanceFinder` ("inherits" and "implements" links), which
  place far ends with `TargetResolver` and `PackageLocation`; and `FlowReader` (each shown
  member's flow), with `StatementSteps` (statements and expressions to steps, split over partial
  files by kind), `HelperInliner` (a hidden helper's steps in line where it's called, each helper
  once per path), `InnerFunctions` (lambdas, local functions and query expressions as inner
  functions named after their declaring member), `FlowStepKeys` (step keys from their place in the
  member, such as `2.0.1`) and `FlowLabels` (the words branches and exits are labeled with).
  `UsedMembers` (which member a piece of code uses) and `MemberCode` (a member's body) are shared
  by `CallFinder` and the flows, so both count the same uses. `SymbolReader.ShownMembersOf` (a
  type's shown members) is shared by `SymbolReader`, `CallFinder` and `FlowReader`, and
  `ReadProgress` reports a read's stages and members through the `IProgress` passed to `Read`.
- **Small helpers** — `CodeKeys` (node keys), `Visibility` (which symbols show), `NodeNames`
  (names shown, and `ProgressNameOf`, a member's `Type.Member` name for progress), `MemberDetails`
  (a member's `parameters` lines and `returnType`, in `PlannedParameter`'s form, for
  `SymbolReader.MemberNode`), `NodeCollector` (nodes by key, first one wins) and `CSharpKindLabels` (the «…»
  labels).
- **Planning** — `CSharpPlanningHelp` (its member details, `parameters` and `returnType`, are both
  signature fields) with the helpers for code that isn't written yet:
  `PlannedParameter` (one typed parameter line), `PlannedTypes` (a typed type in its
  documentation-comment-ID and shown forms), `KnownTypeNames` and `PlannedTypeScope` (where a typed
  type's short name is looked up), `PlannedOperator` (operator symbols and metadata names)
  and `PlannedNames` (planned names in `NodeNames`' form).

Consumers depend on `ICodeAdapter`, never on `CSharpCodeAdapter`: Core gets every registered
adapter from dependency injection.

## Unreadable code becomes a problem text, never an exception

Every way a read can fail becomes `CodeReadResult.WithProblem(...)` with a message written for the
user, kept as a constant: a missing file, a file that isn't a project, a project that isn't C#
(`CSharpCodeAdapter.NotFoundFormat`, `NotAProjectFormat`, `NotCSharpFormat`), and anything MSBuild
can't load (`CannotLoadFormat`, which tells the user to check the SDK and the restore).
`ProjectLoader.Load` turns every failure from loading, except cancellation, into the load's
problem: loading calls into Roslyn and MSBuild, whose failure types aren't documented. Among them
are a missing build host (a plain `Exception`) and no `dotnet` to start it (a `Win32Exception`).
The exception's message goes into the problem text. Warnings
never stop a read: it loads with warnings-as-errors switched off (`TreatWarningsAsErrors`,
`WarningsAsErrors`, `MSBuildTreatWarningsAsErrors`, `MSBuildWarningsAsErrors`,
`CodeAnalysisTreatWarningsAsErrors`), since a read never produces a build, and because the
workspace reports MSBuild's warnings as `Failure` diagnostics too, a `Failure` about the project
itself is a problem only when MSBuild never got as far as compiling: the project resolved no
references at all. Diagnostics about other projects don't stop the read. The sample projects
`WarningsAsErrors` and `ErrorWhileLoading` test both sides.

## Only public and internal code is shown, and calls through hidden code are credited to shown callers

`Visibility.IsShown` decides what becomes a node: written in the code (not compiler-made), not a
property or event accessor, and public or internal along with every type holding it. Internal code
is shown just as public code is for now, but `Visibility` names the two accessibilities apart, so
internal code can be treated differently later without hunting for the rule. Private, protected
and `protected internal` code is hidden. `CallFinder` follows uses
of hidden members of the same project instead of stopping at them, visiting each once, so what a
private helper calls is credited to every shown member that reaches it, and private members
calling each other end. Members the compiler made (such as a default constructor) aren't link
targets, since they have no node.

## Flows follow the code as written

`if` chains, `switch` statements and expressions, `?:`, `?.`, `??` and `??=` are decisions with
one labeled branch per condition or case (the condition text as written, or `else` / `default`);
`&&` and `||` aren't. `for`, `foreach`, `while` and `do` are loops; `try` is a try block with its
normal path, each catch and the `finally`; `return`, `throw` and `break` are exits. A call to an
interface or overridable member is an ordinary member use; Core works out its implementations.
Only methods, operators and properties or indexers with code have flows; constructors and
auto-properties don't.

## Keys and names

- Namespaces, types and members are keyed by Roslyn's documentation comment ID of the original
  definition (`CodeKeys.Of`), such as `M:Calls.Store.Save`; folders and files by their path inside
  the project with `/` and a `folder:` / `file:` prefix (`CodeKeys.OfFolder`, `OfFile`).
- Names shown come from `NodeNames`: a type's own name, a method's or indexer's name with its
  parameter types (so overloads can be told apart), and other members' plain names.
- Every member read carries its `parameters` (one `[this|ref|out|in|params ]type name[ = default]`
  line each, types as `NodeNames` shows them; none when it has no parameters) and `returnType` (its
  return type or type; none for a constructor, a method returning `void` or an enum value),
  named by `CSharpPlanningHelp`'s field constants (`MemberDetails`). Each line must parse with
  `PlannedParameter.Parse`, and a member's details must give back its name and key through
  `CSharpPlanningHelp.NameFor` and `KeyFor` (`CSharpPlanningHelpTests`), except for members of
  generic types, whose own type parameters a planned key can't tell from type names.
- Labels come from `CSharpKindLabels.Of`, as constants such as `«abstract class»`, `«record»`,
  `«enum value»`.
- `CodeKeys.For(parent, kind, kindLabel, name, parameters, returnType)` makes a planned item's
  doc-comment ID, so it matches the key the adapter reads once the code is written: generic arity
  (`Box`1`, `Map``1`), method type parameters as ``` ``0 ```, `@` for `ref` / `out` / `in`, arrays,
  `System.Nullable{…}` for nullable value types, `op_` names for operators, and `~` and the return
  type for conversions. An unqualified type name is looked up in this order: built-in types; a type
  the system already has, written or planned (`KnownTypeNames`: the one in the member's type's
  namespace, otherwise the only one); well-known types (`PlannedTypes`); and last, the namespace of
  the member's type. `PlannedNames` gives the matching name the map shows
  (`Pay(string, int)`), and a name read back from the map is planned again from the part before
  `(`.

## Each node gets both parents

`SymbolReader` gives every node a namespace parent and a folder parent. A type's namespace parent is
its namespace (the chain of namespaces is added as nodes) and its folder parent is the file it's
written in (with the folder chain added); a nested type has its holding type as both, and a member
has its type as both. A type split over several files goes under the first of them by path order.
`SymbolReader.AddNamespaceChain` and `MemberNode` are shared with `TargetResolver` for package
nodes. `SymbolReader` also gives each type and member its `Spot`: the type's first file by path
order and the line of its name there, and a member's own file and line. Its natural grouping
(`CSharpCodeAdapter.NaturalGrouping`) is by namespace.

## Far ends are placed by assembly

`TargetResolver.Locate` places a link's far end by the symbol's assembly: the project read, another
project of the loaded solution (matched by assembly name, reported by its project file path), or a
package. A package is worked out from the referenced assembly's file path by `PackageLocation`:
`…/<id>/<version>/lib/…` is a NuGet package (its name as written read from the `.nuspec`), and
`…/packs/<pack>/<version>/ref/…` is a platform reference pack, where each assembly is its own
platform library named after the assembly. A reference pack restored into the NuGet package folder
instead (as some SDK installs do) is told apart by its `<version>/data/FrameworkList.xml`. Each package keeps only the nodes touched (the member, its
types and its namespaces).

## Progress follows the stages

`CSharpCodeAdapter.Read` reports Loading project before it checks the path and loads.
`ProjectLoader` reports `ProjectsFound`, from the loaded project's references, right after the
project is opened and before it compiles.
`ProjectReader` counts the shown members up front (every shown member of every shown type), then
reports Reading members, Finding calls, Finding inheritance (its start only, since it goes type by
type) and Reading method flows, each with that member total, and `SymbolReader`, `CallFinder` and
`FlowReader` report each shown member as they reach it, numbered within the stage. Reading method
flows reaches every shown member, with code or not, so every member-by-member stage has the same
total.

## Registration

`ServiceCollectionExtensions.AddCSharpCodeAdapter` registers `CSharpCodeAdapter` as an
`ICodeAdapter` single shared instance, and `CSharpPlanningHelp` as an `ICodePlanningHelp` with the
adapter's ID. The desktop app calls it in `App.CreateMainWindow` before
`AddVizArchitectCore`, next to `AddTypeScriptCodeAdapter`.
`CSharpCodeAdapter.ProjectOf` returns the path unchanged: a C# project is its `.csproj`.

## Testing

- Integration tests in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`, part of the
  [Integration Tests](../test-suites/integration-tests/README.md) suite: `CSharpCodeAdapterTests`
  reads real sample projects (and checks the progress a read of the `Calls` sample reports), `AddCSharpCodeAdapterTests` checks the registration, and
  `CSharpPlanningHelpTests` checks planned keys and names against `PlannedOverloads`, a sample of
  overloads, operators and generics. `CSharpFlowTests` reads the `Flows` sample: each step kind,
  helpers in line, inner functions and step keys.
  `NoDotnetTests` reads a sample with `PATH` pointing at an empty folder, so the build host's
  `dotnet` can't be found, and checks the read gives the "couldn't be loaded" problem. Because it
  changes the process environment, it's in `ProcessEnvironmentCollection`, which runs on its own
  after the parallel tests.
- Sample projects live in `TestProjects/<case>/`, one per case, copied to the output folder and
  kept apart from the repo's build settings by their own `Directory.Build.props`,
  `Directory.Build.targets` and `Directory.Packages.props`. Add a new case there rather than
  building code in a test.
- `SampleProjectsFixture` restores the sample projects once per run (a collection fixture shared
  through `[Collection(SampleProjectsCollection.Name)]`); use `samples.PathOf("<case>/<file>")` for
  paths. The tests need the .NET SDK and, for the first restore, a network or package cache.
