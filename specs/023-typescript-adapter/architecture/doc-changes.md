# Architecture doc changes

## New

- Module **VizArchitect.CodePort.TypeScript** (D1):
  `/mich-docs-init-module-architecture "VizArchitect.CodePort.TypeScript" src/Adapters/VizArchitect.CodePort.TypeScript`
  (run it once the module is built; it also adds the module to `modules/README.md` and
  `services.md`). Check the doc it writes covers, in the CodePort.Net doc's shape: the .NET bridge
  and the `reader/` modules; the reader's output lines; problem texts; what's shown (exported,
  not private / protected); modules, re-exports, default exports and the `ns-` copies (D6); flows
  as written (JSX, array iterating methods, `&&` / `||` in JSX); keys and names; far ends placed by
  project folder, package and platform library; progress; and the bundled TypeScript 6.x (D3).
- No new test suite: the new test project joins the existing Integration Tests suite (below).

## Changed

### `services.md`

- **Deployed Services**, `VizArchitect.App.Desktop` and `VizArchitect.App.Cli` rows:
  - Purpose: "reading a build unit's C# code" → "reading a build unit's C# or TypeScript code".
  - Tech Stack: add "Node.js and the TypeScript 6.x compiler bundled into the reader (through
    VizArchitect.CodePort.TypeScript)".
  - Deployment: add "and the TypeScript reader, `typescript-reader/reader.js`, kept as a real file
    beside it by `src/Apps/Directory.Build.targets`; building it needs Node.js and npm".
- **Dev/CI-Only Tooling**, new row:
  `| VizArchitect.CodePort.TypeScript.IntegrationTests | Integration tests of the TypeScript adapter, reading sample TypeScript projects from disk with Node.js after npm installs their packages; no CI pipeline yet | tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests |`
- **Shared Libraries**:
  - `VizArchitect.CodePort` row: add "`ICodeAdapter.ProjectOf`, the path that stands for a project
    when Core matches a linked project to a build unit"; "project files" → "project files or folders".
  - `VizArchitect.CodePort.Net` row: add "`ProjectOf` returns the path unchanged".
  - New row:
    `| VizArchitect.CodePort.TypeScript | The TypeScript language adapter: checks a folder, package.json or tsconfig path, starts the Node reader (typescript-reader/reader.js, built from reader/src with esbuild) with its bundled TypeScript 6.x compiler, turns its progress lines and JSON result into the port's records, and its problems into problem texts; registered with AddTypeScriptCodeAdapter; its natural grouping is by folder, with namespace-kind copies of each folder and file; ProjectOf gives a project's folder; and TypeScriptPlanningHelp (TypeScript kinds and details, and the reader's keys for planned items) | VizArchitect.App.Desktop (for AddTypeScriptCodeAdapter only), VizArchitect.App.Cli (for AddTypeScriptCodeAdapter only), VizArchitect.CodePort.TypeScript.IntegrationTests |`
  - `VizArchitect.Core` row: add "matching a linked project to a build unit through each adapter's
    `ProjectOf`".

### `service-level-diagram.md`

- Node `UserCode`: `.csproj + .cs` → `.csproj + .cs, or tsconfig / package.json + .ts / .tsx / .js`.
- New node: `NodeJs[("Node.js + the project's node_modules\nstarted with the TypeScript reader")]`.
- New arrows: `DesktopApp -.->|"starts node with the TypeScript reader"| NodeJs` and
  `CliApp -.->|"starts node with the TypeScript reader"| NodeJs`.
- Intro sentence: dashed arrows also cover "starting the TypeScript reader".
- **Internal call matrix**, "The user's code" row: "`CSharpCodeAdapter` in
  `VizArchitect.CodePort.Net`" → "`CSharpCodeAdapter` in `VizArchitect.CodePort.Net`, or
  `TypeScriptCodeAdapter` in `VizArchitect.CodePort.TypeScript` through the Node reader".
- Caveat bullet "The app reads the user's code only when …": add "or the TypeScript adapter
  (`VizArchitect.CodePort.TypeScript`), which needs Node.js and the project's packages installed".

