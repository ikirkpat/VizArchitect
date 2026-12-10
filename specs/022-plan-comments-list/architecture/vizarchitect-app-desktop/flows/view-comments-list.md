# Flow: the architect views the comments list

Breakdown 2 (2.1–2.9). Reloads on plan open, `Changed` and `NotesChanged`; the read runs off the UI
thread, and a read that finishes after a newer one started is dropped.

```mermaid
flowchart LR
  subgraph UI[Views]
    P["PlanChangesPanel [CHANGED]<br/>collapse hides both lists"]
    L["PlanCommentsList [NEW]<br/>Comments (n), 'No comments yet', rows"]
  end
  subgraph VM[View models]
    S[SystemMapViewModel<br/>plan open / Changed]
    C["PlanCommentsViewModel.Reload [NEW]"]
    R["PlanCommentRowViewModel [NEW]<br/>first 3 names + '+N more',<br/>'Inside X' / 'World view',<br/>author, replies, last replier"]
  end
  subgraph API[Core.Api]
    T["IOpenSystem.ThreadList [NEW]"]
  end
  subgraph Core
    RS[ReadSnapshot.ResolvedThreads<br/>out-of-date left out, oldest first]
    TM["ThreadMapper.ListedOf [NEW]<br/>names via PlanItemNames,<br/>ShowsIn via ThreadShownPlace [NEW]"]
  end
  S --> C
  N[NotesChanged] --> C
  C -->|"RunAside, only with a plan open"| T --> RS --> TM
  TM -->|"ListedThreadDto[]"| C --> R --> L
  P --> L
```
