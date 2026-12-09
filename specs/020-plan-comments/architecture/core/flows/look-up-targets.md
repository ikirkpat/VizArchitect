# Flow: Look up a comment's nodes (Core)

Request action **Look up a comment's nodes** (3, 4). Runs inside every thread read, on the
snapshot of the last `Changed` or `NotesChanged`.

```mermaid
flowchart TB
  A["ReadSnapshot: PlannedSystem.Shown + CodeIndex + threads"] --> B["ThreadResolver.FoundTargets(thread)"]
  B --> C{"target kind"}
  C -->|system, component, build unit, external system, package group| D["found by ID in the shown system"]
  C -->|code box, package| E["found by owner + key (CodeIndex)"]
  C -->|flow step| F["found by member + step key in its planned flow"]
  C -->|line| G["both ends found, and a saved link or any code link between them rolls up to the pattern (IntegrationCatalog.RollUpFor)"]
  D --> H["found targets"]
  E --> H
  F --> H
  G --> H
  H --> I{"any found? (inside: scope found; world: always)"}
  I -->|no| J["thread left out of every read; kept in the file"]
  I -->|yes| K["thread with found targets only"]
```
