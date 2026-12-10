# Flow: a thread gets into a plan (unchanged)

Breakdown 1. Already built. The only new effect: `NotesChanged` now also reloads the comments list.

```mermaid
flowchart LR
  subgraph UI[Views]
    M[Right-click Comment] --> D[CommentDialog]
  end
  subgraph VM[View models]
    C[CommentMenu / CommentDialogViewModel]
  end
  subgraph API[Core.Api]
    S[IOpenSystem.StartThread]
  end
  subgraph Core
    P[PlanThreads.Start] --> N[PlanNotes save]
  end
  subgraph Store
    F[(Plan file)]
  end
  D --> C --> S --> P --> N --> F
  N -.->|NotesChanged| L["PlanCommentsViewModel.Reload [NEW]"]
```
