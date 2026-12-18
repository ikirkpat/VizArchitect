# Option A: Same app, worker mode

Each app's `Main` checks for `--read-worker` before anything else. In that mode it builds a small
service collection holding only the language adapters, then calls Core's `ReadWorker.Serve` over
its standard input and output and exits. Core starts the child with the command the app gave it in
`VizArchitectCoreOptions.ReadWorkerCommand` (its own `Environment.ProcessPath` plus
`--read-worker`).

## Changes

| Layer | File | Change |
|---|---|---|
| App (CLI) | `src/Apps/VizArchitect.App.Cli/Program.cs` | `[CHANGED]` checks `--read-worker` first; runs `ReadWorker.Serve` with the adapters |
| App (CLI) | `src/Apps/VizArchitect.App.Cli/Startup.cs` | `[CHANGED]` sets `ReadWorkerCommand`; a small `Adapters()` collection for worker mode |
| App (desktop) | `src/Apps/VizArchitect.App.Desktop/Program.cs` | `[CHANGED]` checks `--read-worker` before the plan-file hand-off and Avalonia |
| App (desktop) | `src/Apps/VizArchitect.App.Desktop/App.axaml.cs` | `[CHANGED]` sets `ReadWorkerCommand` |
| Core | `Generating/ReadWorker.cs` | `[NEW]` public; the child side: reads the request line, runs the adapter, writes JSON lines |
| Core | `Generating/ProcessCodeReads.cs` | `[NEW]` the parent side: starts the command, sends the request, takes the lines |
| Core | `ApiAdapters/VizArchitectCoreOptions.cs` | `[CHANGED]` `ReadWorkerCommand` (file + arguments) |
| Build | none | the apps already ship everything a read needs |

## Trade-offs

- ✅ No new project, no packaging or installer changes.
- ✅ The child has the exact adapters the parent has, so they can't drift apart in version.
- ⚠️ Each app's `Main` gets a second mode, which must run before any other start-up work (above all
  the desktop's single-instance plan-file hand-off).
- ⚠️ A desktop child pays for loading the desktop's single-file bundle (Avalonia included, though it
  never starts Avalonia).
- ⚠️ Under `dotnet run`, `Environment.ProcessPath` is the app's apphost, which works; under a test
  host it isn't. Core's tests use an in-memory `ICodeReads` instead.

## Shape

```mermaid
classDiagram
  class Program_Cli["Cli.Program [CHANGED]"]
  class Program_Desktop["Desktop.Program [CHANGED]"]
  class ReadWorker["ReadWorker [NEW]"] {
    +Serve(input, output, adapters)
  }
  class ProcessCodeReads["ProcessCodeReads [NEW]"]
  class ICodeReads["«port» ICodeReads [NEW]"]
  Program_Cli ..> ReadWorker : worker mode
  Program_Desktop ..> ReadWorker : worker mode
  ProcessCodeReads ..|> ICodeReads
  ProcessCodeReads ..> Program_Cli : starts own exe --read-worker
```

```mermaid
flowchart LR
  subgraph Parent["App process (parent)"]
    Run["GenerationRun"] --> PCR["ProcessCodeReads"]
  end
  subgraph Child["Same app exe --read-worker (child)"]
    Main["Program.Main"] --> RW["ReadWorker.Serve"] --> Ad["ICodeAdapter.Read"]
  end
  Code[("The user's code")]
  PCR -- "stdin: request line" --> Main
  Ad --> Code
  RW -. "stdout: progress / projects / result lines" .-> PCR
```
