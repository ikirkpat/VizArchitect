# Flow: Set where the code is (request breakdown 5, 10)

```mermaid
flowchart TB
  U((Architect)) -->|Edit → Edit System Code Location, Ctrl/Cmd+L| E

  subgraph VM["App view models"]
    E[MainWindowViewModel.EditSystemCodeLocation →<br/>SystemMapViewModel.SetCodeLocation]
    D[CodeLocationDialogViewModel:<br/>reads CodeLocationsDto, CodeLocation;<br/>refuses Share with CannotShareReason]
    AP[ApplyCodeLocation]
    ERR[ShowError]
    SB[status bar CodeLocationText]
  end

  subgraph Api["Core.Api"]
    CL[IOpenSystem.CodeLocations / CodeLocation]
    M[SetMachineCodeLocation path]
    S[SetSharedCodeLocation path]
    P[PickCodeLocationSource source]
    CH[Changed]
  end

  subgraph Core
    O[OpenSystemApi → OpenSystem methods]
  end

  SETTINGS[(Machine settings)]

  E --> D --> CL
  D -->|OK| AP
  AP --> M --> O
  AP --> S --> O
  AP --> P --> O
  O --> SETTINGS
  O -->|DomainRuleException, IOException| ERR
  O --> CH --> SB
```
