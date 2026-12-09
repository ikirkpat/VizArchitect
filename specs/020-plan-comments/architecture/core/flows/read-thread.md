# Flow: Read a thread (Core)

Request action **Read a thread** (16).

```mermaid
flowchart LR
  A["IOpenSystem.Thread(id)"] --> B{plan open?}
  B -->|no| X[DomainRuleException]
  B -->|yes| C["ReadSnapshot: resolved threads"]
  C --> D{"found and not out of date?"}
  D -->|no| Y["DomainRuleException NoSuchThreadReasonFormat"]
  D -->|yes| E["ThreadMapper → ThreadDto"]
```
