# Flow: List threads (Core)

Request action **List threads** (15).

```mermaid
flowchart TB
  A["IOpenSystem.Threads(filter)"] --> B{plan open?}
  B -->|no| X[DomainRuleException]
  B -->|yes| C["ReadSnapshot: resolved threads"]
  C --> D["ThreadFilters.Match"]
  D -->|On set| E["threads with that target found (normalized)"]
  D -->|IsWaitingForAgent| F["threads whose last note's author isn't an agent"]
  E --> G["ThreadMapper → ThreadDto, oldest first"]
  F --> G
```
