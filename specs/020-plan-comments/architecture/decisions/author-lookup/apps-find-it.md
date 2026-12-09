# D4 option C: Each app finds it

## Changes

| Layer | File | Change |
|---|---|---|
| Core Api | `INoteAuthorFinder` [NEW] | The port, in Core.Api so apps can implement it |
| Core ApiAdapters | `VizArchitectCoreOptions` | `NoteAuthorFinder`, set by each app |
| Desktop Launching | `GitAuthorFinder` [NEW] | Runs git (desktop already starts programs here); person |
| CLI Running | `GitAuthorFinder` [NEW] | The same steps again; agent |

## Trade-offs

- ✅ Matches "each app finds it its own way" literally; a future app plugs in its own.
- ⚠️ Two copies of the same git steps today.
- ⚠️ The CLI gains a layer job it doesn't have (starting programs).

## Class diagram

```mermaid
classDiagram
  class INoteAuthorFinder {
    <<interface>>
    +AuthorFor(codeLocation) NoteAuthorDto
  }
  class DesktopGitAuthorFinder
  class CliGitAuthorFinder
  INoteAuthorFinder <|.. DesktopGitAuthorFinder
  INoteAuthorFinder <|.. CliGitAuthorFinder
```

## Flow: finding the author

```mermaid
flowchart LR
  A[App startup] -->|options.NoteAuthorFinder| B[Core PlanNotes]
  B --> C[app's GitAuthorFinder] --> D[git]
```
