# Option: Canvas request

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `MapLevelViewModel.cs` | [CHANGED] raises `ViewRequested` with a new `MapViewRequest.RevealThread(threadId)`. |
| View models | `CommentThreadsViewModel.cs` | [CHANGED] `OpenAnchors` becomes anchor → optional thread filter; `OpenFiltered(anchor, threadId)`. |
| Map | `MapCanvas.Comments.cs` | [CHANGED] on the request, after layout, finds the marker holding the thread and calls `OpenFiltered`. |
| Map | `CommentLayer.cs` | [CHANGED] applies the filter. |

## Trade-offs

- ✅ Open state stays keyed by anchor, as today.
- ⚠️ The canvas decides which anchor to open, so the step can't be tested without the canvas.
- ⚠️ Must wait for layout; the request can be lost if the level reloads first.

## Flow

```mermaid
flowchart LR
  A[Level raises RevealThread] --> B[MapCanvas after layout]
  B --> C[finds marker with thread]
  C --> D[Comments.OpenFiltered anchor, id]
  D --> E[CommentLayer.Follow]
```
