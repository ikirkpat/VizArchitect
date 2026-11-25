# Flow: See the world view and move between levels (request breakdown 1, 1.1–1.4, 9)

```mermaid
flowchart TB
  U((Architect))

  subgraph View["Map"]
    BC[click "World" breadcrumb]
    DC[double-click a box / pick Open]
    CV[MapCanvas: lay out, Fit to View, Reset Layout<br/>same as other levels]
  end

  subgraph VM["App view models"]
    SM[SystemMapViewModel.GoToWorldCommand → Level = worldLevel]
    WL[WorldLevelViewModel.Reload:<br/>box for Current; IsExternal=false<br/>box per ExternalSystems; IsExternal=true<br/>line per system link]
    OB{OpenBox: is it the open system's box?}
    SL[SystemMapViewModel.GoToSystemLevel → System level]
    NO[nothing: external systems can't be opened]
    CR[Breadcrumbs: World › system › component]
    ED[Edit system button: SystemDetailsDialogViewModel, unchanged]
  end

  subgraph Api["Core.Api"]
    CUR[IOpenSystem.Current<br/>Id, Name, ExternalSystems, Integrations]
  end

  U --> BC --> SM --> WL --> CUR
  U --> DC --> OB
  OB -->|yes| SL
  OB -->|no| NO
  SM --> CR
  SL --> CR
  WL --> CV
  U -->|Edit system| ED
```

Opening or creating a system still starts on the System level (request OQ3).
