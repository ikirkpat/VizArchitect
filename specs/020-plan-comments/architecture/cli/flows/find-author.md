# Flow: Find the author (command line)

Request action **Find the author** (1), the command-line app's finder (D4).

```mermaid
flowchart LR
  A["Startup: options.NoteAuthorFinder = new GitNoteAuthorFinder(new ProcessGitConfig())"] -.-> B
  B["Core: INoteAuthorFinder.AuthorFor(code location)"] --> C["Running/GitNoteAuthorFinder"]
  C --> D["git -C <loc> config user.email"]
  D -->|none| E["git config --global user.email"]
  E -->|none, or git missing| F["Environment.UserName"]
  D -->|email| G["NoteAuthorDto(email, IsAgent: true)"]
  E -->|email| G
  F --> G
```
