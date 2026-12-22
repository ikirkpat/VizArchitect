# Tasks: TypeScript adapter (023)

From [request.md](request.md) and [architecture/](architecture/system-architecture.md). Branch:
`add-typescript`.

**Test commands** (run from the repository root):

| What | Command |
|---|---|
| One test | `dotnet test <test project> --filter "FullyQualifiedName~<Class>.<Test>"` |
| One test class | `dotnet test <test project> --filter "FullyQualifiedName~<Class>"` |
| TypeScript adapter | `dotnet test tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests` |
| Full suite | `dotnet test VizArchitect.sln` |
| Performance (explicit, Release) | `MIREAD_SOURCE=<MiRead source> dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Release (explicit, Linux) | `dotnet test tests/Apps/VizArchitect.App.Cli.ReleaseTests -- xUnit.Explicit=only` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Paths used below**

- `TS/` = `src/Adapters/VizArchitect.CodePort.TypeScript/`
- `RD/` = `src/Adapters/VizArchitect.CodePort.TypeScript/reader/src/` (the Node reader, TypeScript)
- `IT/` = `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/`
- `SP/` = `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/TestProjects/`

Every sample under `SP/<case>/` has its own `package.json` and `package-lock.json` (and
`tsconfig.json` unless the case says otherwise). Its `node_modules/` is installed by the fixture,
never committed.

**Actions** (from the architecture flows)

| ID | Action | Flow |
|---|---|---|
| A1 | 1. The TypeScript adapter ships with the app | `vizarchitect-app-desktop/flows/1-ships-with-app.md` |
| A2 | 2.3, 2.4, 3. Read a TypeScript build unit: path checks, loading, progress, failures | `.../flows/3-read-code.md`, `vizarchitect-app-cli/flows/3-generate.md` |
| A3 | 4. Fill the levels below a TypeScript build unit | `.../flows/4-levels.md` |
| A4 | 5. Find links (with 5.3, matching linked projects, D7) | `.../flows/5-links.md`, `.../flows/5-3-linked-build-units.md` |
| A5 | 6. Read and show method flows | `.../flows/6-method-flows.md` |
| A6 | 8. Plan a TypeScript item | `.../flows/8-plan.md`, `vizarchitect-app-cli/flows/8-code-kinds.md` |
| A7 | 2.1, 2.2. Pick the TypeScript adapter (desktop, CLI) | `.../flows/2-pick-adapter.md`, `vizarchitect-app-cli/flows/2-pick-adapter.md` |
| A8 | 7. View a TypeScript build unit | `.../flows/7-view.md` |
| A9 | 9. The CLI's reference lists the new adapter | `vizarchitect-app-cli/flows/9-reference.md` |

---

## Phase 1: Setup

Projects, the reader's build, and the TypeScript style doc (D1, D3, D4). No behavior yet.

- [x] T001 Create `TS/VizArchitect.CodePort.TypeScript.csproj` (net10.0, references `src/Core/VizArchitect.CodePort` and `Microsoft.Extensions.DependencyInjection.Abstractions`; same settings as `src/Adapters/VizArchitect.CodePort.Net/VizArchitect.CodePort.Net.csproj`) and add it to `VizArchitect.sln`
- [x] T002 Create `IT/VizArchitect.CodePort.TypeScript.IntegrationTests.csproj` (xUnit v3, same packages and settings as `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/VizArchitect.CodePort.Net.IntegrationTests.csproj`; references `TS/`; copies `TestProjects/**` to the output, excluding `**/node_modules/**`) and add it to `VizArchitect.sln`
- [x] T003 Create `TS/reader/package.json` (private; `typescript` pinned to an exact latest 6.x version, `esbuild` and `@types/node` pinned, as dev dependencies), `TS/reader/package-lock.json` (from `npm install`), and `TS/reader/tsconfig.json` (strict, `module: commonjs`, `target: es2022`, `noEmit`) (D3, D4)
- [x] T004 Create `RD/main.ts` with an entry point that writes one `{ "problem": "not implemented" }` line to stdout, so the bundle has something to build
- [x] T005 Add a `BuildReader` target to `TS/VizArchitect.CodePort.TypeScript.csproj`: before build, run `npm ci` in `TS/reader/` when `package-lock.json` is newer than `node_modules/.package-lock.json`, then `npx esbuild src/main.ts --bundle --platform=node --target=node18 --outfile=dist/reader.js` (inputs `src/**/*.ts`, output `dist/reader.js`, so it's skipped when nothing changed), and copy `dist/reader.js` to the output as `typescript-reader/reader.js` (`CopyToOutputDirectory`, and included in publish) (D4)
- [x] T006 Add `src/Adapters/VizArchitect.CodePort.TypeScript/reader/node_modules/` and `src/Adapters/VizArchitect.CodePort.TypeScript/reader/dist/` and `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/TestProjects/**/node_modules/` to `.gitignore`
  - Changed: `.gitignore` already ignores `node_modules/` everywhere, so only the `reader/dist/` line was added.
- [x] T007 [P] Write `docs/conventions/typescript-code-style.md` (TypeScript rules on top of `docs/conventions/code-style.md`: 2-space indent, explicit types on exported functions, no `any` except at the compiler-API edge, named exports only, one module per concern in camelCase file names, no `console.log` except `main.ts`'s stdout writer) and list it in `docs/conventions/README.md` (D4)
- [x] T008 Run `dotnet build VizArchitect.sln` and confirm `typescript-reader/reader.js` is in `TS/bin/Debug/net10.0/` and in each app's output folder
  - Changed: the apps don't reference the adapter until T022, so the app output check moved to T022. Confirmed here in `TS/` and `IT/` output, from a clean `reader/node_modules`.

## Phase 2: Foundational

Blocking for every action: the port's new method (D7), the bridge between .NET and Node, the shared
keys, and the test fixture.

- [x] T009 [P] Add `string ProjectOf(string fullPath)` to `src/Core/VizArchitect.CodePort/ICodeAdapter.cs`, documented as "the path that stands for the project at this path, for matching a linked project to a build unit"; change `ProjectReferences`' doc in `src/Core/VizArchitect.CodePort/CodeReadResult.cs` to "the full paths of the projects it references: a project file, or a project's folder" (D7)
- [x] T010 [P] RED (integration): `CSharpCodeAdapterTests.ProjectOf_ReturnsThePathUnchanged` in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs`. Fails today: `CSharpCodeAdapter` has no `ProjectOf`, so it doesn't compile (D7)
- [x] T011 GREEN: `ProjectOf` returns its argument in `src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs`
- [x] T012 Add scripted `ProjectOf` to `tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeAdapter.cs` (a path → project map, returning the path itself when unscripted)
- [x] T013 REFACTOR: tidy T011–T012; run `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` and `dotnet test tests/Core/VizArchitect.Core.Tests`
- [x] T014 [P] Write `RD/output.ts`: the JSON shapes of the three output lines (`progress`, `result`, `problem`) and of the port's records in camelCase (`nodes`, `links`, `projectReferences`, `packages`, `flows`; kinds as the .NET enum names), plus `writeProgress`, `writeResult` and `writeProblem`, each writing one line to stdout (class diagram, "Reader output")
- [x] T015 [P] Write `TS/TypeScriptCodeKeys.cs` and `RD/codeKeys.ts` with the same key scheme: `folder:<path>`, `file:<path>`, `ns-folder:<path>`, `ns-file:<path>`, `module:<path>`, `type:<path>#<Name>` (nested `#<Outer>.<Name>`), `member:<path>#<Type>.<name>` and `member:<path>#<name>` for a module's own; a function or method adds `(<param types>)`. Paths are relative to the project folder, with `/` (class diagram)
- [x] T016 [P] Write `TS/TypeScriptKindLabels.cs` and `RD/kindLabels.ts` with the same label constants: «module», «class», «abstract class», «interface», «enum», «type», «namespace», «function», «constant», «method», «property», «field», «constructor», «enum value», «folder», «file»
- [x] T017 Write `IT/SampleProjectsFixture.cs` and `IT/SampleProjectsCollection.cs`: once per run, `npm ci` in each `SP/<case>/` that has a `package-lock.json` (in the output copy), with `PathOf("<case>/<file>")`, as `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/SampleProjectsFixture.cs` does for `dotnet restore`; copy `RecordingProgress.cs` and `ProcessEnvironmentCollection.cs` from that project into `IT/`
- [x] T018 [P] Add sample `SP/Basic/`: `tsconfig.json`, `src/students.ts` (exported function `listStudents`, exported const `pageSize`), `src/ui/StudentList.tsx` (exported function component), `src/internal.ts` (no exports). Used by A2 and A3

