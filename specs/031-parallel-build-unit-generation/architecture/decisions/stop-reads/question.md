# D4: When a run fails partway, what happens to the reads still going?

## Decision (2026-12-17)

Option B, [cancel through the port](cancel-token.md).

## What this decision is solving

Request 8.3 says that when a run is refused partway, nothing is kept and "any reads already going
are stopped". With reads on tasks (D1 = C), a read can't be killed the way a child program can.
.NET only stops work that checks a `CancellationToken` (a flag the work checks to see whether it
should quit early).

| Today | Where |
|---|---|
| Rule checks happen **before** any read (`RequireBuildUnit`, `BeginGenerating`) or **after** every read (`Apply`) | `src/Core/VizArchitect.Core/Generating/CodeGeneration.cs:55-58`, `:85-97` |
| So a failure while reads are going can only be an unexpected error in Core's own mapping | `GenerationRun.cs:134-155` |
| `ICodeAdapter.Read` takes no `CancellationToken`; nothing in generation does | `src/Core/VizArchitect.CodePort/ICodeAdapter.cs:32` |
| The TypeScript adapter's read is a `node` process it could kill; the C# read could check a token between members | `NodeReader.cs:22-66`, `ProjectReader.cs:15-44` |

## What's fixed whatever is picked

- Nothing a failed run read is ever applied; the error reaches the app as today.
- No new read starts once the run has failed.

## The question

> "When a run fails while reads are still going, should Core wait for them to finish, cancel them
> through the adapters, or leave them running in the background?"

## Why it matters

The answer decides whether the language port changes again, and whether a failed run could leave
more than N reads running when the next run starts (the machine-usable requirement).

## Options

| Option | File | Summary |
|---|---|---|
| A. Let them finish | [let-finish.md](let-finish.md) | The run waits for reads already going to end, drops their results, then throws. |
| B. Cancel through the port | [cancel-token.md](cancel-token.md) | `ICodeAdapter.Read` takes a `CancellationToken`; both adapters stop early when it's set. |
| C. Abandon them | [abandon.md](abandon.md) | Throw straight away; reads keep running in the background and their results are ignored. |

## Recommendation

**A.** A failure while reads are going can only come from a bug in Core's mapping, never from a
rule. So this path is rare, and making the error wait a few seconds costs little. A also never
breaks the limit or changes the port. B is better if a **Cancel** button for generating is coming
(it would need the same token). C is never better: it can leave more than N reads running.
