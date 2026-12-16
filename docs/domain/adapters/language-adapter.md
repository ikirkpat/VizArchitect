# Language Adapter

A language adapter is the part of the product that reads one language's code. The user picks one
for each [Build Unit](../map/build-unit.md) when adding or editing it. When the user generates or
refreshes that build unit, its adapter reads the build unit's code from inside the system's
[Code Location](../storage/code-location.md) and fills in the levels below it: its
[namespaces](../map/code/namespace.md) and [code folders](../map/code/code-folder.md) (each map window
shows one grouping or the other), [code files](../map/code/code-file.md), public and internal [types](../map/code/type.md)
and [members](../map/code/member.md), and the "calls", "inherits" and "implements"
[Integrations](../integration/integration.md) between them. It also notes where each type and
member is written: its file and the line where it's declared. It also reads the body of each
method, property with code and operator into its
[Method Flow](../map/code/flow/method-flow.md): its member uses in the order they're written, its
decisions, loops, try blocks and exits, and its inner functions. It also reports the other projects the
code refers to and the outside code it uses, which become other build units and
[External Packages](../map/external-package.md). The C# and TypeScript adapters ship with the
app. Adapters only read code; they never change it.

**Also known as:** "adapter" for short. `ICodeAdapter` in the code; the C# one is
`CSharpCodeAdapter`, with the ID `csharp` and the name "C#"; the TypeScript one is
`TypeScriptCodeAdapter`, with the ID `typescript` and the name "TypeScript". "Language adapter (reads the code)" in
the build unit dialogs.

**Rules:**
- Each build unit has at most one language adapter, picked by the user. A build unit with no
  adapter ("None") can't be generated and has nothing below it.
- Different build units in one system can use different adapters.
- An adapter reads code only when the user asks to generate or refresh a build unit.
- The C# adapter reads only C# project files (`.csproj`). A code path that isn't there, isn't a
  project file, or isn't a C# project is refused with a reason the user can read, and nothing is
  generated.
- The C# adapter loads the project the way a build would, using the .NET SDK installed on the
  machine, which it finds by itself. If the project can't be loaded, the user is told to check the
  .NET SDK is installed and the project has been restored.
- The TypeScript adapter's code path is a folder, a `package.json` or a TypeScript project file
  (`tsconfig.json`). It reads them together with the project files they point at inside the build
  unit's folder, as one build unit. A path that isn't one of these, or a folder holding no
  TypeScript project, is refused with a reason the user can read.
- The TypeScript adapter needs Node.js installed and the project's packages installed (such as
  with `npm install`); if either is missing, the user is told to check them. It reads with its own
  TypeScript compiler, whatever version the project uses.
- The TypeScript adapter reads every file the project includes: tests, stories, generated,
  JavaScript and declaration files too. Each file that exports anything is a
  [Module](../map/code/module.md). Public means exported from its file, plus class members not
  marked `private` or `protected`. Rendering a component in JSX is a call.
- The TypeScript adapter's links to other build units come from project references, workspace
  packages and imports of files outside the build unit's folder. Its platform libraries are the
  language's, the browser's and Node's built-ins.
- Only public and internal types and members are read: ones whose holding types are public or
  internal too and that are written in the code, not made by the compiler. For now, internal code
  is read and shown just as public code is; the C# adapter keeps the two apart so that can change.
