# Flow: Edit or rename an external system (request breakdown 3)

```mermaid
flowchart TB
  U((Architect)) -->|right-click external box: Edit / Rename| M

  subgraph View["Map / dialogs"]
    M[box menu built for an external box]
    D[ItemDetailsDialog or RenameDialog]
  end

  subgraph VM["App view models"]
    DV[ExternalSystemDialogViewModel.ForEdit /<br/>RenameExternalSystemDialogViewModel]
    ER[ErrorMessage; dialog stays open]
    RL[Reload: box keeps its spot via ItemIdChange → PreviousKey;<br/>lines follow the new ID]
  end

  subgraph Api["Core.Api"]
    EE[IOpenSystem.EditExternalSystem]
    CH[Changed + ItemIdChange kind ExternalSystem]
  end

  subgraph Core
    O[OpenSystemApi → EditExternalSystemChange → OpenSystem.Apply]
    S[SoftwareSystem.EditExternalSystem:<br/>same rules as add; re-point link ends on ID change]
    P[(pending: write its file; on ID change delete the old one<br/>and write the files of sources linking to it)]
  end

  M --> DV --> D
  D -->|OK| DV --> EE --> O --> S --> P
  S -->|DomainRuleException| ER
  O --> CH --> RL
```
