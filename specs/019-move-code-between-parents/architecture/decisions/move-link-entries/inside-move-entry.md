# D1 option B: Inside the move entry

## Changes

| Layer | File | Change |
|---|---|---|
| Planning | `Planning/PlanFields.cs` | New `AddsLinks`, `RemovesLinks`: link texts kept on the move's `CodeNodeEntry` |
| Planning | `Planning/Entries/CodeNodeEntry.cs` | Applying the move also adds and removes those links on the shown copy |
| Planning | `Planning/PlannedSystem.cs` | Statuses: a link added or removed by a move entry is "new" or "removed" though it has no entry of its own |
| Planning | `Planning/PlanChangeTree.cs` | Lists those links under their source |
| Desktop / CLI | Revert Change on such a link | Must edit the move entry instead of dropping a link entry |

## Trade-offs

- ✅ Reverting the move undoes everything with no extra bookkeeping.
- ⚠️ Links without an entry of their own need special cases for status, change list, Diffs Only
  and Revert Change on the link.
- ⚠️ Encodes links as text inside another entry's fields, a new pattern.

## Class diagram

```mermaid
classDiagram
  class CodeNodeEntry { Edit: move + add/remove listed links [CHANGED] }
  class PlannedSystem { StatusOf: links from move entries [CHANGED] }
  class PlanChangeTree { links from move entries [CHANGED] }
  CodeNodeEntry --> SoftwareSystem
  PlannedSystem --> CodeNodeEntry
```

## Flow: move with link changes

```mermaid
flowchart LR
  subgraph Api[OpenSystemApi]
    M[MoveCodeNode] --> Ch[SetPlanEntryChange: one move edit with link fields]
  end
  subgraph Planning
    Ch --> O[OverlayMerge: CodeNodeEntry applies move and links]
  end
  O --> Plan[(plan entries)]
```
