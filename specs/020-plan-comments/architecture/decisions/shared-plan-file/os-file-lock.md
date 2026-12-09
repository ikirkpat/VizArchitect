# D2 option C: OS lock on the plan file

A write opens the `.vap` itself with no sharing (`FileShare.None`), reads it, changes it, and
writes it back in place through the same open file, so the other app can't open it until it's done.

## Changes

| Layer | File | Change |
|---|---|---|
| Core Storage | `LockedPlanFile` [NEW] | Opens with no sharing, reads, rewrites in place, retries while taken |
| Core Storage | `JsonPlanNoteStore` [NEW] | Updates threads through `LockedPlanFile` |
| Core Storage | `JsonSystemFolderStore.WritePlan` | Writes plan files in place through `LockedPlanFile`, not `SafeFileWriter` |
| Docs | Core module doc | Plan files become an exception to "Every file write goes through `SafeFileWriter`" |

## Trade-offs

- ✅ No extra file; the OS lets go if the app crashes.
- ⚠️ Writing in place breaks "every file write goes through `SafeFileWriter`": a crash mid-write
  can leave a half-written plan file.
- ⚠️ Behaves differently per OS (advisory on Linux and macOS for other programs; a move over an
  open file fails on Windows).

## Class diagram

```mermaid
classDiagram
  class LockedPlanFile {
    +Update(planFile, change) Task
  }
  class JsonPlanNoteStore
  class JsonSystemFolderStore
  JsonPlanNoteStore --> LockedPlanFile
  JsonSystemFolderStore --> LockedPlanFile
```

## Flow: a note write

```mermaid
flowchart LR
  A[open .vap, no sharing] -->|taken: retry| A
  A --> B[read, change threads]
  B --> C[rewrite in place, close]
  C --> D[(plan .vap)]
```
