# D2 option A: Lock file beside the plan

`PlanFileGuard` makes `<plan>.vap.notes-lock` with "create only if missing", runs one
read-change-write of the plan file, then deletes it. A taken guard is retried every 25 ms for up to
2 seconds; a guard file older than 10 seconds is stale and is broken.

## Changes

| Layer | File | Change |
|---|---|---|
| Core Storage | `PlanFileGuard` [NEW] | `Hold(planFile, work)`: take, run, let go; retry; break stale |
| Core Storage | `JsonPlanNoteStore` [NEW] | Every thread update runs inside `PlanFileGuard.Hold` |
| Core Storage | `JsonSystemFolderStore.WritePlan` | Inside `PlanFileGuard.Hold`: reread the file's `threads`, write them with the plan |
| Core Storage | `JsonSystemFolderStore` stamps and folder check | Leave out `*.notes-lock`, like `.vizarchitect.lock` |
| Core Storage | `FileSystemFolderWatcher` | Ignores `*.notes-lock` touches |
| Docs | Core module doc, external dependencies | The guard file, and that teams keep it out of version control |

## Trade-offs

- ✅ No lost notes, on any OS.
- ✅ Same idea as the edit lock record, which the team already knows.
- ✅ A crash leaves at most a stale guard, broken 10 seconds later.
- ⚠️ One more short-lived file next to each plan, including plans kept outside the system folder.
- ⚠️ A write can wait up to 2 seconds if the other app is mid-write; after that it fails as a disk
  error the user can retry.

## Class diagram

```mermaid
classDiagram
  class PlanFileGuard {
    +Hold(planFile, work) Task
  }
  class JsonPlanNoteStore
  class JsonSystemFolderStore
  JsonPlanNoteStore --> PlanFileGuard
  JsonSystemFolderStore --> PlanFileGuard
```

## Flow: a note write while the other app saves

```mermaid
flowchart TB
  subgraph Desktop
    A[Save plan] --> B[PlanFileGuard.Hold]
    B --> C[reread threads, write plan + threads]
  end
  subgraph CLI
    D[comment reply] --> E[PlanFileGuard.Hold]
    E -->|taken: wait 25 ms, retry| E
    E --> F[reread threads, add reply, write]
  end
  G[(plan .vap)]
  H[(plan .vap.notes-lock)]
  B --- H
  E --- H
  C --> G
  F --> G
```
