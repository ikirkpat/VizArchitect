# Flow: Find the author (Core)

Request action **Find the author** (1). Each app hands Core its own finder (D4).

```mermaid
flowchart LR
  subgraph App["App startup"]
    A["AddVizArchitectCore(options.NoteAuthorFinder = app's GitNoteAuthorFinder)"]
  end
  subgraph Editing
    B["PlanNotes: first note write of the open system"] --> C{author kept?}
    C -->|yes| F
    C -->|no| D["INoteAuthorFinder.AuthorFor(code location in use)"]
    D --> E["NoteAuthor(name, isAgent), kept"] --> F["stamp note: author + IClock.Now"]
  end
  A -. registered .-> D
```
