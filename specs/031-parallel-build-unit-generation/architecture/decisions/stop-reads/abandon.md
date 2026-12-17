# Option C: Abandon them

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `ReadPool.cs` | `Stop()`: starts nothing new; results that come later are dropped |

## Trade-offs

- ✅ The error shows straight away; no port change.
- ⚠️ Reads keep using CPU and memory in the background. In the desktop app, a new run could start
  while they're still going, with more than N reads at once (breaks "the machine stays usable").

## Flow (breakdown 8.3)

```mermaid
flowchart LR
  Err["exception in mapping"] --> Stop["pool.Stop"] --> Throw["rethrow now"]
  Stop -.-> BG["reads finish in background, ignored"]
```
