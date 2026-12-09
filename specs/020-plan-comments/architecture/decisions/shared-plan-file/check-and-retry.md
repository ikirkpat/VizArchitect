# D2 option B: Check and retry

No guard file. A write reads the plan file and its stamp (size and last write time), makes its
change, and just before the move checks the stamp again. If it moved, it starts over (up to 5
times).

## Changes

| Layer | File | Change |
|---|---|---|
| Core Storage | `PlanFileRetry` [NEW] | `Update(planFile, change)`: read, change, recheck stamp, move or retry |
| Core Storage | `JsonPlanNoteStore` [NEW] | Updates threads through `PlanFileRetry` |
| Core Storage | `JsonSystemFolderStore.WritePlan` | Rereads `threads` and writes through `PlanFileRetry` |
| Docs | Core module doc | How plan files are rewritten |

## Trade-offs

- ✅ No extra file anywhere.
- ⚠️ A small window stays open between the recheck and the move; two writes landing in the same
  few milliseconds can still lose one note.
- ⚠️ Last write times are coarse on some file systems, so two quick writes can look unchanged.

## Class diagram

```mermaid
classDiagram
  class PlanFileRetry {
    +Update(planFile, change) Task
  }
  class JsonPlanNoteStore
  class JsonSystemFolderStore
  JsonPlanNoteStore --> PlanFileRetry
  JsonSystemFolderStore --> PlanFileRetry
```

## Flow: a note write

```mermaid
flowchart LR
  A[read file + stamp] --> B[change threads]
  B --> C{stamp same?}
  C -->|yes| D[SafeFileWriter move]
  C -->|no| A
  D --> E[(plan .vap)]
```
