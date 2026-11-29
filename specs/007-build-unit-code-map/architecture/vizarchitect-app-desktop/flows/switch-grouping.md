# Flow: Switch between namespace and folder grouping (request 2.1)

```mermaid
flowchart TB
  U((Architect)) -->|View → Group Code by Folder toggle| C

  subgraph VM["App view models"]
    C[MainWindowViewModel.GroupByFolderCommand<br/>IsChecked = Current.CodeGrouping == Folder]
    R[every open level reloads on Changed]
    GO[SystemMapViewModel: a cached code level whose scope<br/>isn't in the new grouping → its build unit's level]
  end

  subgraph Api["Core.Api"]
    SG[IOpenSystem.SetCodeGrouping grouping]
  end

  subgraph Core
    CH[SetCodeGroupingChange → SoftwareSystem.SetCodeGrouping]
    P[(pending: system.json codeGrouping)]
    MB[CodeMapBuilder uses CodeGrouping<br/>for children and Path]
  end

  C --> SG --> CH --> P
  CH -->|Changed| R --> MB
  R --> GO
```

Namespaces don't exist in folder grouping and folders and files don't exist in namespace grouping,
so a level opened on one of them goes back up to its build unit. Type and member levels stay. The
choice is unsaved work, saved with the system (OQ7).
