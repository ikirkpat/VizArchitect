# Option A: Let them finish

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Generating/ReadPool.cs` | `[NEW]` `Stop()`: starts nothing new; `WhenIdle()` gives a task that ends when every read under way has ended |
| Core | `Generating/GenerationRun.cs` | on an exception: `pool.Stop()`, `await pool.WhenIdle()`, rethrow |

## Trade-offs

- ✅ No port or adapter change.
- ✅ Never more than N reads, even across a failed run and the next one.
- ⚠️ The error shows only once reads under way end (up to one C# read, tens of seconds for a large
  project), and only on a path that's a bug anyway.

## Flow (breakdown 8.3)

```mermaid
flowchart LR
  Err["exception in mapping"] --> Stop["pool.Stop: no new reads"] --> Wait["await pool.WhenIdle"] --> Throw["rethrow → app shows error"]
```
