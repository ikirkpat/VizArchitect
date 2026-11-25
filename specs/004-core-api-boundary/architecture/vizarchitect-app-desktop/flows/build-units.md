# Flow: See and change build units (request breakdown 7, 7.1)

```mermaid
flowchart TB
  U((Architect)) -->|drill in; right-click menus; Delete/Backspace| L

  subgraph VM["App view models"]
    L[ComponentLevelViewModel:<br/>Add / Edit / Rename / Edit Code / Remove build unit]
    D[BuildUnitDialog / RenameBuildUnit / CodePathDialog VMs]
    F[CodePathFieldViewModel:<br/>CanBrowse from IOpenSystem.CodeLocation]
    ERR[ErrorMessage]
    RL[Reload: boxes from ComponentDto.BuildUnits,<br/>PreviousKey when Kind = BuildUnit]
  end

  subgraph Api["Core.Api"]
    CP[IOpenSystem.CodePathFor text]
    A[AddBuildUnit / EditBuildUnit / RemoveBuildUnit]
    CH[Changed IdChange?]
  end

  subgraph Core
    O[OpenSystemApi: new build unit change → Apply]
    C2[OpenSystem.CodePathFor]
  end

  L --> D --> F
  D -->|non-blank code path| CP --> C2
  D --> A --> O --> CH --> RL
  C2 -->|DomainRuleException| ERR
  O -->|DomainRuleException| ERR
```
