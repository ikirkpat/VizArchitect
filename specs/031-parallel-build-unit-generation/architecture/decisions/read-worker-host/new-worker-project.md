# Option B: New worker executable

A new console project, `src/Apps/VizArchitect.ReadWorker`, references `VizArchitect.Core` (for
`ReadWorker`) and both adapter projects. Each app's build copies it beside the app's executable
(like the TypeScript reader), and Core starts it from there.

## Changes

| Layer | File | Change |
|---|---|---|
| New project | `src/Apps/VizArchitect.ReadWorker/` | `[NEW]` `Program.Main` registers the adapters and runs `ReadWorker.Serve` |
| Build | `src/Apps/Directory.Build.targets`, `builders/assets/build-binaries.sh`, the three installer scripts | `[CHANGED]` publish the worker and ship it beside each app |
| Core | `Generating/ReadWorker.cs`, `Generating/ProcessCodeReads.cs` | `[NEW]` as in option A |
| Core | `ApiAdapters/VizArchitectCoreOptions.cs` | `[CHANGED]` `ReadWorkerCommand`, defaulting to the worker beside the app |
| Apps | `Startup.cs`, `App.axaml.cs` | `[CHANGED]` nothing but the option (if not defaulted) |
| Docs | `docs/architecture/services.md`, a new module doc | `[CHANGED]`/`[NEW]` `/mich-docs-init-module-architecture "VizArchitect.ReadWorker" src/Apps/VizArchitect.ReadWorker` |

## Trade-offs

- ✅ Each app's `Main` stays as it is; the worker starts small and fast (no Avalonia).
- ✅ One worker for both apps.
- ⚠️ A new project, which needs the user's permission (service architecture rule).
- ⚠️ Packaging changes on three platforms and two apps; the worker's version must match the app
  it ships beside.
- ⚠️ A third self-contained single-file executable adds its .NET runtime to each install's size.

## Shape

```mermaid
flowchart LR
  subgraph Parent["App process (parent)"]
    Run["GenerationRun"] --> PCR["ProcessCodeReads"]
  end
  subgraph Child["VizArchitect.ReadWorker [NEW] (child)"]
    Main["Program.Main"] --> RW["ReadWorker.Serve"] --> Ad["ICodeAdapter.Read"]
  end
  PCR -- "stdin: request line" --> Main
  RW -. "stdout: progress / projects / result lines" .-> PCR
```
