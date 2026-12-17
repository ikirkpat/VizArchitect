# Architecture doc changes

No new service, shared module or test suite from the decided parts. If D1 picks option B (a new
worker executable), add:
`/mich-docs-init-module-architecture "VizArchitect.ReadWorker" src/Apps/VizArchitect.ReadWorker`,
plus its row under **Deployed Services** packaging notes.

## `docs/architecture/services.md`

- **Shared Libraries → `VizArchitect.Core`**, Purpose: replace "generating build units' code
  through language adapters (passing their progress on to the caller with the build unit and the
  run's counts)" with "generating build units' code through language adapters in child read
  processes, up to this machine's generation limit at once (`generation.json`, 5 by default, or the
  caller's override), mapping results in request order so results match reading one after another,
  and starting a chained build unit's read as soon as a read reports the projects it found (passing
  each build unit's progress on to the caller, with the run's done and total counts and a finished
  report)".
- **`VizArchitect.Core.Api`**, Purpose: add "`GenerateCode` / `RefreshAllCode`'s optional
  `buildUnitsAtOnce`; `GenerationProgressDto` names its build unit and the run's done count".
- **`VizArchitect.CodePort`**, Purpose: add "`CodeReadProgress.ProjectsFound`, the projects a read
  references, reported as soon as the adapter knows them".
- **`VizArchitect.CodePort.Net`** and **`VizArchitect.CodePort.TypeScript`**, Purpose: add "reports
  the projects found right after loading the project".
- **Deployed Services → `VizArchitect.App.Cli`**, Purpose: replace "(a line for each stage of each
  build unit and each member read, with build unit and member counts)" with "(a line for each stage
  of each build unit and each member read, with the run's done and total build units, lines from
  build units read at once mixed); both take `--parallel <n>` to read up to n build units at once
  for that run".
- **Deployed Services → `VizArchitect.App.Desktop`**, Purpose: replace "(showing what's being read on
  the loading screen while it reads: the build unit and its count in the run, the stage, and the
  member and its count)" with "(reading up to this machine's generation limit of build units at
  once, and showing on the loading screen how many are done out of the run's total and a line for
  each build unit being read: its stage, and the member and its count)".

## `docs/architecture/service-level-diagram.md`

- **Data Stores** subgraph: add node
  `GenerationSettings[("Machine generation settings\ngeneration.json (build units at once)")]`.
- Arrows:
  `DesktopApp -->|"local file I/O: read on each Generate / Refresh"| GenerationSettings` and
  `CliApp -->|"local file I/O: read on code generate / refresh-all"| GenerationSettings`.
- Change `DesktopApp -->|"local file I/O: read only, on Generate / Refresh"| UserCode` to
  `"read only, on Generate / Refresh, in child read processes, up to the generation limit at once"`;
  the same for `CliApp`.
- **Caveats**: add "Generating starts child read processes, up to the machine's generation limit at
  once (5 by default). Each reads one build unit's code and answers its parent on standard output.
  A child never touches the system folder, its edit lock or any setting. The parent keeps the lock
  and applies everything as one change. Both apps share `generation.json`, which has no screen yet
  and is edited by hand."
- **Relationship Reference**: add rows for both apps → Machine generation settings, "Local file I/O
  (JSON)", "`JsonGenerationSettings` in `VizArchitect.Core`; `generation.json` beside the code
  location settings file; missing or bad → 5". Change the "The user's code" rows' notes to "…called
  by Core's `CodeGeneration` through `ICodeReads`, one child read process per build unit (which
  program: D1)".

## `docs/architecture/modules/VizArchitect.Core.md`

- **Project layout → `Generating/`**: replace the paragraph with: "`CodeGeneration` runs one
  generation (or a Refresh All) with a generation limit (the caller's, or `IGenerationSettings`'s).
  `GenerationRun` queues the requested build units in order and starts each read through `ReadPool`,
  which runs at most the limit at once through the `ICodeReads` port and keeps reads by adapter +
  full path, so each project is read once. `GenerationRun` maps finished reads in queue order
  (`MapInOrder`), never in the order they finish, so planned build units (`BuildUnitNaming`), chained
  ones and the package merge (`RunPackages`) come out as they would reading one after another. When a
  read reports `ProjectsFound`, `OnProjectsFound` starts, right away, the reads today's ownership rule
  would chain. Nothing waits on another read, so loops finish. `BuildUnitProgress` passes each report
  on under the run's report lock, with `RunCounts`' done and total and a `Finished` report when the
  read ends. If the run throws, `ReadPool.StopAll` stops every read still going. `ICodeReads`'
  production implementation starts a child per read (D1); Core's tests use an in-memory one.
  (Matching, `ReadMapping` and `CodeLocationPaths` as before.)"
- **Project layout → `Settings/`**: add "`IGenerationSettings` / `JsonGenerationSettings` keep this
  machine's generation limit (`buildUnitsAtOnce`) in `generation.json`; a missing file or a value
  that isn't a whole number of 1 or more gives 5. Read only; no screen writes it yet."
- **Registration section**: add "`JsonGenerationSettings` takes `GenerationSettingsFilePathInUse()`
  (`generation.json` beside the code location settings file); `AddVizArchitectCore` registers
  `IGenerationSettings` and `ICodeReads`."
- **Testing section**: add "Generation tests use the in-memory `ICodeReads`, which can finish reads
  in any order, to prove results don't depend on the order reads finish."

## `docs/architecture/modules/VizArchitect.Core.Api.md`

- The `GenerateCode` / `RefreshAllCode` paragraph: add "an optional `buildUnitsAtOnce` (1 or more;
  null uses this machine's setting). Reports still come one at a time, but from several build units
  at once: each names its `BuildUnit`, and the run's `BuildUnitsDone` and `BuildUnitTotal`. A
  `Finished` report ends a build unit's read."

## `docs/architecture/modules/VizArchitect.CodePort.md`

- The progress section (after "While it reads, an adapter reports its progress"): add "As soon as it
  knows them, and at most once, it reports the projects the code references with
  `CodeReadProgress.ProjectsFound(paths)`: the same paths its result's `ProjectReferences` will hold.
  It's only a fact about the code; Core decides what to do with it. An adapter that never sends it
  still works."
- Testing (fake adapter line): add "and can report projects found".

## `docs/architecture/modules/VizArchitect.CodePort.Net.md` and `VizArchitect.CodePort.TypeScript.md`

- Progress section: add "reports `ProjectsFound` right after the project is opened (C#: from the
  loaded project's references; TypeScript: a `projects` line the reader writes after loading
  `tsconfig` / `package.json`)".

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

- The generation progress entry (`GenerationProgressViewModel`): replace "keeps only the latest
  report" with "keeps a `BuildUnitProgressLineViewModel` per build unit being read (added on its
  first report, removed on `Finished`) and the overall 'X of Y build units done', posting at most one
  UI update at a time".

## `docs/architecture/components/vizarchitect-app-cli/components.md`

- The `ProgressLog` entry: "`[done/total]`; no line for a `Finished` report; lines from build units
  read at once mix". The `CodeCommands` entry: "`--parallel <n>` (`OptionNames.Parallel`) on
  `generate` and `refresh-all`, refused under 1".
