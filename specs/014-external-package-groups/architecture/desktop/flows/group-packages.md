# Flow: Group Packages (request 3.1–3.4)

```mermaid
flowchart LR
  User([Architect]) --> I[Group Packages menu item]
  subgraph ViewModels
    I --> M[PackageGroupMenu: package names of shown selected packages, home = level scope]
    M --> D[PackageGroupDialogViewModel.ForAdd]
    D --> Dlg[IDialogService.ShowDialog: ID, name, description]
    Dlg -- OK --> A[Accept]
    Dlg -- Cancel --> N[nothing changes]
    A -- DomainRuleException --> Err[error shown, dialog stays open]
  end
  subgraph Core[Core.Api]
    A --> C[IOpenSystem.AddPackageGroup]
  end
  C --> Ch[Changed] --> Re[Level reloads: new closed group box]
```
