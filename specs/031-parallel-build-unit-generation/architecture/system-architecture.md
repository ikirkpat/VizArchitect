# System architecture: generate build units side by side

No new services, projects or data stores; one new machine settings file. Each app still runs its own
copy of Core. Core now reads build units on tasks inside the app (`Task.Run`), up to the generation
limit at once, and still applies everything as one change.

```mermaid
flowchart LR
  subgraph Desktop["VizArchitect.App.Desktop [CHANGED]"]
    DVM["GenerationProgressViewModel\nX of Y done + a line per build unit [CHANGED]"]
  end
  subgraph Cli["VizArchitect.App.Cli [CHANGED]"]
    CC["code generate / refresh-all\n--parallel n [NEW]"] --> PL["ProgressLog [done/total] [CHANGED]"]
  end
  subgraph CoreLib["VizArchitect.Core [CHANGED]"]
    API["IOpenSystem.GenerateCode / RefreshAllCode\n(progress, buildUnitsAtOnce?) [CHANGED]"] --> GEN["GenerationRun\nreplays today's order [CHANGED]"]
    GEN --> POOL["ReadPool\nN slots, reads by project [NEW]"]
    POOL --> PORT["«port» ICodeReads [NEW]"]
    SET["IGenerationSettings\nbuild units at once [NEW]"]
    GEN --> SET
  end
  subgraph Tasks["Read tasks ×N (same app process, thread pool)"]
    TCR["TaskCodeReads: Task.Run [NEW]"]
  end
  subgraph Port["VizArchitect.CodePort [CHANGED]"]
    ICA["ICodeAdapter.Read(path, progress, cancel) [CHANGED]"]
    CRP["CodeReadProgress.ProjectsFound [NEW]"]
  end
  Settings[("generation.json\nmachine settings [NEW]")]
  Code[("The user's code")]

  DVM -- "GenerateCode(units, progress)" --> API
  CC -- "GenerateCode / RefreshAllCode(progress, n)" --> API
  PORT --> TCR --> ICA --> Code
  ICA -. "progress / projects found / result" .-> GEN
  SET --> Settings
  GEN -. "GenerationProgressDto" .-> DVM
  GEN -. "GenerationProgressDto" .-> PL
```

Nuances:

- **Same results as today.** `GenerationRun` maps finished reads in today's queue order (the
  requested build units, then each chained one in the order mapping finds it). It never maps in the
  order reads finish. So planned names and IDs, components, and the package merge are the same as
  reading one after another (BC7 rejected).
- **Nothing waits on a dependency** (D2). A read reports *projects found* when it opens its project.
  The parent starts any read today's rules would chain and never answers. A read only waits for a
  free slot, so loops and full slots can't freeze the run.
- **Each project is read once.** `ReadPool` keeps reads by adapter + full path. The early read of a
  project with no build unit yet is the same read its planned build unit gets later.
- **The generation limit** is `buildUnitsAtOnce` in `generation.json`, beside `code-editor.json`.
  When it's missing or not a whole number of 1 or more, it quietly means 5. The CLI's `--parallel`
  overrides it for one run, and the command line refuses a bad value before anything is read.
- **Stopping** (D4). If the run ends with an exception, `ReadPool` cancels the run's
  `CancellationToken`. Every adapter read takes it (C#: passed to project loading and checked
  between members; TypeScript: kills its `node`). The run waits for the reads to stop, then the
  exception leaves Core. So a failed run never leaves reads behind, and the token is ready for a
  future Cancel button.
- **Crashes** (BC6, narrowed). `TaskCodeReads` catches an exception a read throws and turns it into
  that build unit's code problem. A hard crash (out of memory, stack overflow) still ends the app.
- **Progress** (D3): one build unit per report, plus a `Finished` report when its read ends. Core
  passes reports on one at a time, under the run's lock.
- **Reads share the app** (D1). The adapters must be safe to run several reads at once. Each C# read
  already makes its own `MSBuildWorkspace` (and MSBuild's own BuildHost process), and the TypeScript
  adapter starts its own `node` per read. Integration tests prove it.
- **CLI reference docs** (`docs/cli/`) change in the same change: `--parallel`, `[done/total]`.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where does each build unit's read run? | [read-worker-host](decisions/read-worker-host/question.md) | Decided: in the same app, on tasks (option C, added on the user's question) |
| D2 | How does a read tell the run about the build units it depends on? | [dependency-handling](decisions/dependency-handling/question.md) | Decided: early notice, no answer |
| D3 | What does one progress report carry now that several build units are read at once? | [progress-shape](decisions/progress-shape/question.md) | Decided: one build unit per report |
| D4 | When a run fails partway, what happens to the reads still going? | [stop-reads](decisions/stop-reads/question.md) | Decided: cancel through the port |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in
  an API contract is in a flow chart. (No HTTP endpoints; the Core.Api calls and the CLI option
  are in the contracts.)
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**

- The generation limit setting was first drawn without a doc change. Its file and port were added
  to the Core module doc changes and the service-level diagram.
- The flow for 9 (two runs kept apart) was added, because reads now run alongside each other.
- When D1 was decided, the read and crash flow (3, 8.2) moved from D1's write-up into
  `vizarchitect-core/flows/read-one-build-unit.md`, and every "child process" was reworded to "read
  task".
