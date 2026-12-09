# Flow: Save and share notes (desktop)

Request action **Save and share notes** (2), desktop side.

```mermaid
flowchart TB
  A["the agent replies (other app writes the plan file)"] --> B["Core: NotesChanged (no Changed, no reload, no toast)"]
  B --> C["SystemMapViewModel → shown level's CommentThreadsViewModel.Reload"]
  C --> D["markers and open threads update; unsaved plan changes untouched"]
  E["File → Save"] --> F["IOpenSystem.Save: keeps threads on disk; writes held notes of a never-saved plan"]
  G["File → Save As"] --> H["IOpenSystem.SavePlanAs: threads carried to the new file"]
```
