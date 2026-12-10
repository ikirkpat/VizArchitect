# Flow: the architect clicks a row

Breakdown 3 (3.1–3.4).

1. Go to the level for `ShowsIn`: none → world; the system → system level; a component →
   `OpenComponent`; a member → `OpenFlowLevel`; any other box → `OpenCode(ForBox)`.
2. On that level, `Reveal(thread)` (the row's `ListedThreadDto`): show each target box that's hidden (as `SelectAndCenter` does
   for the change list), then ask the comments to reveal the thread.
3. Once the level's threads are matched (now, or after its reload finishes), the thread opens alone
   at its marker, and the level selects its drawn boxes and lines and centers on them. An inside
   thread selects nothing.

```mermaid
flowchart LR
  subgraph UI[Views]
    Row[PlanCommentsList row click]
    CV["MapCanvas [CHANGED]<br/>center on boxes + lines,<br/>marker open look"]
    CL["CommentLayer [CHANGED]<br/>only open-alone thread"]
  end
  subgraph VM[View models]
    RV[PlanCommentRowViewModel.ShowCommand]
    SM["SystemMapViewModel.ShowThread [NEW]<br/>OpenView(ShowsIn)"]
    LV["MapLevelViewModel.Reveal [NEW]<br/>unhide target boxes<br/>(PlanItemRefs.BoxKeyOf)"]
    CT["CommentThreadsViewModel.Reveal [NEW]<br/>after Rematch: OpenAlone,<br/>raise ThreadRevealed"]
    SEL["Selection.Replace(boxKeys, lines)<br/>ViewRequested: center"]
  end
  subgraph API[Core.Api]
    TO["IOpenSystem.ThreadsOn(view)<br/>(level reload, existing)"]
  end
  Row --> RV --> SM --> LV --> CT
  CT -->|level not read yet| TO --> CT
  CT -->|ThreadRevealed| SEL --> CV
  CT --> CL
```
