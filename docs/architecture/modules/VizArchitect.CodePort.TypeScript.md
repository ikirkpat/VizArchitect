# VizArchitect.CodePort.TypeScript Development Conventions

Applies on top of [Code Style](../../conventions/code-style.md),
[C# Code Style](../../conventions/csharp-code-style.md) (the .NET side),
[TypeScript Code Style](../../conventions/typescript-code-style.md) (the reader in `reader/src/`)
and [Service Architecture](../../conventions/service-architecture.md) — those still govern general
style and the rules for adding projects. This doc covers what's specific to
`VizArchitect.CodePort.TypeScript` (`src/Adapters/VizArchitect.CodePort.TypeScript`), the
TypeScript language adapter: `TypeScriptCodeAdapter` implements
[VizArchitect.CodePort](VizArchitect.CodePort.md)'s `ICodeAdapter` by starting a Node.js helper,
the **reader**, which reads the project with the TypeScript compiler and answers in JSON lines.
Core reaches it only through the port; the apps reference it only to call
`AddTypeScriptCodeAdapter` at startup. It sits beside the C# adapter,
[VizArchitect.CodePort.Net](VizArchitect.CodePort.Net.md), and follows the same reading rules
wherever TypeScript allows. The choices behind it are request 023's decisions:
[D1 new projects](../../../specs/023-typescript-adapter/architecture/decisions/new-projects/question.md),
[D2 a Node helper](../../../specs/023-typescript-adapter/architecture/decisions/reading-engine/question.md),
[D3 our own compiler](../../../specs/023-typescript-adapter/architecture/decisions/compiler-version/question.md),
[D4 the reader in TypeScript](../../../specs/023-typescript-adapter/architecture/decisions/reader-source/question.md),
[D5 the rules in Node](../../../specs/023-typescript-adapter/architecture/decisions/rules-split/question.md),
[D6 mirrored folders](../../../specs/023-typescript-adapter/architecture/decisions/namespace-grouping/question.md)
and [D7 matching linked projects](../../../specs/023-typescript-adapter/architecture/decisions/linked-build-units/question.md).

The project file (`VizArchitect.CodePort.TypeScript.csproj`) references `VizArchitect.CodePort`
and one external NuGet package, `Microsoft.Extensions.DependencyInjection.Abstractions` (for
`AddTypeScriptCodeAdapter`), with its version in `Directory.Packages.props`. The reader's own
packages are npm dev dependencies pinned in `reader/package.json` and `reader/package-lock.json`:
`typescript` 6.0.3 (the compiler, [microsoft/TypeScript](https://github.com/microsoft/TypeScript)),
`esbuild` (the bundler) and `@types/node`. Nothing from npm is loaded at run time: the compiler is
bundled into the reader.

## Project layout

- **The project root (.NET)** — every C# type is in the root folder and the
  `VizArchitect.CodePort.TypeScript` namespace. Only `TypeScriptCodeAdapter`,
  `TypeScriptPlanningHelp`, `TypeScriptKindLabels` and `ServiceCollectionExtensions` are public;
  everything else is `internal`.
  - `TypeScriptCodeAdapter` reports Loading project, checks the path with `ProjectPath`, then runs
    `NodeReader`. Its `ProjectOf` is `ProjectPath.FolderOf`.
  - `ProjectPath` checks a code path (a folder holding a `tsconfig.json` or `package.json`, a
    `package.json`, or a `tsconfig*.json`) and gives the project folder a path stands for.
  - `NodeReader` starts `node typescript-reader/reader.js <path>` from `AppContext.BaseDirectory`
    and hands each line of its standard output to `ReaderOutput`, which passes progress on and
    keeps the result. `ReaderJson` holds the records the lines are read into.
  - `TypeScriptCodeKeys`, `TypeScriptParameters` and `TypeScriptPlanningHelp` make a planned item's
    key and name (see [Keys and names](#keys-and-names)).
- **`reader/`** — the reader, a Node.js program written in TypeScript: `package.json`,
  `package-lock.json`, `tsconfig.json`, and its modules in `reader/src/`. `main.ts` is the entry;
  every other module exports functions or classes and never writes output.
  - Loading: `projectLoader.ts` (finds the tsconfigs and builds the compiler program) and
    `installedPackages.ts` (a `package.json` dependency that isn't installed).
  - Reading: `projectReader.ts` runs one read: `symbolReader.ts` (nodes and both parents, with
    `visibility.ts`, `typeMembers.ts`, `nodeNames.ts`, `memberDetails.ts`, `kindLabels.ts` and
    `codeKeys.ts`), `callFinder.ts` and `inheritanceFinder.ts` (links), which place far ends with
    `targetResolver.ts`, `externalNodes.ts`, `declarationPlace.ts`, `packageLocation.ts`,
    `projectLinks.ts` and `importPaths.ts`; and `flowReader.ts` (each shown member's flow), with
    `statementSteps.ts` (code to steps), `jsxSteps.ts`, `arrayLoops.ts`, `helperInliner.ts`,
    `innerFunctions.ts`, `flowStepKeys.ts` and `flowLabels.ts`. `usedMembers.ts` and
    `memberCode.ts` are shared by `callFinder.ts` and the flows, so both count the same uses.
    `readProgress.ts` reports the stages and members.
  - Output: `output.ts` holds the JSON shapes and the only functions that write lines.
- **`reader/dist/` and `reader/node_modules/`** — made by the build, ignored by git and left out of
  the C# project's items.

The two sides meet only at the JSON lines. Consumers depend on `ICodeAdapter`, never on
`TypeScriptCodeAdapter`: Core gets every registered adapter from dependency injection.

## The build bundles the reader and ships it beside the app

Three MSBuild targets in the project file build the reader on every .NET build that needs it:
`InstallReaderPackages` (`npm ci` when the lock file changes), `BuildReader` (`tsc --noEmit` to
type-check, then `esbuild` to bundle `reader/src/main.ts` and the compiler into one
`reader/dist/reader.js`, when a source changes) and `ShipReader` (copies `reader.js`, and the
compiler's `lib.*.d.ts` files it looks for beside the script it runs from, to
`typescript-reader/` in the output and publish folders). `src/Apps/Directory.Build.targets` keeps
`typescript-reader/` as real files beside a single-file app. So building the solution needs
Node.js and npm; running the app needs only Node.js, and only to read TypeScript.

## The reader speaks in JSON lines; only `main.ts` writes them

Each line the reader writes is one JSON object: `{"progress": …}` for a stage or member reached,
then either `{"result": {nodes, links, projectReferences, packages, flows}}` or
`{"problem": "…"}`. The shapes in `output.ts` mirror the port's records, so `ReaderOutput` reads
them straight into `CodeReadResult` (enums as their names). A module that needs to report takes a
function from `main.ts` (as `ReadProgress` does) rather than writing itself, so standard output
never holds anything but these lines.

## The reader writes the records; .NET only checks paths and passes them on

Every reading rule (what's shown, keys, names, links, flows) lives in the reader (D5).
`TypeScriptCodeAdapter` doesn't rework what comes back. The one rule both sides hold is the key
format, since planning makes keys in .NET (`TypeScriptCodeKeys`) that must match the reader's
(`codeKeys.ts`); `TypeScriptPlanningHelpTests` checks they agree on every member of two samples.

## Our own compiler reads every project

The reader always uses its bundled TypeScript 6.0.3, never the project's own `typescript` package
(D3), so any project reads the same way whatever TypeScript it's written for. It loads with
`ignoreDeprecations: "6.0"`, `allowJs` and `noEmit`, and ignores the compiler's diagnostics: a read
never produces a build, and type errors don't stop it. `projectLoader.ts` reads the given
tsconfig, or the folder's, plus the tsconfigs it references inside the folder (so a solution-style
tsconfig with only `references` reads all its parts), and takes the compiler options from the one
with the most files. A folder with only a `package.json` reads every file in it.

## Unreadable code becomes a problem text, never an exception

Every way a read can fail becomes `CodeReadResult.WithProblem(...)` with a message written for the
user, kept as a constant in `TypeScriptCodeAdapter`: nothing at the path (`NotFoundFormat`), a file
that isn't a project (`NotAProjectFormat`), a folder with no project (`NoProjectFormat`), no `node`
to start (`NoNodeProblem`, from a `Win32Exception`), and anything the reader couldn't do
(`CannotLoadFormat`, which tells the user to check Node.js and the project's packages). The reader
turns its own failures into a `problem` line, such as packages in `package.json` that aren't
installed; `NodeReader` also turns bad JSON, or an exit with no answer, into `CannotLoadFormat`
with the first line of standard error or the exit code.

## Only exported, non-private code is shown

`visibility.ts` decides what becomes a node: what a file exports (not what it re-exports from
another file), and in a class, interface, enum or type literal every member that isn't `private`,
`protected` or `#private`. Overload bodies are hidden behind their signatures. `callFinder.ts`
follows uses of hidden code in the project instead of stopping at them, visiting each once, so
what a hidden helper uses is credited to every shown member that reaches it. A default export is
named after its declaration, or after its file when it has no name.

## Each node gets both parents, and folders are mirrored as namespaces

Each file is a `«module»` type holding what it exports, under its file and folder chain. Since
TypeScript has no namespaces of its own, every folder and file also gets a namespace-kind copy
(`ns-folder:` and `ns-file:` keys, with the same labels), so grouping by namespace shows the same
tree (D6). A `namespace` declared in code is a `«namespace»` type in its module. The natural
grouping (`TypeScriptCodeAdapter.NaturalGrouping`) is by folder.

## Keys and names

- `codeKeys.ts` makes every key: `folder:` / `file:` / `ns-folder:` / `ns-file:` and a path inside
  the project with `/`; `module:<path>`; `type:<path>#<Qualified.Name>`; and
  `member:<path>#<Owner>.<name>(<parameter types>)`, with no owner for a module's own members.
  Functions, methods and constructors carry their parameter types as written (`...` for a rest
  parameter), so overloads can be told apart; other members don't.
- Names shown come from `nodeNames.ts` in the same form, such as `listStudents(number)`. Labels come
  from `kindLabels.ts` (and `TypeScriptKindLabels` on the .NET side), such as `«module»`,
  `«type alias»`, `«function»`.
- Every member carries its `parameters` (one `name?: type = default` line each) and `returnType`
  (none for `void`, a constructor or an enum value; a property's, field's or constant's type
  otherwise), named by `TypeScriptPlanningHelp`'s field constants. `TypeScriptParameters` reads
  the types back out of those lines for a planned key.

## Far ends are placed by project folder, package and platform library

`targetResolver.ts` places a link's far end: a shown node of this project; hidden code of this
project (followed, not linked); a package; or another project. `packageLocation.ts` works out a
package from the declaring file's path: the last `node_modules/<name>` folder, at the version in
its `package.json`, with `@types/x` counted as `x` at x's installed version. The compiler's own
`lib.dom*` files are the DOM platform library and its other `lib.*` files ECMAScript, both at the
compiler's version; `@types/node` is the Node platform library. `externalNodes.ts` keeps only the
nodes touched, under a module named by its import path or `declare module` name (`globalThis` for
globals). A file outside the project folder and outside `node_modules` belongs to the nearest
folder above it holding a `package.json` or `tsconfig.json` (`projectLinks.ts`), reported as a
project reference by its full path and keyed as that project would key it. Core then matches it to
a build unit through `ProjectOf` (D7).

## Flows follow the code as written, as C#'s do

The step kinds and labels match the C# adapter's (`flowLabels.ts`): `if` chains, `switch`, `?:`,
`?.`, `??` and `??=` are decisions; `for`, `for…of`, `for…in`, `while` and `do` are loops; `try`
is a try block; `return`, `throw` and `break` are exits. TypeScript adds three rules:

- A JSX element is a member use of its component.
- `&&` and `||` written straight inside a JSX expression are decisions (`jsxSteps.ts`); anywhere
  else they aren't.
- A call to an array's own iterating method (`map`, `forEach`, `filter`, `reduce`, `some`, …) with
  a function passed in is a loop over the array holding that function's steps, such as
  `item of items` (`arrayLoops.ts`).

Arrow functions and function expressions are inner functions named after their member
(`member › lambda 1`); a function written inside a function is read where it's called. A hidden
helper's steps are put in line where it's called, once per path (`helperInliner.ts`).

## Progress follows the stages

`TypeScriptCodeAdapter.Read` reports Loading project before it starts the reader. Before Reading
members, the reader writes a `{"projects": […]}` line (from `projectReader.ts`, through
`output.ts`) with the linked projects it knows so far, which the adapter reports as
`ProjectsFound`. A cancelled read kills `node`, and several reads can run at once, each with its
own `node`. The reader counts
the shown members, then reports Reading members, Finding calls, Finding inheritance (its start
only) and Reading method flows, each with that total, and each shown member as it's reached, by
its `Owner.member` name.

## Registration

`ServiceCollectionExtensions.AddTypeScriptCodeAdapter` registers `TypeScriptCodeAdapter` as an
`ICodeAdapter` and `TypeScriptPlanningHelp` as an `ICodePlanningHelp`, each a single shared
instance. Both apps call it next to `AddCSharpCodeAdapter`, before `AddVizArchitectCore`.

## Testing

- Integration tests in `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`, part
  of the [Integration Tests](../test-suites/integration-tests/README.md) suite, run the real
  reader on sample projects: `TypeScriptCodeAdapterTests` (paths, project styles, file kinds,
  missing packages, progress, `ProjectOf`), `TypeScriptLevelsTests` (nodes, spots and details),
  `TypeScriptLinksTests` (calls, inheritance, packages, platform libraries, linked projects),
  `TypeScriptFlowTests` (each step kind, written as an indented outline) and
  `TypeScriptPlanningHelpTests` (planned keys and names against every member read).
  `AddTypeScriptCodeAdapterTests` checks the registration.
- `NoNodeTests` reads with `PATH` pointing at an empty folder and checks the Node.js problem.
  Because it changes the process environment, it's in `ProcessEnvironmentCollection`, which runs
  on its own after the parallel tests.
- Sample projects live in `TestProjects/<case>/`, one per case, each with its own `package.json`
  (and lock file when it has packages). Add a new case there rather than building code in a test.
- `SampleProjectsFixture` runs `npm ci` once per run in each sample with a lock file (a collection
  fixture shared through `[Collection(SampleProjectsCollection.Name)]`); use
  `samples.PathOf("<case>")` for paths. The tests need Node.js, npm and, the first time, a network
  or npm cache.
- To check the reader by hand, run the copy in the test or app output folder
  (`typescript-reader/reader.js`), not `reader/dist/reader.js`: only the output copy has the
  compiler's `lib.*.d.ts` files beside it.

## Known gap: a name declared by both the DOM and Node

When a project has `@types/node` installed, a global both declare (such as `fetch`) resolves to
Node's declaration, so the use is placed in the Node platform library instead of the DOM. It's
noted under task T084 in [request 023's tasks](../../../specs/023-typescript-adapter/tasks.md).
Treat it as known; don't special-case single names.
