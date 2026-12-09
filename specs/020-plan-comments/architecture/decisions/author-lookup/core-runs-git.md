# D4 option A: Core runs git

## Changes

| Layer | File | Change |
|---|---|---|
| Core Planning/Feedback | `INoteAuthorFinder` [NEW] | `AuthorFor(codeLocation)` → `NoteAuthor` |
| Core Settings | `GitNoteAuthorFinder` [NEW] | Runs `git -C <code location> config user.email` (2 s timeout), then `git config --global user.email`, then `Environment.UserName`; `IsAgent` from `FrontEnd` |
| Core ApiAdapters | `ServiceCollectionExtensions` | Registers it with the options' `FrontEnd` |
| Docs | external dependencies, service-level diagram | git, as an optional outside program Core starts |

## Trade-offs

- ✅ Git's own answer, including includes and per-folder settings.
- ✅ One copy, shared by both apps.
- ✅ No git installed, or no code location: falls back to the general email or the login name.
- ⚠️ Core starts an outside program for the first time; it's behind a port, so tests fake it.
- ⚠️ Up to two short process runs per note; the result is kept for the open system's life.

## Class diagram

```mermaid
classDiagram
  class INoteAuthorFinder {
    <<interface>>
    +AuthorFor(codeLocation) NoteAuthor
  }
  class GitNoteAuthorFinder
  class PlanNotes
  INoteAuthorFinder <|.. GitNoteAuthorFinder
  PlanNotes --> INoteAuthorFinder
```

## Flow: finding the author

```mermaid
flowchart LR
  A[PlanNotes] --> B[GitNoteAuthorFinder]
  B --> C{git config in code location}
  C -->|email| Z[NoteAuthor]
  C -->|none| D{git config --global}
  D -->|email| Z
  D -->|none| E[login name] --> Z
```
