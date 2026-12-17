# D1: Where does each build unit's read run?

## Decision (2026-12-17)

Option C, [in the same app, on tasks](in-app-tasks.md). First deferred, then picked after the user
asked why a read couldn't just run on `Task.Run`. Option C was added then. BC6 in the request is
narrowed to errors a read throws.

## What this decision is solving

Each build unit's read must move out of the app's own process, into a child process the run
starts. Something has to be that child: an executable that has the language adapters and can be
told "read this project" and answer with the result.

| Today | Where |
|---|---|
| Reads run inside the app's process, through `ICodeAdapter.Read` | `src/Core/VizArchitect.Core/Generating/GenerationRun.cs:84` |
| The adapters are registered by each app at startup | `src/Apps/VizArchitect.App.Cli/Startup.cs:23-24`, `src/Apps/VizArchitect.App.Desktop/App.axaml.cs:47-48` |
| The desktop's `Main` already checks its arguments before starting Avalonia (to hand a plan file to a running app) | `src/Apps/VizArchitect.App.Desktop/Program.cs:17-24` |
| The CLI's `Main` builds DI and runs one command | `src/Apps/VizArchitect.App.Cli/Program.cs:21-34` |
| Each app ships as its own single-file executable, with Roslyn's BuildHost folders and the TypeScript reader beside it; the two apps are packaged separately | `docs/architecture/services.md` (Deployment) |
| The TypeScript adapter already starts a child per read (`node reader.js`) and talks to it in JSON lines on standard output | `src/Adapters/VizArchitect.CodePort.TypeScript/NodeReader.cs:22-66` |

## What's fixed whatever is picked

(The first four points were written for A and B, the child-program options. Under C there's no
child and no message format; a read is a plain call on a task.)

- The parent talks to each child the way the TypeScript reader already does: the parent writes one
  request line (adapter ID and full project path) on the child's standard input. The child writes
  JSON lines on standard output: progress lines, an optional "projects found" line (D2), then one
  result line. Standard error is kept for a crash message.
- One child per build unit read. It exits when its read is done.
- Core owns both ends of the conversation: `ProcessCodeReads` on the parent side and `ReadWorker`
  on the child side. The adapters stay exactly as they are and never know they run in a child.
- A child never touches the system folder, the edit lock or any setting.

## The question

> "Should each read run in a child program (the app itself in a worker mode, or a new worker
> executable), or on a task inside the app?"

## Why it matters

[Service Architecture](../../../../../docs/conventions/service-architecture.md) says not to plan new
projects or assemblies without asking. A new executable also has to be built, packaged and shipped
beside both apps by `builders/` (three platforms and two apps). Starting the app itself again
adds no project, but it puts a second "mode" into each app's `Main`, before any app start-up work.

## Options

| Option | File | Summary |
|---|---|---|
| A. Same app, worker mode | [same-app-worker-mode.md](same-app-worker-mode.md) | Each app starts its own executable with a hidden `--read-worker` argument; `Main` sees it first, registers only the adapters, and runs Core's `ReadWorker`. |
| B. New worker executable | [new-worker-project.md](new-worker-project.md) | A new console project, `VizArchitect.ReadWorker`, holding the adapters and `ReadWorker`, shipped beside both apps; the apps start it. |
| C. Same app, on tasks | [in-app-tasks.md](in-app-tasks.md) | No child program: each read runs on `Task.Run` in the app's own process, at most N at once. (Added after the user asked.) |

## Recommendation

**C** (updated when C was added). It gets the same speed-up with none of the child-program
machinery. A and B only win if hard crashes or memory use in one process turn out to matter.

Original recommendation, between A and B only:

**A.** It adds no project and no packaging work. Each app already ships everything a read needs
(the adapters, the BuildHost folders, the TypeScript reader), so its own executable can be the
worker. B is the better choice if the desktop's start-up (single-file extraction, Avalonia
assemblies) proves too slow for a child started per build unit, or if a third app ever needs
the same reading.
