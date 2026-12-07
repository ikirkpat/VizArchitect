# D4 option A: On the owner thread

## Changes

| Layer | File | Change |
|---|---|---|
| ApiAdapters | `OpenSystemApi.MoveCodeNode` | `MoveEditsFor` merges the move alone on a copy to find the links, then applies one `SetPlanEntryChange` |

## Trade-offs

- ✅ Simplest; no cache.
- ⚠️ One more plan merge on the UI thread than other plan edits.

## Class diagram

```mermaid
classDiagram
  class OpenSystemApi { MoveCodeNode(); -MoveEditsFor() }
  OpenSystemApi --> SetPlanEntryChange
```

## Flow

```mermaid
flowchart LR
  subgraph Owner[owner thread]
    M[MoveCodeNode] --> E[MoveEditsFor: merge on a copy] --> A[Apply SetPlanEntryChange] --> R[RaiseChanged: rebuild planned view]
  end
```
