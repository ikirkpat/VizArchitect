# Option: Open thread set

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `CommentThreadsViewModel.cs` | [CHANGED] `OpenThreadIds`; `OpenAlone(threadId)`; `Toggle(anchor, threadIds)` closes the anchor and its open-alone threads when either is open, else opens the anchor; `Rematch` drops IDs no longer shown. |
| Map | `CommentLayer.cs` | [CHANGED] per marker: all threads if the anchor is open, else only its threads in `OpenThreadIds`. |
| Map | `MapCanvas.Comments.cs` | [CHANGED] a marker draws open when its anchor or any of its threads is open; click passes the marker's thread IDs; highlight uses both. |

## Trade-offs

- ✅ Open state stays in the view model and is unit-testable.
- ✅ No timing between level layout and the request.
- ⚠️ Two kinds of "open" to keep in step in `Toggle` and `Rematch`.

## Class diagram

```mermaid
classDiagram
  class CommentThreadsViewModel {
    OpenAnchors
    OpenThreadIds [NEW]
    OpenAlone(threadId) [NEW]
    Toggle(anchor, threadIds) [CHANGED]
  }
  CommentLayer ..> CommentThreadsViewModel
  MapCanvas ..> CommentThreadsViewModel
```

## Flow

```mermaid
flowchart LR
  A[Level.Reveal] --> B[Comments.OpenAlone id]
  B --> C[CommentLayer.Follow]
  C -->|marker holds id, anchor closed| D[panel with only that thread]
```
