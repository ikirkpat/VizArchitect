# Flow: Show comments on a view (Core)

Request action **Show comments on the map** (9, 10), Core's part (D3).

```mermaid
flowchart TB
  A["IOpenSystem.ThreadsOn(view)"] --> B{plan open?}
  B -->|no| Z[empty list]
  B -->|yes| C["ReadSnapshot: resolved threads (look-up-targets)"]
  C --> D["ThreadsOnView.For(view)"]
  D --> E["on-node threads with a target that isn't the scope itself"]
  D --> F["inside threads whose Inside is the scope (or IsInsideWorld for the world view)"]
  E --> G["ThreadMapper → ThreadDto (IsMine from the app's author)"]
  F --> G
  G --> H([level matches targets to what it draws])
```
