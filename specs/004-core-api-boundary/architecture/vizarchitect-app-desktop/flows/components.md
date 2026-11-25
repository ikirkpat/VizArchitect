# Flow: See and change components (request breakdown 6)

```mermaid
flowchart TB
  U((Architect)) -->|right-click menus, Delete/Backspace| C

  subgraph VM["App view models"]
    C[SystemLevelViewModel:<br/>AddComponent / EditComponent / RenameComponent / RemoveComponent]
    D[ComponentDialogViewModel / RenameComponentDialogViewModel:<br/>ItemId.Parse, then call the Api]
    ERR[ErrorMessage]
    RL[SystemLevelViewModel.Reload IdChange:<br/>boxes from Current.Components,<br/>PreviousKey when Kind = Component]
    SM[SystemMapViewModel: re-key or drop<br/>component levels from IdChange / Current]
  end

  subgraph Api["Core.Api"]
    A[IOpenSystem.AddComponent / EditComponent / RemoveComponent]
    CH[Changed IdChange?]
    CUR[Current: SystemDto]
  end

  subgraph Core
    O[OpenSystemApi: new Add/Edit/RemoveComponentChange → Apply]
    MAP[SystemMapper.IdChangeOf EditComponentChange]
  end

  C --> D --> A --> O --> MAP --> CH
  C -->|Remove, confirmed| A
  O -->|DomainRuleException| ERR
  CH --> RL --> CUR
  CH --> SM
```
