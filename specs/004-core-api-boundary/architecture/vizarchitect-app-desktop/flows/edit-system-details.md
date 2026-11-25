# Flow: Edit the system's details (request breakdown 4)

```mermaid
flowchart TB
  U((Architect)) -->|Edit system| E

  subgraph VM["App view models"]
    E[SystemMapViewModel.EditSystemDetails →<br/>SystemDetailsDialogViewModel filled from Current]
    A[Accept: ItemId.Parse, OptionalText]
    ERR[ErrorMessage]
    R[breadcrumbs, title reload]
  end

  subgraph Api["Core.Api"]
    I[IOpenSystem.EditSystemDetails id, name, description]
    CH[Changed IdChange null]
  end

  subgraph Core
    C[OpenSystemApi: Apply EditSystemDetailsChange]
  end

  E --> A --> I --> C --> CH --> R
  A -->|DomainRuleException| ERR
  C -->|DomainRuleException| ERR
```
