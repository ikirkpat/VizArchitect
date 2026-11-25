# Flow: Breadcrumbs and going back up (request breakdown 1.3, 1.4, 1.6, 1.7)

```mermaid
flowchart TB
  U((Architect)) -->|click the system breadcrumb| SC
  U -->|File → New system / Open system| NS

  subgraph View
    SC[SystemMapView breadcrumb button<br/>→ BreadcrumbViewModel.Command]
    LC[MapCanvas.Level changed:<br/>shallower → system level's saved<br/>LevelScreenState, view as it was]
    NL[MapCanvas.Level = new system's level:<br/>new object, new state,<br/>auto layout, starting view]
  end

  subgraph VM["View models"]
    GS[SystemMapViewModel.GoToSystemLevel:<br/>Level = SystemLevelViewModel]
    BC[Breadcrumbs = system only]
    CUR[current breadcrumb:<br/>IsCurrent, command does nothing]
    RN[OnOpenSystemChanged:<br/>rebuild Breadcrumbs text<br/>after a system rename]
    MW[MainWindowViewModel:<br/>new SystemMapViewModel]
  end

  subgraph Core
    CH[OpenSystem.Changed]
  end

  SC --> GS --> BC
  GS --> LC
  SC -.->|on the level already shown| CUR
  CH --> RN
  NS --> MW --> NL
```

The breadcrumbs show `System name › Component name` on a Component level and `System name` on the
System level. Their text is rebuilt on every `Changed`, so a rename shows straight away.