## Phase 3: A1, the TypeScript adapter ships with the app

**Goal:** both apps register the TypeScript adapter and its planning help, and a single-file publish
keeps the reader on disk.
**Test on its own:** `AddTypeScriptCodeAdapterTests` and the release test pass.

- [x] T019 [A1] RED (integration): `AddTypeScriptCodeAdapterTests.AddTypeScriptCodeAdapter_RegistersTheAdapterAndItsPlanningHelp` in `IT/AddTypeScriptCodeAdapterTests.cs`: one `ICodeAdapter` with ID `typescript`, name "TypeScript", natural grouping `Folder`, and one `ICodePlanningHelp` with `AdapterId` `typescript`. Fails today: `AddTypeScriptCodeAdapter` doesn't exist
- [x] T020 [A1] GREEN: `TS/TypeScriptCodeAdapter.cs` (`Id`, `Name`, `NaturalGrouping = Folder`; `Read` returns `CodeReadResult.WithProblem` for now; `ProjectOf` returns its argument for now), a stub `TS/TypeScriptPlanningHelp.cs` (`AdapterId`, empty `Help`), and `TS/ServiceCollectionExtensions.cs` with `AddTypeScriptCodeAdapter` (single shared instances), as `src/Adapters/VizArchitect.CodePort.Net/ServiceCollectionExtensions.cs` does
- [x] T021 [A1] REFACTOR: tidy T020; run `IT/`
- [x] T022 [A1] Call `services.AddTypeScriptCodeAdapter()` after `AddCSharpCodeAdapter()` in `src/Apps/VizArchitect.App.Desktop/App.axaml.cs` and `src/Apps/VizArchitect.App.Cli/Startup.cs` (and its doc comment), and reference `TS/` from both app projects; confirm `typescript-reader/reader.js` is in both apps' output folders (moved from T008); run `dotnet test VizArchitect.sln`
- [x] T023 [A1] Update the `KeepBuildHostOnDisk` target in `src/Apps/Directory.Build.targets` (and its comment) to also exclude `typescript-reader/` from the single file
- [x] T024 [A1] [P] Add sample `tests/Apps/VizArchitect.App.Cli.ReleaseTests/TestProjects/TypeScriptSample/` (`package.json`, `package-lock.json`, `tsconfig.json`, `src/greeting.ts` exporting `greet`)
- [x] T025 [A1] RED (release): `PublishedCliTests.PublishedCli_ReadsATypeScriptProject` in `tests/Apps/VizArchitect.App.Cli.ReleaseTests/PublishedCliTests.cs`: publish, `npm ci` the sample, add a build unit with `--adapter typescript`, `code generate`, and expect `greet` in `map show`. Fails today: `Read` still returns a problem, so nothing is generated (it turns green at the end of A3)
  - Changed: checks `find greet --everywhere` instead of `map show`, since `map show` below a build unit shows only its top folder. RED confirmed: the build unit's problem is "The TypeScript adapter can't read code yet."
- [x] T026 [A1] Re-run `dotnet test VizArchitect.sln` (config only since T022)

## Phase 4: A2, read a TypeScript build unit (path checks, loading, progress, failures)

**Goal:** `Read` checks the path, starts Node, loads the project with the bundled TypeScript 6.x,
reports progress, and turns every failure into a problem text.
**Test on its own:** `TypeScriptCodeAdapterTests` and `NoNodeTests` pass against `SP/` samples.

Path checks (2.3, 2.4):