### `external-dependencies.md`

- **The user's code**: add "for TypeScript, a folder, `package.json` or `tsconfig.json`, the
  project files it points at inside the build unit's folder, and every file they include. Read by
  `TypeScriptCodeAdapter` (`src/Adapters/VizArchitect.CodePort.TypeScript/`) through the Node
  reader; its integration tests use sample projects in
  `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/TestProjects/`."
- New **External Systems** entry:

  > ### Node.js
  > Node.js on the user's `PATH`, which `NodeReader` starts with the TypeScript reader
  > (`typescript-reader/reader.js` beside the app, with the TypeScript 6.x compiler bundled in) to
  > read a TypeScript build unit. The project's own `typescript` package is never loaded, so any
  > TypeScript version reads. No network calls. If Node.js is missing, or the project's packages
  > aren't installed, the build unit gets a "code not found" reason instead of contents. Building
  > the app also needs Node.js and npm, to bundle the reader. Used by VizArchitect.App.Desktop and
  > VizArchitect.App.Cli through `VizArchitect.CodePort.TypeScript`.

### `modules/VizArchitect.CodePort.md`

- **The ports only read and describe; Core decides**: add
  "`ICodeAdapter.ProjectOf(fullPath)` says which path stands for a project, so Core can tell that
  two code paths (such as a folder and the `package.json` in it) are the same project. It's a pure
  function of the path; Core does the matching."
- **Results are language-neutral records**: "the full paths of the project files it references" →
  "the full paths of the projects it references: a project file, or a folder for a language whose
  projects are folders".
- **Testing**: `FakeCodeAdapter` also scripts `ProjectOf`.

### `modules/VizArchitect.CodePort.Net.md`

- **Registration** (or a new short section): "`CSharpCodeAdapter.ProjectOf` returns the path
  unchanged: a C# project is its `.csproj`."

### `modules/VizArchitect.Core.md`

- In the section on generating (`Generating/GenerationRun.cs`): "A linked project is matched to an
  existing or planned build unit by comparing `ProjectOf` of the reported path (by the reading
  adapter) with `ProjectOf` of each build unit's code path (by its own adapter, or the path itself
  when it has none)."

### `components/vizarchitect-app-desktop/README.md` and `components/vizarchitect-app-cli/README.md`

- Modules table, new row: `| VizArchitect.CodePort.TypeScript (separate module) | The TypeScript adapter (a Node reader using the project's TypeScript compiler). The app references it only to call AddTypeScriptCodeAdapter. |`

### `components/vizarchitect-app-desktop/conventions.md` and `components/vizarchitect-app-cli/conventions.md`

- Wherever startup registration is described: `AddTypeScriptCodeAdapter` is called next to
  `AddCSharpCodeAdapter`, before `AddVizArchitectCore`.
- Wherever the single-file publish is described: `src/Apps/Directory.Build.targets` also keeps
  `typescript-reader/` as real files beside the app.

### `test-suites/integration-tests/` (`README.md`, `description.md`, `architecture.md`, `usage.md`)

- Add the TypeScript adapter reading real sample TypeScript projects, in
  `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`, alongside the C# adapter's.
- Infrastructure: a fixture runs `npm ci` once per run in each sample under `TestProjects/<case>/`
  (each with its own `package.json` and lock file; samples include an old `tsconfig` style with settings 6.0 deprecates, and a project on TypeScript 7.x); the tests need Node.js,
  npm and, the first time, a network or npm cache.
- `test-suites/README.md`'s Integration Tests line: add "and the TypeScript adapter reading real
  sample projects, in `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`".

## Outside `docs/architecture/` (from decisions)

- `docs/conventions/typescript-code-style.md` [NEW] (D4): TypeScript rules on top of Code Style,
  for the reader. `docs/conventions/README.md` lists it.
- `docs/cli/` (action 9): `commands.md` and `answers-and-failures.md` name `typescript` next to
  `csharp`; `answers-and-failures.md` adds the TypeScript problem texts; `guides/read-code.md`
  adds pointing a build unit at a TypeScript project; `vizarchitect.1` matches.
