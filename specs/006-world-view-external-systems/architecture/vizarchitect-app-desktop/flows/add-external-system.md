# Flow: Add an external system (request breakdown 2, 2.1, 2.2)

```mermaid
flowchart TB
  U((Architect)) -->|right-click empty space: Add external system| M

  subgraph View["Map / dialogs"]
    M[MapCanvas map menu → AddExternalSystemCommand]
    D[ItemDetailsDialog: ID, name, description]
  end

  subgraph VM["App view models"]
    W[WorldLevelViewModel.AddExternalSystem]
    DV[ExternalSystemDialogViewModel.ForAdd<br/>Accept: ItemId.Parse, IOpenSystem.AddExternalSystem]
    ER[ErrorMessage; dialog stays open]
    RL[Reload: new gray box where right-clicked]
  end

  subgraph Api["Core.Api"]
    AE[IOpenSystem.AddExternalSystem]
    CH[Changed]
  end

  subgraph Core
    O[OpenSystemApi → AddExternalSystemChange → OpenSystem.Apply]
    S[SoftwareSystem.AddExternalSystem:<br/>name not blank; ID and name unique among external systems<br/>and not the open system's]
    P[(pending: write external-systems/id.json)]
  end

  M --> W --> DV --> D
  D -->|OK| DV --> AE --> O --> S --> P
  S -->|DomainRuleException| ER
  O --> CH --> RL
```
