# D4 option B: Reuse the check

## Changes

| Layer | File | Change |
|---|---|---|
| ApiAdapters | `OpenSystemApi` | `CodeMoveCheckFor` keeps its answer (`MovePreparation`: node, target, snapshot, edits) in a field; `MoveCodeNode` uses it when its node, target and snapshot match the current ones, else works the edits out itself (option A's path) |
| ApiAdapters | `MovePreparation` | New small record: what a check worked out, for the write to reuse |

## Trade-offs

- ✅ The link working-out happens once, in the background; the owner thread does only what every
  plan edit does.
- ✅ No API change: callers check, then move, as they would anyway.
- ⚠️ A cache with a rule to keep right: only reuse when the snapshot is the current one.
- ⚠️ The command line gains nothing (it has no UI thread), but loses nothing either.

## Class diagram

```mermaid
classDiagram
  class OpenSystemApi {
    CodeMoveCheckFor() keeps lastPreparation
    MoveCodeNode() reuses it if current
    -MoveEditsFor()
  }
  class MovePreparation { <<record>> Node; Target; Snapshot; Edits }
  OpenSystemApi --> MovePreparation
  OpenSystemApi --> SetPlanEntryChange
```

## Flow

```mermaid
flowchart LR
  subgraph BG[background]
    C[CodeMoveCheckFor on the snapshot] --> P[MovePreparation]
  end
  subgraph Owner[owner thread]
    M[MoveCodeNode] --> Same{preparation for this move and the current snapshot?}
    Same -- yes --> A[Apply SetPlanEntryChange with its edits]
    Same -- no --> E[MoveEditsFor, then apply]
    A --> R[RaiseChanged]
    E --> R
  end
  P --> Same
```
