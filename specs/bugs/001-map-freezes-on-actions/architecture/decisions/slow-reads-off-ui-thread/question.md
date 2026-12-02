# D1: How do the slow reads run without freezing the window?

## Decision (2026-12-02)

A. Thread-safe reads, desktop runs them in the background ([thread-safe-reads.md](thread-safe-reads.md))

## What this decision is solving

The planner must be able to pan and zoom, and see the loading bar move, while a map action runs
(request OQ2 and non-functional requirements). So the slow work can't run on the UI thread. Today
every Core read runs there, and Core's state isn't safe to read from another thread.

| Today | Where |
|---|---|
| The click on a source point asks Core for targets synchronously | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:250` |
| Component and code levels ask Core for their code map synchronously in `Reload` | `ComponentLevelViewModel.cs:169`, `CodeLevelViewModel.cs:185` |
| Core reads the live system. With no plan open, writes change that same object in place | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:463`, `Editing/OpenSystem.cs:658` |
| The code index and spot finder are lazy fields, not safe across threads | `OpenSystemApi.cs:84–91`, `:610–616` |
| Folder-watcher and heartbeat callbacks change Core on the UI thread, even while other work is running | `Editing/OpenSystem.cs:36`, `:70` |

## Fixed whichever option is picked

- The real speed fixes stay in Core: the hash-set check for call targets, the faster code map
  build, and remembering plan statuses (see the system architecture). They do most of the work.
- Writes (add, remove, edit) stay synchronous on the UI thread. They're quick. The slow part is the
  reload that follows.
- The desktop's `MapActivity` runs the work, shows the bar after 250 ms, and makes other actions
  wait.
- A result that arrives after a newer change is thrown away.

## The question

> "Where does the work move off the UI thread, and how is Core kept safe while it's read from
> another thread?"

## Why it matters

- [VizArchitect.Core.Api](../../../../../../docs/architecture/modules/VizArchitect.Core.Api.md)
  says reads return values and writes return `void` or `Task`. It doesn't say which thread reads
  run on.
- No convention covers threading. Every option here is new to the codebase, and it decides what
  every front end (desktop, CLI, fakes) has to change.

## Options

| Option | File | Summary |
|---|---|---|
| A. Thread-safe reads, desktop runs them in the background | [thread-safe-reads.md](thread-safe-reads.md) | `IOpenSystem` keeps its signatures. Core's reads work from one unchanging copy of the state, taken once per change, so they're safe from any thread. The desktop runs the slow ones with `Task.Run`. |
| B. Async reads in the Api | [async-api-reads.md](async-api-reads.md) | `CodeMapFor` and `LinkTargetsFor` return `Task<…>`. Core takes the copy and runs the work in the background itself. Every caller changes to `await`. |
| C. A lock in Core | [core-lock.md](core-lock.md) | Core puts one lock around its state. The desktop runs the slow reads with `Task.Run`. A write waits for any read in progress. |

## Recommendation

**A.** It keeps the Api and the CLI as they are, and keeps the threading choice in the screen,
where the need is. The unchanging copy also makes Core's caches simple, since they belong to that
copy and go away with it. B would be better if more front ends needed background reads, since the
Api would then say plainly that these reads take a while.
