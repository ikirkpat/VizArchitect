# Flow: Edit system and Code location buttons (request breakdown 10)

Unchanged from request 001. Only the component buttons beside them are removed.

```mermaid
flowchart TB
  U((Architect))

  subgraph View["SystemMapView"]
    B[button row: Edit system, Code location]
  end

  subgraph VM_["SystemMapViewModel"]
    VM[EditSystemDetailsCommand /<br/>SetCodeLocationCommand]
  end

  subgraph Core
    OS[OpenSystem.Apply / code location methods]
  end

  U -->|Edit system / Code location| B --> VM --> OS
```
