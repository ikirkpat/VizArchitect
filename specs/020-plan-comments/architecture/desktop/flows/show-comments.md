# Flow: Show comments on the map (desktop)

Request actions **Show comments on the map** (9, 10) and **Look up a comment's nodes** (desktop
side).

```mermaid
flowchart TB
  subgraph Core["Core.Api"]
    A["IOpenSystem.ThreadsOn(level.ThreadView)"]
  end
  subgraph VM["ViewModels"]
    B["level reload done, or NotesChanged, or plan opened"] --> C["MapActivity.RunInBackground"]
    C --> A
    A --> D["CommentThreadsViewModel: match targets to drawn box keys and line keys (PlanItemRefs)"]
    D --> E["drop targets not drawn (hidden, closed, Diffs Only)"]
  end
  subgraph Map
    E --> F["CommentMarkerLayout.Place: one marker per thread group at its top-left drawn item; count per item; inside threads in the corner"]
    F --> G["MapCanvas.Comments draws circles with icon and count"]
    G -->|click marker| H["CommentThreadsViewModel.Toggle(anchor)"]
    H --> I["CommentLayer shows CommentThreadView beside the marker; others in the group highlighted"]
    I -->|click marker again| J[closes]
  end
  K["plan closed"] --> L["Comments cleared; markers gone"]
```
