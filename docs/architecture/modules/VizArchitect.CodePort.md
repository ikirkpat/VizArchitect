# VizArchitect.CodePort Development Conventions

Applies on top of [Code Style](../../conventions/code-style.md),
[C# Code Style](../../conventions/csharp-code-style.md) and
[Service Architecture](../../conventions/service-architecture.md) — those still govern general C#
style and the rules for adding projects. This doc covers what's specific to `VizArchitect.CodePort`
(`src/Core/VizArchitect.CodePort`), the language-neutral port Core reads code through: the
`ICodeAdapter` interface a language adapter implements, and the records a read hands back.
[VizArchitect.Core](VizArchitect.Core.md) calls it (in `Generating/`), and
[VizArchitect.CodePort.Net](VizArchitect.CodePort.Net.md) implements it for C# and
[VizArchitect.CodePort.TypeScript](VizArchitect.CodePort.TypeScript.md) for TypeScript. Why it's a separate
module is in [decision D1 of request 007](../../../specs/007-build-unit-code-map/architecture/decisions/new-projects/question.md).

The project file (`VizArchitect.CodePort.csproj`) references only
[VizArchitect.Domain.Common](VizArchitect.Domain.Common.md), for `ItemId`, `CodeKey`,
`CodeNodeKind`, `FlowNodeKind` and `GenerationStage`. It references no NuGet packages.

## Project layout

- **The project root** — every type is in the root folder and the `VizArchitect.CodePort`
  namespace: the port `ICodeAdapter.cs`, the read result `CodeReadResult.cs` and the records it
  holds (`CodeNodeInfo.cs`, `CodeLinkInfo.cs`, `CodeTargetInfo.cs`, `CodePackageInfo.cs`, `CodeSpotInfo.cs`,
  `CodeFlowInfo.cs`, `CodeStepInfo.cs`, `CodeBranchInfo.cs`), the progress report
  `CodeReadProgress.cs`, and the `CodeLinkKind.cs` enum; and the planning port `ICodePlanningHelp.cs` with the records it gives
  (`CodePlanningInfo.cs`, `CodeKindHelp.cs`, `CodeDetailField.cs`). `CodeNodeInfo.Details` (optional)
  is a member's details in its language's planning-help fields, read from the code, so a member
  from the code can be planned from them.

Core depends on this module only through `ICodeAdapter`, and never names an adapter class: it
receives every registered `ICodeAdapter` from dependency injection (see `SystemSessionsApi` and
`OpenSystemApi` in Core's `ApiAdapters/`). Nothing in this module knows about any language.

## The ports only read and describe; Core decides

`ICodeAdapter.Read(projectFilePath)` reads one project and hands back what it found. Everything
else — which build units to read, matching a referenced project to a build unit, adding build units,
saving — is Core's (`Generating/GenerationRun.cs`). An adapter keeps no state about the system.
`ICodeAdapter.NaturalGrouping` (a `CodeGrouping`) says how the language's code is normally
organized; Core decides what to do with it. `ICodeAdapter.ProjectOf(fullPath)` says which path
stands for a project, so Core can tell that two code paths (such as a folder and the
`package.json` in it) are the same project. It's a pure function of the path; Core does the
matching.

```csharp
Task<CodeReadResult> Read(string projectFilePath, IProgress<CodeReadProgress> progress, CancellationToken cancel);
```

Core may call it for several projects at once, so an adapter must keep no state between reads. A
cancelled read stops early by throwing `OperationCanceledException`.

While it reads, an adapter reports its progress: each `GenerationStage` (from Domain.Common) as it
starts it, with how many members it goes through (0 for a stage that doesn't go member by member),
and each member as it reaches it, named `Type.Member`. It reports on the thread it reads on, in
order. As soon as it knows them, and at most once, it reports the projects the code references with
`CodeReadProgress.ProjectsFound(paths)`: the same paths its result's `ProjectReferences` will hold,
or those it knows so far. It's only a fact about the code; Core decides what to do with it. An
adapter that never sends it still works.

`ICodePlanningHelp` describes what can be planned in a language (each `CodeNodeKind`'s labels and
detail fields, each detail field saying whether it's part of a member's signature
(`CodeDetailField.IsSignature`), so a plan's change to it marks the member's callers), makes the key a planned item will have (`KeyFor`, given the keys of every type the
system already has so a type named in its details can be found), and the name the map will show
for it (`NameFor`, such as a method's name with its parameter types). It's matched to an `ICodeAdapter` by
`AdapterId`; a language may have none. It never changes code.

## Unreadable code is a result, not an exception

`Read` never throws for code that can't be read: it returns `CodeReadResult.WithProblem(text)`,
with a message written for the user, and nothing else filled in (`CodeReadResult.cs`). Core saves
that text as the build unit's "code not found" reason. Document a new failure the same way rather
than throwing.

## Results are language-neutral records

Every type that crosses the port is a `sealed record` with positional parameters, each documented
with a `<param>` tag (`CodeNodeInfo.cs`, `CodeLinkInfo.cs`, `CodeTargetInfo.cs`,
`CodePackageInfo.cs`). A node's kind is Domain.Common's neutral `CodeNodeKind` (namespace, folder,
file, type, member), which decides its place in each grouping and its points; the language's own
word for it goes in `KindLabel` (such as «record»), which Core only shows. A node names both of its
parents (`NamespaceParent`, `FolderParent`), so one tree serves both groupings. Nodes are named by
`CodeKey`, an opaque string the adapter makes and only it reads. A type or member names where it's
written (`Spot`, a `CodeSpotInfo`: the file's full path and the 1-based line of its name); for a
type split over several files, the first by path order, the same file its folder parent is. Other
nodes have none.

A link's far end says where it is (`CodeTargetInfo`): in the project read (neither `ProjectPath`
nor `PackageKey` set), in another project (`ProjectPath`, the full path of a project file, or of a folder for a language
whose projects are folders), or in a package
(`PackageKey`, `name@version` in lower case). Results hold only public nodes, and a package holds
only the nodes the project touches.

A read also hands back one `CodeFlowInfo` per shown member with code: its steps in written order,
each a `CodeStepInfo` of a neutral `FlowNodeKind` (member use, decision, loop, try block, exit,
inner function) with a key the adapter makes from its place in the code, its line, its text (a
condition or an exit's keyword), an inner function's name, the member it uses (placed by
`CodeTargetInfo`, as a link's far end is), and its branches (`CodeBranchInfo`, with a label). Only
uses of shown members (or members in another project or a package) are steps; what a hidden
helper does is put in line where it's called.

## Testing

- The module has no logic and no tests of its own.
- Core's use of the port is unit tested with the hand-written `FakeCodeAdapter`
  (`tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeAdapter.cs`), which hands back scripted
  `CodeReadResult`s per path, reports scripted progress per path (projects found included), can hold a read open, and gives scripted `ProjectOf` answers.
- The C# and TypeScript implementations are integration tested against sample projects in
  `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` and
  `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`. See
  [Integration Tests](../test-suites/integration-tests/README.md).
