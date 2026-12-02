# Option C: A lock in Core

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `ApiAdapters/OpenSystemApi.cs` [CHANGED] | Every member takes one `lock` around its use of `OpenSystem`. |
| Core | `Editing/OpenSystem.cs` [CHANGED] | Watcher and heartbeat callbacks take the same lock. |
| Desktop | level view models [CHANGED] | Run the slow reads with `Task.Run`, as in option A. |

## Trade-offs

- ✅ No snapshot class. The smallest change to Core.
- ⚠️ A folder reload on the UI thread waits for a read in progress, so the window can still freeze
  for up to a second.
- ⚠️ `Changed` is raised while the lock is held, so a handler that reads Core again must not
  deadlock. That's easy to get wrong.
- ⚠️ Caches still need clearing on every change.

## Class diagram

```mermaid
classDiagram
  class OpenSystemApi { [CHANGED] -gate object (lock) }
  class OpenSystem { [CHANGED] callbacks lock gate }
  OpenSystemApi --> OpenSystem
```

## Flow (start a call)

```mermaid
flowchart LR
  subgraph Desktop
    Click --> TR["Task.Run"]
  end
  subgraph Core
    TR --> Lock["lock(gate)"] --> Verdicts --> Unlock[release]
  end
  Unlock --> Fill["Fill Linking on UI thread"]
```