- [x] T027 [A2] [P] RED (integration): `TypeScriptCodeAdapterTests.Read_MissingPath_ReturnsNotFoundProblem` in `IT/TypeScriptCodeAdapterTests.cs`. Fails today: `Read` returns the placeholder problem, not `NotFoundFormat`
- [x] T028 [A2] [P] RED (integration): `Read_AFileThatIsNotAProject_ReturnsNotAProjectProblem` (a `.ts` file). Fails today: placeholder problem
- [x] T029 [A2] [P] RED (integration): `Read_AFolderWithNoProject_ReturnsNoProjectProblem` (add `SP/EmptyFolder/readme.txt`). Fails today: placeholder problem
- [x] T030 [A2] GREEN: `TS/ProjectPath.cs` (`Check(path)`: exists, and is a folder, a `package.json` or a `tsconfig*.json`, and a folder holds a `tsconfig.json` or `package.json`; `FolderOf(path)`) and the constants `NotFoundFormat`, `NotAProjectFormat`, `NoProjectFormat` on `TS/TypeScriptCodeAdapter.cs`, each written for the user
  - Changed: the check is `ProjectPath.ProblemWith(path)` (it returns the problem text) rather than `Check(path)`.
- [x] T031 [A2] REFACTOR: tidy T030; run `TypeScriptCodeAdapterTests`

Starting Node and reading its output:

- [x] T032 [A2] RED (integration): `Read_Basic_ReturnsNoProblem` (folder `SP/Basic`). Fails today: `Read` returns the placeholder problem
- [x] T033 [A2] GREEN: `TS/NodeReader.cs` (finds `typescript-reader/reader.js` beside the adapter's assembly, starts `node <reader.js> <path>` with redirected stdout and stderr, reads stdout line by line) and `TS/ReaderOutput.cs` (parses each line: a `progress` line → `CodeReadProgress`; a last `result` line → `CodeReadResult`; a last `problem` line → `CodeReadResult.WithProblem`); `Read` calls them once the path checks pass
- [x] T034 [A2] GREEN: `RD/projectLoader.ts`: from the path (folder, `package.json` or `tsconfig*.json`), the `tsconfig` files to read: the one given, else the folder's `tsconfig.json`, and every project reference that file names inside the folder (recursively); one program over all their files with `allowJs: true`, `ignoreDeprecations: "6.0"`, diagnostics ignored (D3, OQ1). `RD/main.ts` loads it and writes an empty `result`
  - Added: the compiler looks for its built-in types (`lib.*.d.ts`) beside the script it runs from, so `ShipReader` also copies them into `typescript-reader/` (about 4 MB). Without them `Array`, `Promise` and `document` would be unknown. With a `tsconfig` that only references others, the program uses the options of the referenced project with the most files.
- [x] T035 [A2] REFACTOR: tidy T033–T034; run `TypeScriptCodeAdapterTests`

Same as C# for each project-file shape (OQ1):

- [x] T036 [A2] [P] RED (integration): `Read_PointedAtPackageJson_ReadsTheSameFilesAsItsFolder` and `Read_PointedAtTsconfig_ReadsTheSameFilesAsItsFolder`, using `SP/Basic`. Guard tests if T034 already handles them; otherwise they fail because only folders are handled
  - Changed: can't fail for the right reason until A3 writes file nodes (they fail now because none come back); re-run at T073.
- [x] T037 [A2] [P] Add sample `SP/SolutionStyle/` (a `tsconfig.json` that only has `references` to `tsconfig.app.json` and `tsconfig.node.json`, like MiRead's frontend, each including different files)
- [x] T038 [A2] RED (integration): `Read_TsconfigThatOnlyReferencesOthers_ReadsEveryReferencedProjectAsOne`. Fails today if the loader reads only the given `tsconfig`'s own files (which are none)
  - Same as T036: fails now because no file nodes come back; re-run at T073.
- [x] T039 [A2] GREEN: make T036–T038 pass in `RD/projectLoader.ts`
  - Already done by T034's loader (folder, `package.json`, `tsconfig*.json`, and references inside the folder); confirmed at T073.
- [x] T040 [A2] REFACTOR: tidy `RD/projectLoader.ts`; run `TypeScriptCodeAdapterTests`

Every file the project includes (3.3, OQ6):

- [x] T041 [A2] [P] Add sample `SP/FileKinds/` (`allowJs`; a `.ts`, a `.tsx`, a `.js`, a `.d.ts`, a `*.test.ts` and a `*.stories.tsx`, each exporting one function)
- [x] T042 [A2] RED (integration): `Read_FileKinds_ReadsTestsStoriesJavaScriptAndDeclarationFiles` (a file node for each). Fails today: the reader writes no nodes yet (passes once A3's T051 lands; run it there)
  - Fails now because no file nodes come back, as planned; re-run at T073.

Failures (3.5, OQ7):

- [x] T043 [A2] [P] Add sample `SP/PackagesNotInstalled/` (a `package.json` with a dependency and **no** `package-lock.json`, so the fixture never installs it; `src/a.ts` imports the dependency)
- [x] T044 [A2] RED (integration): `Read_PackagesNotInstalled_ReturnsCannotLoadProblemNamingThePackages`. Fails today: the reader doesn't check that packages are installed
- [x] T045 [A2] GREEN: in `RD/projectLoader.ts`, a `package.json` whose dependencies aren't in `node_modules` → a `problem` line; `TypeScriptCodeAdapter.CannotLoadFormat` tells the user to check that Node.js is installed and the project's packages have been installed
  - The check lives in its own module, `RD/installedPackages.ts` (dependencies and dev dependencies, found in `node_modules` here or in any folder above, as Node looks), called from the loader.
- [x] T046 [A2] RED (integration): `NoNodeTests.Read_WithNoNodeOnPath_ReturnsNoNodeProblem` in `IT/NoNodeTests.cs` (in `ProcessEnvironmentCollection`, `PATH` set to an empty folder, as `NoDotnetTests` does). Fails today: starting the process throws
- [x] T047 [A2] GREEN: `NodeReader` turns a failed start into `NoNodeFormat`, and a non-zero exit, no last line or bad JSON into `CannotLoadFormat` with stderr's first line; nothing throws except cancellation
  - The "no Node" text is the constant `NoNodeProblem` (it takes no path). Wrapping every reader problem in `CannotLoadFormat` lives in `NodeReader`, not the adapter.
- [x] T048 [A2] REFACTOR: tidy T045–T047; run `IT/`

Progress (3.4):

- [x] T049 [A2] RED (integration): `Read_Basic_ReportsEachStageInOrder`: Loading project, then Reading members, Finding calls, Finding inheritance and Reading method flows, each with the shown-member total (as `CSharpCodeAdapterTests.Read_Calls_ReportsEachStageInOrder`). Fails today: only Loading project is reported
- [x] T050 [A2] GREEN: `RD/readProgress.ts` (stage and member lines through `writeProgress`) and `RD/projectReader.ts` (counts the shown members up front, then runs the stages, empty for now); `TypeScriptCodeAdapter.Read` reports Loading project before the path checks
- [x] T051 [A2] REFACTOR: tidy; run `IT/`

## Phase 5: A3, fill the levels

**Goal:** folders, files, the `ns-` copies (D6), one module per exporting file, its types, and
their members, each with its spot and details.
**Test on its own:** `TypeScriptLevelsTests` against `SP/Basic`, `SP/Types`, `SP/Exports`.

- [x] T052 [A3] [P] Add sample `SP/Types/` (exported class with a private field, a `protected` method, a `#secret` field, a getter and setter of one name, a static method and a constructor; an abstract class; an interface extending another; an enum; an object-shaped type alias; a union type alias; a `namespace Shapes` with an exported function, const and interface; one non-exported class)
- [x] T053 [A3] [P] Add sample `SP/Exports/` (a default-exported named function, a default-exported anonymous arrow function in `anon.ts`, `index.ts` re-exporting from both and `export * from './types'`)
- [x] T054 [A3] RED (integration): `TypeScriptLevelsTests.Read_Basic_GivesFoldersFilesAndOneModulePerExportingFile` in `IT/TypeScriptLevelsTests.cs` (folder `src`, `src/ui`; files; modules `students` and `StudentList`; no module for `internal.ts`). Fails today: the reader writes no nodes
- [x] T055 [A3] RED (integration): `Read_Basic_GivesAModulesExportedFunctionsAndConstantsAsItsMembers` («function» `listStudents()`, «constant» `pageSize`). Fails today: no nodes
  - A function's name carries its parameter types, as for C#: `listStudents(number)`, key `member:src/students.ts#listStudents(number)`.
- [x] T056 [A3] RED (integration): `Read_Basic_MirrorsEachFolderAndFileAsANamespaceNode` (namespace-kind `ns-folder:src`, `ns-file:src/students.ts`, and each module's namespace parent is its `ns-file:` node) (D6). Fails today: no nodes
- [x] T057 [A3] GREEN: `RD/visibility.ts` (`isShown`: exported from its file per `checker.getExportsOfModule`, declared in that file; in a class or interface, not `private`, `protected` or `#name`), `RD/nodeNames.ts` (shown names, `progressNameOf`), `RD/symbolReader.ts` (folder chain, files, `ns-` copies, modules, module members with both parents per flow 4), wired into `RD/projectReader.ts`'s Reading members stage
- [x] T058 [A3] REFACTOR: tidy T057; run `TypeScriptLevelsTests`
  - Refactor: `readProgress.ts` is now a `ReadProgress` class given a report function by `main.ts`, since the TypeScript style doc lets only `main.ts` write to standard output. The A2 file tests (T036, T038, T042) pass now.
- [x] T059 [A3] RED (integration): `Read_Types_GivesEachTypeKindInsideItsModule` (labels «class», «abstract class», «interface», «enum», «type», «namespace»; the non-exported class missing). Fails today: no types read
- [x] T060 [A3] RED (integration): `Read_Types_HidesPrivateProtectedAndHashMembers`. Fails today: no members of types read
- [x] T061 [A3] RED (integration): `Read_Types_CountsAGetterAndSetterAsOneProperty`. Fails today: no members of types read
- [x] T062 [A3] RED (integration): `Read_Types_GivesAnObjectShapedAliasItsPropertiesAndAUnionAliasNone`. Fails today: no members of types read
- [x] T063 [A3] RED (integration): `Read_Types_GivesANamespaceItsExportedFunctionsConstantsAndTypes`. Fails today: no namespace contents read
- [x] T064 [A3] GREEN: types and type members in `RD/symbolReader.ts` (`shownMembersOf`, nested types, namespaces as modules of their own), with `RD/kindLabels.ts`
  - `shownMembersOf` lives in its own module, `RD/typeMembers.ts`, to keep `symbolReader.ts` short. A constructor is named `constructor(string)`. Overload signatures are shown and the body behind them isn't.
- [x] T065 [A3] REFACTOR: tidy T064; run `TypeScriptLevelsTests`
  - Refactor fixed overload detection for top-level functions (it compared against the file's syntax list, not the symbol's declarations); checked by hand on a scratch project.
- [x] T066 [A3] RED (integration): `Read_Exports_ShowsADefaultExportUnderItsOwnNameOrItsFilesName`. Fails today: default exports are named `default`
- [x] T067 [A3] RED (integration): `Read_Exports_ShowsAReExportOnlyWhereItsWritten` (nothing for `index.ts`). Fails today: re-exports show in `index.ts`'s module
  - Became a guard test: it passed when written, since T057's `exportsDeclaredIn` already skips re-exports.
- [x] T068 [A3] GREEN: default-export naming and re-export skipping in `RD/symbolReader.ts`
  - Re-export skipping was already in place (T057). Added default naming (`shownNameOf`) and `export default <expression>` as a «function» (arrow or function expression) or «constant».
- [x] T069 [A3] REFACTOR: tidy; run `TypeScriptLevelsTests`
- [x] T070 [A3] RED (integration): `Read_Types_GivesEachTypeAndMemberItsFileAndLine_AndAModuleLineOne`. Fails today: no spots written
- [x] T071 [A3] RED (integration): `Read_Basic_GivesEachFunctionItsParametersAndReturnType` (`details` in `TypeScriptPlanningHelp`'s field names). Fails today: no details written
  - Checked on the `Types` sample (`Student.enroll`, the constructor, `Teacher.teach`), which has more detail shapes than `Basic`. `TypeScriptPlanningHelp` got its `ParametersField` and `ReturnTypeField` names here. Properties, fields and constants carry their type as `returnType`, as C# does.
- [x] T072 [A3] GREEN: spots in `RD/symbolReader.ts`; `RD/memberDetails.ts` (`parameters` one line each, `name: type[ = default]`; `returnType` as written, none for `void` or a constructor)
- [x] T073 [A3] REFACTOR: tidy; run `IT/`; also run T042 and T025 (they should pass now)
  - All 24 adapter tests pass, T042 included; T025's release test passes.

## Phase 6: A4, find links (with 5.3)

**Goal:** "calls", "inherits" and "implements" links; packages with only what's touched; platform
libraries; linked projects reported by folder and matched by `ProjectOf` (D7).
**Test on its own:** `TypeScriptLinksTests` against `SP/Calls`, `SP/Packages`, `SP/Workspace`;
`CodeGenerationTests` for the Core matching.

Calls and inheritance (5.1, 5.2):

- [x] T074 [A4] [P] Add sample `SP/Calls/` (a function calling another module's function; `new Store()`; reading another module's const; writing a class property; rendering `<StudentList />` and `<div>`; a shown function calling a non-exported helper that calls `save`; a class extending a class and implementing an interface; an interface extending an interface)
- [x] T075 [A4] RED (integration): `TypeScriptLinksTests.Read_Calls_LinksCallsNewAndPropertyAndConstantUse` in `IT/TypeScriptLinksTests.cs`. Fails today: the reader writes no links
- [x] T076 [A4] RED (integration): `Read_Calls_LinksRenderingAComponentInJsxButNotAnHtmlElement`. Fails today: no links
- [x] T077 [A4] RED (integration): `Read_Calls_CreditsAHiddenHelpersCallsToItsShownCaller`. Fails today: no links
- [x] T078 [A4] RED (integration): `Read_Calls_LinksExtendsAndImplements`. Fails today: no links
- [x] T079 [A4] GREEN: `RD/memberCode.ts`, `RD/usedMembers.ts`, `RD/callFinder.ts` (follows hidden helpers once each), `RD/inheritanceFinder.ts`, and `RD/targetResolver.ts` for the same-project case; wired into the Finding calls and Finding inheritance stages with progress
  - `ReadProgress` now tracks the stage and member total like C#'s (`startStage`, `startStageWithoutMembers`, `reached`); `projectReader` builds it once the member total is known, from the report function `main.ts` passes. Finding inheritance reports a total of 0, as C# does. `new C()` with no written constructor links to the class itself.
- [x] T080 [A4] REFACTOR: tidy T079; run `TypeScriptLinksTests`
  - Fixed: `x.y` was skipped as a declaration name (the compiler names it one for JavaScript's `x.y = …`); a property access always counts as a use now.

Packages and platform libraries (5.4, 5.5):

- [x] T081 [A4] [P] Add sample `SP/Packages/` (dependencies on a small real package with its own types and on one typed by an `@types/` package, both pinned in the lock file; code using `Array`, `Promise`, `document`, `fetch` and `node:path`)
  - Uses `clsx` 2.1.1 (its own types) and `ms` 2.1.3 typed by `@types/ms` 2.1.0, with `@types/node` 22.20.8.
- [x] T082 [A4] RED (integration): `Read_Packages_GivesOnePackagePerNameAndInstalledVersionWithOnlyTouchedNodes` (`@types/x` counts as `x`; modules at the package's top, named by import path). Fails today: far ends in `node_modules` aren't placed
- [x] T083 [A4] RED (integration): `Read_Packages_PutsBuiltInsInTheECMAScriptDomAndNodePlatformLibraries`. Fails today: built-ins aren't placed
- [x] T084 [A4] GREEN: `RD/packageLocation.ts` and the package and platform cases of `RD/targetResolver.ts`
  - Added `RD/externalNodes.ts` (only the touched nodes of each package, inside the types holding them, inside a module named by import path, by `declare module` name, or `globalThis` for global declarations), and moved `typeLabelOf` / `memberLabelOf` into `RD/kindLabels.ts` to share them. ECMAScript and DOM carry the bundled compiler's version (6.0.3); Node carries `@types/node`'s. Seen by hand: with `@types/node` installed, `fetch` resolves to Node's declaration, not DOM's.
- [x] T085 [A4] REFACTOR: tidy; run `TypeScriptLinksTests`

Linked projects (5.3, D7):

- [x] T086 [A4] [P] Add sample `SP/Workspace/` (an npm workspace: `apps/web` with a `tsconfig.json` reference to `../../libs/util`, importing workspace package `@sample/ui` from `packages/ui`, and importing a file from `shared/` that has its own `package.json`)
- [x] T087 [A4] RED (integration): `Read_Workspace_ReportsEachLinkedProjectByItsFolder` (`libs/util`, `packages/ui`, `shared`, as full paths). Fails today: no project references written
- [x] T088 [A4] RED (integration): `Read_Workspace_PlacesFarEndsInLinkedProjectsWithThatProjectsKeys`. Fails today: those far ends aren't placed
- [x] T089 [A4] GREEN: `RD/projectLinks.ts` (tsconfig references outside the folder; imports whose real path is outside the folder and outside `node_modules` → nearest folder above holding `package.json` or `tsconfig.json`) and the other-project case of `RD/targetResolver.ts`
  - Also added `RD/declarationPlace.ts`, the shared walk from a declaration up through the types and namespaces holding it, giving the same keys a project's own read gives; packages and other projects both use it. The loader now records `referencedFolders` (tsconfig references outside the folder).
- [x] T090 [A4] REFACTOR: tidy; run `TypeScriptLinksTests`
  - Refactor: the import scan shared by `externalNodes.ts` and `projectLinks.ts` moved to `RD/importPaths.ts`.
- [x] T091 [A4] [P] RED (integration): `TypeScriptCodeAdapterTests.ProjectOf_GivesTheFolderForAFolderPackageJsonOrTsconfig`. Fails today: `ProjectOf` returns its argument
- [x] T092 [A4] GREEN: `TypeScriptCodeAdapter.ProjectOf` via `ProjectPath.FolderOf`
- [x] T093 [A4] [P] RED (unit): `CodeGenerationTests.Run_ReferencedFolder_UsesBuildUnitOnAProjectFileWithTheSameProjectOf` in `tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs` (the fake adapter scripts `ProjectOf`). Fails today: Core matches only the exact code path, so it adds a second build unit
- [x] T094 [A4] [P] RED (unit): `Run_ReferencedFolder_MatchesABuildUnitPlannedThisRunWithTheSameProjectOf`. Fails today: exact match only
- [x] T095 [A4] [P] RED (unit): `Run_ReferencedFolderWithNoMatch_AddsABuildUnitNamedAfterTheFolder`. Guard test: `Path.GetFileNameWithoutExtension` already gives the folder's name
- [x] T096 [A4] GREEN: `ExistingOrPlanned` in `src/Core/VizArchitect.Core/Generating/GenerationRun.cs` compares `ProjectOf` of the reported path (by the reading adapter) with `ProjectOf` of each build unit's and planned build unit's code path (by its own adapter; the path itself when it has none or an unknown one)
  - Keeps the exact code-path match first (so C# is untouched), then compares `ProjectOf`.
- [x] T097 [A4] REFACTOR: tidy T096; run `dotnet test tests/Core/VizArchitect.Core.Tests`

## Phase 7: A5, method flows

**Goal:** each shown member with code has its steps in written order, with the request's TypeScript
rules.
**Test on its own:** `TypeScriptFlowTests` against `SP/Flows`; `MethodFlowBuilderTests` guard for 6.6.

- [x] T098 [A5] [P] Add sample `SP/Flows/` (one exported function per rule: `if / else if / else`; `switch`; `?:`; `?.`; `??` and `??=`; `for`, `for…of`, `for…in`, `while`, `do…while`; `try / catch / finally`; `return`, `throw`, `break`; an arrow function, a function expression and a nested function; `items.map(i => <Row />)` and `items.forEach(...)`; `{loading && <Spinner />}` and `{a || <B />}` in JSX and `a && b()` outside it; a call to a non-exported helper twice on one path; an exported `const useStudents = () => …`; a class with a method, a getter with code, a constructor and a plain field; an interface method; and a call through an interface with two implementing classes)
- [x] T099 [A5] RED (integration): `TypeScriptFlowTests.Read_Flows_GivesFlowsOnlyToMembersWithCode` in `IT/TypeScriptFlowTests.cs` (function, method, getter with code, const holding a function: yes; constructor, field, interface method, plain const: no). Fails today: the reader writes no flows
  - The flow tests compare a short text outline of each flow (`decision …`, `[label]`, `use …`) and leave out uses of packages and platform libraries such as `Array.length`, to keep the outlines readable.
- [x] T100 [A5] RED (integration): `Read_Flows_ReadsDecisionsWithOneLabeledBranchEach`. Fails today: no flows
- [x] T101 [A5] RED (integration): `Read_Flows_ReadsLoopsTryBlocksAndExits`. Fails today: no flows
- [x] T102 [A5] RED (integration): `Read_Flows_ReadsArrowFunctionsFunctionExpressionsAndNestedFunctionsAsInnerFunctions`. Fails today: no flows
- [x] T103 [A5] GREEN: `RD/flowReader.ts`, `RD/statementSteps.ts`, `RD/innerFunctions.ts`, `RD/flowStepKeys.ts`, `RD/flowLabels.ts`, wired into the Reading method flows stage (every shown member reported)
  - Arrow functions and function expressions are both named `member › lambda N`; a function written inside a function is read where it's called, named `member › name`. A getter and setter share one flow, getter first. Hidden helpers are skipped until T111.
- [x] T104 [A5] REFACTOR: tidy T103; run `TypeScriptFlowTests`
- [x] T105 [A5] RED (integration): `Read_Flows_ReadsAJsxElementAsAMemberUse`. Fails today: JSX elements aren't steps
  - JSX elements were already member uses after T103 (the general identifier walk). The test still failed, since `Row` sat under the `Array.map` platform use the outline leaves out; it passes with T108's array loops.
- [x] T106 [A5] RED (integration): `Read_Flows_ReadsAndAndOrInsideJsxAsDecisionsButNotOutside`. Fails today: `&&` / `||` are never decisions
- [x] T107 [A5] RED (integration): `Read_Flows_ReadsAnArrayIteratingMethodWithACallbackAsALoopHoldingItsSteps` (not an inner function). Fails today: the callback is an inner function
- [x] T108 [A5] GREEN: `RD/jsxSteps.ts` and `RD/arrayLoops.ts` (map, forEach, filter, reduce, reduceRight, some, every, find, findIndex, findLast, findLastIndex, flatMap), called from `RD/statementSteps.ts`
  - A `||` inside JSX is a decision whose one branch is labeled `else`. An array loop's text is its callback's parameters and the array: `item of items`. Only the language's own `Array` / `ReadonlyArray` methods count.
- [x] T109 [A5] REFACTOR: tidy; run `TypeScriptFlowTests`
- [x] T110 [A5] RED (integration): `Read_Flows_PutsAHiddenHelpersStepsInLineOncePerPath`. Fails today: a hidden helper's call is dropped
- [x] T111 [A5] GREEN: `RD/helperInliner.ts`
  - The path guard for functions written inside functions now uses the same `HelperInliner`.
- [x] T112 [A5] REFACTOR: tidy; run `IT/`
- [x] T113 [A5] RED (unit, guard test): `MethodFlowBuilderTests.Build_UseOfAnInterfaceMemberWithImplementsLinks_IsADecisionOverImplementations` in `tests/Core/VizArchitect.Core.Tests/Flows/MethodFlowBuilderTests.cs`, with TypeScript-shaped keys and «interface» / «class» labels (6.6). Guard test: passes today, because `ImplementationFinder` is language-neutral; add it to the existing class if a matching test isn't there already

## Phase 8: A6, plan a TypeScript item

**Goal:** the plan palette and `code kinds` offer TypeScript's kinds with C#'s matching details,
and a planned item's key and name match what the reader writes.
**Test on its own:** `TypeScriptPlanningHelpTests`.

- [x] T114 [A6] RED (integration): `TypeScriptPlanningHelpTests.Help_OffersTypeScriptsKindsWithCSharpsMatchingDetails` in `IT/TypeScriptPlanningHelpTests.cs` (module, class, abstract class, interface, enum, type alias, namespace; function, constant, method, property, field, constructor, enum value; `parameters` and `returnType` as signature fields where C# has them; no namespace-kind kinds, D6). Fails today: the stub's `Help` is empty
- [x] T115 [A6] RED (integration): `KeyFor_AndNameFor_GiveBackWhatTheReaderWroteForEveryMemberOfTheBasicAndTypesSamples` (read `SP/Basic` and `SP/Types`, then plan each member from its details). Fails today: `KeyFor` / `NameFor` aren't implemented
- [x] T116 [A6] GREEN: `TS/TypeScriptPlanningHelp.cs` (kinds from `TypeScriptKindLabels`; `KeyFor` from `TypeScriptCodeKeys`; `NameFor`: name, plus parameter types for functions and methods), using the field names `MemberDetails` writes
  - Also offers the folder and file kinds, as C# does. Reading parameter types back out of the parameters detail lives in `TS/TypeScriptParameters.cs` (it skips a `: ` or ` = ` inside brackets, so `{ item: string }` and defaults work).
- [x] T117 [A6] REFACTOR: tidy; run `IT/`

## Phase 9: A7, pick the TypeScript adapter

**Goal:** the desktop picker and `--adapter typescript` work. No app code changes beyond A1's
registration.
**Test on its own:** the CLI guard test passes.

- [x] T118 [A7] RED (unit, guard test): `BuildUnitCommandsTests.Add_WithAdapterTypescript_SavesTypescriptAsTheAdapter` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/BuildUnitCommandsTests.cs` (or the existing build-unit command test class). Guard test: `AdapterOf` already takes any ID
- [x] T119 [A7] Change `CliText.AdapterOption` in `src/Apps/VizArchitect.App.Cli/Text/CliText.cs` to "…, such as csharp or typescript. …"; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

## Phase 10: A8, view a TypeScript build unit

**Goal:** confirm the map shows the mirrored folders when grouped by namespace (D6). No code change.
**Test on its own:** the guard test passes.

- [x] T120 [A8] RED (unit, guard test): a `CodeIndex` test in `tests/Core/VizArchitect.Core.Tests/CodeMaps/` (the existing `CodeIndexTests` class, or a new one beside it): `ChildrenOf_GroupedByNamespace_ShowsNamespaceNodesLabeledFolderAndFileWithTheirModules`. Guard test: namespace-kind nodes already show in namespace grouping

## Phase 11: A9, the CLI's reference lists the new adapter

**Goal:** the shipped docs name `typescript` and its problems. Docs only.
**Test on its own:** `ShippedDocsTests` still passes.

- [x] T121 [A9] Update `docs/cli/commands.md` (adapter IDs: `csharp`, `typescript`), `docs/cli/answers-and-failures.md` (`languageAdapter` values; the TypeScript adapter's problem texts from `TypeScriptCodeAdapter`), `docs/cli/guides/read-code.md` (pointing a build unit at a TypeScript folder, `package.json` or `tsconfig.json`; Node.js and the project's packages must be installed) and `docs/cli/vizarchitect.1` to match
- [x] T122 [A9] Run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~ShippedDocsTests"`

## Final phase: Polish

- [x] T123 RED (performance): `GenerationTimingTests.Generate_OfMiReadsTypeScriptFrontend_TakesThirtySecondsAtMost` in `tests/Core/VizArchitect.Core.PerformanceTests/GenerationTimingTests.cs`: in the MiRead copy (`MiReadCopy.OpenWithSource()`, built with `AddTypeScriptCodeAdapter` too, in `tests/Core/VizArchitect.Core.PerformanceTests/MiReadCopy.cs`), add a build unit to the Frontend component with code path `src/MiRead/ReactFrontend` and adapter `typescript`, then time `GenerateCode`. Fails today until the frontend's packages are installed and the target holds; the 30 s target is a starting guess, confirm it with the user after the first Release run
  - Passed on its first Release run (6 s for the whole test), since MiRead-Temp's frontend already had its packages installed. The reader alone read 331 files, 1,578 members, 4,695 links and 415 flows in 4.5 s, peaking near 850 MB. The plan the copy opens is closed first, so the build unit is added to the system itself. The 30 s target still needs the user's confirmation.
- [x] T124 GREEN: make T123 pass (profile the reader if it's slow: one checker per program, no repeated `getExportsOfModule` per member)
  - No change needed: T123 already meets its target.
- [x] T125 REFACTOR: tidy any speed-ups; run `IT/`
  - Nothing to tidy.
- [x] T126 Run `/mich-docs-init-module-architecture "VizArchitect.CodePort.TypeScript" src/Adapters/VizArchitect.CodePort.TypeScript`, then check the doc covers what `architecture/doc-changes.md` lists for it
  - Wrote `docs/architecture/modules/VizArchitect.CodePort.TypeScript.md` and its index entry. No `docs/architecture/open-questions.md` exists, so the one known gap (`fetch` resolving to Node's declaration) is a section of the module doc.
- [x] T127 Apply the rest of `architecture/doc-changes.md`: `docs/architecture/services.md`, `service-level-diagram.md`, `external-dependencies.md`, `modules/VizArchitect.CodePort.md`, `modules/VizArchitect.CodePort.Net.md`, `modules/VizArchitect.Core.md`, both components' `README.md` and `conventions.md`, and `test-suites/integration-tests/` and `test-suites/README.md`
  - Two planned texts were stale after D3's switch and were written as built: the app README rows say the bundled compiler (not the project's), and the test-suite docs name the samples that exist (no TypeScript 7.x or deprecated-settings sample). The planned "Internal call matrix" is the diagram doc's Relationship Reference table. Neither app's conventions.md describes the single-file publish, so there was nothing to add there. `services.md` also now lists VizArchitect.Core.PerformanceTests as referencing both adapters.
- [x] T128 Run `/mich-docs-init-domain-concept "Module" Map/Code`, then apply the rest of request.md's **Domain changes** to `docs/domain/` (Language Adapter, Build Unit, Type, Member, Namespace, Code File, External Package, Method Flow, Member Use, Decision, Loop, Inner Function, and `ontology.ttl`)
- [x] T129 Manual test (request's manual test target): in `sample_systems/MiRead`, add a build unit with adapter `typescript` to the Frontend component, code path `src/MiRead/ReactFrontend/` (also try its `package.json` and `tsconfig.json`), with `$HOME/Projects/OAISD/MiRead-Temp` as the code location and its packages installed; generate in the desktop app and with `code generate`; drill in, switch groupings, open a flow, Open in Editor, plan a function. Revert the sample system afterwards unless the user asks to keep it
  - Done through the CLI on a scratch copy of `sample_systems/MiRead` (the real sample is untouched), with a shared code location at `MiRead-Temp`: the folder, `package.json` and `tsconfig.json` code paths each generate in about 6 s with no problem; both groupings, drilling into a file, its module and its functions, `find`, `flow show` on `AppShell`, and planning a function (`formatName`, under a plan, shown as new with the reader's key) all work.
  - Found and fixed a bug: a code file's place on disk dropped the last folder of a folder code path (`src/MiRead/deployEnvironment.ts` instead of `src/MiRead/ReactFrontend/…`), since `CodeSpotFinder` always took the folder above the code path. Test: `CodeSpotFinderTests.WithSpots_CodeFileOfABuildUnitWhoseCodePathIsAFolder_GivesItsPathUnderThatFolder`.
  - Not done: the desktop app by hand (drilling in, Open in Editor, the flow and planning panels). It uses the same Core as the CLI, but it still needs a human run.
  - *Done (2026-12-22):* the developer verified the desktop app by hand.
- [x] T130 Run `dotnet test VizArchitect.sln`, then the explicit release test, and confirm C# build units read as before (the C# integration suite and `GenerationTimingTests.RefreshAll_OfMiRead…` unchanged)
- [x] T131 RED (unit): `CodeSpotFinderTests.WithSpots_CodeFileOfABuildUnitWhoseCodePathIsAFolder_GivesItsPathUnderThatFolder` in `tests/Core/VizArchitect.Core.Tests/CodeSpots/CodeSpotFinderTests.cs`. Fails today: a code file's place drops the folder code path's last folder (found in T129)
- [x] T132 GREEN: `CodeSpotFinder.ProjectFolderPartsOf` in `src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs` keeps the whole code path when it's a folder on disk
- [x] T133 REFACTOR: nothing to tidy; ran `tests/Core/VizArchitect.Core.Tests` (1157 passed) and the full suite (T130)

---

## Dependencies

```text
Setup (T001–T008) → Foundational (T009–T018) → A1 → A2 → A3 → A4 → A5
                                                        A3 → A6
                                          A1 → A7, A8, A9 (any time after A1)
A1…A9 → Polish
```

- A2 needs A1's adapter class. A3–A5 need A2's bridge, loader and progress stages.
- A6 needs A3's details and keys (T115 reads samples).
- A4's Core part (T093–T097) only needs Foundational's `ProjectOf` (T009–T012), so it can run
  alongside A2–A3.
- The release test (T025) turns green at the end of A3.

## Parallel examples

- **Setup:** T007 (style doc) alongside T003–T006.
- **Foundational:** T009–T013 (port, .NET) alongside T014–T016 (keys, labels, output shapes) and T018 (sample).
- **A1:** T024 (release sample) alongside T019–T021.
- **A2:** T027–T029 written together; T037, T041 and T043 (samples) alongside the path-check slice.
- **A3:** T052–T053 (samples) alongside T054–T058.
- **A4:** T074, T081 and T086 (samples) together; T091–T097 (`ProjectOf` and Core matching) alongside T075–T090.
- **A5:** T098 alongside A4's tail; T113 (Core guard) any time.
- **A7, A8, A9:** together, after A1.

## Implementation strategy

1. **First increment (Setup, Foundational, A1, A2's path checks and bridge, T001–T035):** the
   adapter is registered, the reader builds and ships, and a TypeScript build unit either loads or
   gives a clear problem. It's usable as "is my project readable?"
2. **Second (rest of A2, then A3):** a TypeScript build unit shows its folders, files, modules,
   types and members. The release test goes green. This is the first increment worth showing an
   architect.
3. **Third (A4):** links, packages and linked projects, so the map's lines appear.
4. **Fourth (A5, A6):** method flows and planning.
5. **Then A7–A9 and Polish:** guards, CLI docs, performance, architecture and domain docs, and the
   MiRead manual test.

## Report

- **Total tasks:** 130.
- **Per action:** A1 8 (T019–T026), A2 25 (T027–T051), A3 22 (T052–T073), A4 24 (T074–T097),
  A5 16 (T098–T113), A6 4 (T114–T117), A7 2, A8 1, A9 2; Setup 8, Foundational 10, Polish 8.
- **Parallel opportunities:** see Parallel examples. The biggest are samples alongside tests, and
  A4's Core matching alongside the reader work.
- **Tested on its own:** each action phase names its test classes above.
- **Suggested first increment:** T001–T035.
- **Suites with missing or `TBD` When to use:** none.
- **Suites not used, and why:** headless UI: no menu, dialog, title or map display changes (the
  picker lists registered adapters as it already does; A8's map behavior is covered by a Core
  guard test).

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking:**

- C2: `TypeScriptKindLabels` and `KindLabels` had no task; added T016. `MemberDetails` was only
  named in T072; it's the GREEN for T071. `ReadProgress` added to T050.
- C5: the release suite's When to use ("dependencies that aren't packaged normally with `dotnet
  build`") covers `typescript-reader/reader.js` and Node; added T024–T025. The performance suite
  covers reading a 330-file frontend; added T123–T125. The C# adapter's `ProjectOf` needed an
  integration RED (T010), since it's adapter code.
- C4: T042 (file kinds) can't fail for the right reason until A3 writes nodes; marked to run there.
  T025 turns green at the end of A3; noted in Dependencies.
- C3: domain doc updates (T128) trace to request.md's **Domain changes**; the manual test (T129)
  traces to the request's manual test target.

**Rechecked at the end of `/mich-implement` (2026-12-16):** all five still pass against the list
as it now stands. The one change found during the run, the code file place for a folder code
path (found in the T129 manual test), was added as T131–T133, test-first in the Unit Tests suite;
no other suite's When to use calls for it. The task notes record the other places the build
differs from the plan (T105, T108, T111, T116, T123–T127, T129).
