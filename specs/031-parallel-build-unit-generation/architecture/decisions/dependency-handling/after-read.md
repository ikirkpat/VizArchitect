# Option C: Tell at the end

The language port doesn't change. The parent sees a read's project references only in its result.
When the replay maps that result (in today's order), the build units it chains start reading, up to
the limit.

## Changes

| Layer | File | Change |
|---|---|---|
| CodePort, adapters | none | unchanged |
| Core | `Generating/ReadPool.cs` | `[NEW]` the slots and the reads by project |
| Core | `Generating/GenerationRun.cs` | `[CHANGED]` replays today's order over the pool |

## Trade-offs

- ✅ The smallest change; the adapters don't change at all.
- ✅ No waiting on anything but a slot, so nothing can freeze.
- ⚠️ A chained build unit can't start until the read that found it is both done and mapped. A long
  chain (A → B → C, none generated before) still reads one after another.
- ⚠️ Refresh All gains less if many build units were never generated.

## Class diagram

```mermaid
classDiagram
  class GenerationRun["GenerationRun [CHANGED]"] {
    +ReadAll(requested)
    -MapInOrder()
  }
  class ReadPool["ReadPool [NEW]"]
  class ICodeReads["«port» ICodeReads [NEW]"]
  GenerationRun --> ReadPool --> ICodeReads
```

## Flow: using another build unit (breakdown 4)

```mermaid
flowchart LR
  A["A's read ends"] --> Map["map A (today's order)"] --> Rule{"B owner"}
  Rule -- "never generated / new" --> Start["ReadPool: start B"]
  Rule -- "otherwise" --> Done["nothing to start"]
```
