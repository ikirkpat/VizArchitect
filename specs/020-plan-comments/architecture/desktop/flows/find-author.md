# Flow: Find the author (desktop)

Request action **Find the author** (1), the desktop's finder (D4).

```mermaid
flowchart LR
  A["Core: INoteAuthorFinder.AuthorFor(code location)"] --> B["Launching/GitNoteAuthorFinder"]
  B --> C["IGitConfig.UserEmail(code location) → git -C <loc> config user.email"]
  C -->|none or no code location| D["IGitConfig.UserEmail(null) → git config --global user.email"]
  D -->|none, or git missing| E["Environment.UserName"]
  C -->|email| F["NoteAuthorDto(email, IsAgent: false)"]
  D -->|email| F
  E --> F
```
