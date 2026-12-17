# Option B: Request and wait (as proposed)

This option has the same "projects found" report as option A. The difference: after sending it,
the read must get an answer before it can hand back its result. The worker keeps reading in the
meantime. When it's done reading, it waits for the parent's "dependency ready" answer for each
project it named. The parent sends that answer when the dependency's read has finished, starting
the read first if needed. While a read waits, it gives up its slot so others can run.

## Changes

As in option A, plus:

| Layer | File | Change |
|---|---|---|
| Core | `Generating/ReadWorker.cs`, `ProcessCodeReads.cs` | `[CHANGED]` two-way conversation: a `ready` line from the parent to the child |
| Core | `Generating/ReadPool.cs` | `[CHANGED]` gives up and takes back slots around waits; answers when a dependency finishes |
| Core | `Generating/GenerationRun.cs` | `[CHANGED]` finds loops (A waits for B waits for A) and answers them straight away |

## Trade-offs

- ✅ Follows the proposal as written.
- ✅ Ready for a future language whose read needs a dependency's result.
- ⚠️ The wait buys nothing today: no read uses its dependency's result. It only makes each
  dependent finish later.
- ⚠️ Loops would freeze the run unless the parent finds them and answers early; full slots would
  freeze it unless waiting reads give theirs up. Both are extra rules that could go wrong.
- ⚠️ The child stays alive while waiting, holding a loaded project in memory.

## Class diagram

```mermaid
classDiagram
  class ReadPool["ReadPool [NEW]"] {
    +ReadOf(adapterId, fullPath, name)
    +ReleaseWhileWaiting(read)
    +AnswerWhenDone(dependency, waiting)
  }
  class LoopFinder["DependencyLoops [NEW]"] {
    +WouldLoop(waiting, dependency)
  }
  class GenerationRun["GenerationRun [CHANGED]"]
  GenerationRun --> ReadPool
  GenerationRun --> LoopFinder
```

## Flow: using another build unit (breakdown 4)

```mermaid
flowchart TB
  subgraph Child["Child: reading A"]
    Req["dependency request: B"] --> Rest["read the rest"] --> Wait["wait for 'B ready' (slot given up)"] --> Res["result"]
  end
  subgraph Parent["Parent"]
    St{"B's status"}
    Loop{"would loop?"}
    Go["start / wait for B"]
    Ans["answer 'B ready'"]
  end
  Req -.-> St --> Loop
  Loop -- yes --> Ans
  Loop -- no --> Go --> Ans
  Ans -. "ready line" .-> Wait
```
