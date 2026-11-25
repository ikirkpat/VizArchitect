# Flow: The map and status bar keep up with every change (request breakdown 8, 9)

```mermaid
flowchart TB
  subgraph Core
    OC[OpenSystem.Changed SystemChangedEventArgs]
    OA[OpenSystemApi.OnCoreChanged:<br/>IdChange = SystemMapper.IdChangeOf change]
  end

  subgraph Api["Core.Api"]
    CH[IOpenSystem.Changed OpenSystemChangedEventArgs]
    CUR[Current: SystemDto]
  end

  subgraph VM["App view models"]
    LV[each MapLevelViewModel.Reload IdChange]
    SM[SystemMapViewModel: breadcrumbs, StatusText<br/>from Current.LastRefreshedAt, CodeLocationText]
    MW[MainWindowViewModel: Title, Save enabled]
  end

  subgraph View
    V[MapCanvas, breadcrumbs, empty hint, status bar, title]
  end

  OC --> OA --> CH
  CH --> LV --> CUR
  CH --> SM --> CUR
  CH --> MW
  LV --> V
  SM --> V
  MW --> V
```

Save and code location changes raise `Changed` with no `IdChange`, as Core's `Change` is null for
them today.
