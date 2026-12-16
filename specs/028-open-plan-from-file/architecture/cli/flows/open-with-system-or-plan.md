# Flow 5: Command-line app (request 5): no change

```mermaid
flowchart LR
  Ag([Agent]) -- "--system x.vas / --plan y.vap" --> Cli[VizArchitect.App.Cli, unchanged] --> Api[ISystemSessions / IOpenSystem] --> Core[(system folder, plan file)]
```