- From outside code (packages and the platform's own libraries), only the types and members the
  build unit's code touches are kept, with their types and namespaces.
- A build unit whose adapter isn't installed can't be generated.
- Only uses of public and internal members are noted as member uses. A private or protected
  helper's steps are noted in line where it's called.
- A use of an external member is noted, but the external member's own code isn't read.
- `&&` and `||` aren't read as decisions, except straight inside TypeScript JSX.
- A call to an interface or overridable method is read as a use of that method; the method flow
  shows it as a decision over every implementation the system knows of.
- Each language has a natural grouping, by namespace for C# and by folder for TypeScript. A map window starts grouped that way
  when every build unit's language agrees, and by namespace otherwise. The command-line app shows
  code that way unless a command asks for the other.

**Watch out:** the product notes expect an adapter to also give planning help in its language
(Q9), to try the other installed adapters on a dependency it can't read (Q47), and to be written by
people outside the team (Q8). Planning help is built for both adapters; the other two aren't yet.

**In code:**

- **Domain** — the contract is `ICodeAdapter` (`src/Core/VizArchitect.CodePort/ICodeAdapter.cs`),
  which returns a `CodeReadResult` (`src/Core/VizArchitect.CodePort/CodeReadResult.cs`) of
  `CodeNodeInfo`, `CodeLinkInfo` and `CodePackageInfo`; where a type or member is written is a
  `CodeSpotInfo` (`src/Core/VizArchitect.CodePort/CodeSpotInfo.cs`). The C# adapter is `CSharpCodeAdapter`
  (`src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs`), loading projects with
  `ProjectLoader` and reading them with `ProjectReader` and `SymbolReader`
  (`src/Adapters/VizArchitect.CodePort.Net/`). The TypeScript adapter is `TypeScriptCodeAdapter`
  (`src/Adapters/VizArchitect.CodePort.TypeScript/TypeScriptCodeAdapter.cs`), which starts a Node.js
  reader (`src/Adapters/VizArchitect.CodePort.TypeScript/reader/`). The build unit's pick is `BuildUnit.LanguageAdapterId`
  (`src/Core/VizArchitect.Core/Systems/BuildUnit.cs`); `CodeGeneration` and `GenerationRun`
  (`src/Core/VizArchitect.Core/Generating/`) call the adapters.
- **Data** — the adapter's ID, as `languageAdapter` in the build unit's
  `build-units/<component-id>.<build-unit-id>.json` (`BuildUnitFileDocument`,
  `src/Core/VizArchitect.Core/Storage/BuildUnitFileDocument.cs`).
- **UI** — the "Language adapter (reads the code)" picker in the "Add build unit" and "Edit build
  unit" dialogs (`LanguageAdapterChoice`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/LanguageAdapterChoice.cs`, with wording in
  `DialogText`, `src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`).
- **API** — `LanguageAdapterDto` and `IOpenSystem.LanguageAdapters`
  (`src/Core/VizArchitect.Core.Api/`).

**Related:**

- **reads** [Build Unit](../map/build-unit.md) — each build unit the user picked it for
- **reads from** [Code Location](../storage/code-location.md) — the build unit's code path inside it
- **finds** [Namespace](../map/code/namespace.md), [Code Folder](../map/code/code-folder.md),
  [Code File](../map/code/code-file.md), [Type](../map/code/type.md) and
  [Member](../map/code/member.md)
- **finds** [Module](../map/code/module.md) — TypeScript only
- **finds** [Integration](../integration/integration.md) — the "calls", "inherits" and
  "implements" links, and "source reference" links between build units
- **finds** [External Package](../map/external-package.md) — the outside code the build unit uses
- **finds** [Member Use](../map/code/flow/member-use.md)
- **finds** [Decision](../map/code/flow/decision.md)
- **finds** [Loop](../map/code/flow/loop.md)
- **finds** [Try Block](../map/code/flow/try-block.md)
- **finds** [Exit](../map/code/flow/exit.md)
- **finds** [Inner Function](../map/code/flow/inner-function.md)

**Sources:** [Request 015](../../../specs/015-method-flow-diagram/request.md), [Request 007](../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../product/discovery/general.md), [Design notes](../../product/design-notes.md),
[Request 023](../../../specs/023-typescript-adapter/request.md),
`src/Core/VizArchitect.CodePort/`, `src/Adapters/VizArchitect.CodePort.Net/`,
`src/Adapters/VizArchitect.CodePort.TypeScript/`,
`src/Core/VizArchitect.Core/Generating/`, `src/Core/VizArchitect.Core/Systems/BuildUnit.cs`,
`src/Core/VizArchitect.Core/Storage/BuildUnitFileDocument.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/LanguageAdapterChoice.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`, `src/Core/VizArchitect.Core.Api/`
