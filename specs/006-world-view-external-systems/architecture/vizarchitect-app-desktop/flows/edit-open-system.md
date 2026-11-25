# Flow: Change the open system's details with external systems present (request breakdown 1.4, OQ2; D1)

```mermaid
flowchart TB
  U((Architect)) -->|Edit system button| D

  subgraph VM["App view models"]
    D[SystemDetailsDialogViewModel: unchanged]
    ER[ErrorMessage; dialog stays open]
    RL[World level Reload: open system's box keeps its spot<br/>via ItemIdChange kind System]
  end

  subgraph Api["Core.Api"]
    ES[IOpenSystem.EditSystemDetails]
    CH[Changed + ItemIdChange kind System]
  end

  subgraph Core
    O[EditSystemDetailsChange → OpenSystem.Apply]
    S[SoftwareSystem.EditDetails:<br/>new ID or name can't match an external system's;<br/>components follow; link ends ForSystem old → new]
    P[(pending: system.json; on ID change every component<br/>and external system file, since each records its owner's ID)]
  end

  D --> ES --> O --> S --> P
  S -->|DomainRuleException| ER
  O --> CH --> RL
```
