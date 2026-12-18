# D2: How does a read tell the run about the build units it depends on?

## Decision (2026-12-17)

Option A, [early notice, no answer](early-notice.md).

## What this decision is solving

When reading build unit A finds that A uses another project B, the run must work out who owns B. It
could be an existing build unit, one planned earlier in the run, a new one, or an outside package.
If B needs reading, the run adds it. Your proposal: A's read raises a **build unit dependency
request** as soon as it knows about B, then keeps going. The parent makes sure B is read (starting
it if needed), waits for B to finish, and then answers A.

| Today | Where |
|---|---|
| A read's project references only come back in the finished result (`CodeReadResult.ProjectReferences`) | `src/Core/VizArchitect.CodePort/CodeReadResult.cs:25` |
| C#: the references are known as soon as the project is opened (`project.ProjectReferences`), long before the read ends | `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs:34`, `TargetResolver.cs:76` |
| TypeScript: the reader parses them when it loads the project | `src/Adapters/VizArchitect.CodePort.TypeScript/reader/src/projectLoader.ts:95` |
| The run maps each finished read in queue order. `OwnerOfProject` picks the owner and plans new build units, naming them against those planned so far, and chains never-generated ones onto the queue | `src/Core/VizArchitect.Core/Generating/GenerationRun.cs:134-301` |
| **A read never uses another build unit's result.** Mapping A only needs B's *owner key*, which comes from the system and the run's plan, never from B's read | `GenerationRun.cs:134-155`, `ReadMapping.cs:153-187` |
| Loops (A uses B, B uses A) read each once | `tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs:396` |

## What's fixed whatever is picked

- Reads run in a pool of at most N child processes at once (the generation limit). A read can
  start only when a slot is free.
- **Results are mapped in today's order**, never in the order reads finish. The parent replays
  today's queue: the requested build units in order, then each chained one in the order mapping
  finds it. It maps each read when its turn comes, waiting for that read if it isn't done yet. So
  new build units get the same names, IDs and components, and packages merge in the same order, as
  today. This keeps BC7 rejected.
- Reads are kept by project (adapter + full path), so one project is never read twice in a run.
- Which build units get read follows today's rules: requested ones, plus never-generated or new
  ones that the code uses.

## The question

> "Should a read tell the parent about each project it uses as soon as it knows (without waiting
> for an answer), wait for an answer before finishing as proposed, or not tell the parent until it
> finishes?"

## Why it matters

The answer decides how early a dependency's read can start, whether the language port changes,
and whether a run can freeze. Under [Service
Architecture](../../../../../docs/conventions/service-architecture.md) and the CodePort module doc,
adapters only read and "Core decides what to do with what it found". So whatever the read sends
must be facts about the code, never decisions.

## Options

| Option | File | Summary |
|---|---|---|
| A. Early notice, no answer | [early-notice.md](early-notice.md) | The adapter reports "projects found" as soon as it knows them. The parent starts any read today's rules would chain, right away, and never answers, because the read doesn't need one. |
| B. Request and wait (as proposed) | [request-and-wait.md](request-and-wait.md) | The read sends a dependency request, then waits (outside its slot) until the parent says the dependency has finished reading, and only then finishes. |
| C. Tell at the end | [after-read.md](after-read.md) | No port change. The parent learns a read's projects from its result, then starts any chained reads. |

## Recommendation

**A.** It keeps the part of your idea that speeds things up: a dependency starts reading as soon as
it's known. It drops the wait, because a read never uses its dependency's result. With no wait,
loops and full slots can't freeze the run. B is only better if a future language needs a
dependency's result while reading its dependents. C is better if changing the language port isn't
worth the time it saves, which happens when chains are short and most dependencies were already
generated.
