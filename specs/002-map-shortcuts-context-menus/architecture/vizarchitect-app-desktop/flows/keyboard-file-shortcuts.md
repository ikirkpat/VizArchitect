# Flow: New, open and save with the keyboard (request breakdown 4, 5, 6)

```mermaid
flowchart TB
  U((Architect)) -->|Ctrl/Cmd + N, O or S| HK

  subgraph View["MainWindow"]
    HK[File menu item HotKey<br/>gesture built from the platform's<br/>command modifier at startup]
  end

  subgraph VM["MainWindowViewModel"]
    N[NewSystemCommand]
    O[OpenSystemCommand]
    S[SaveCommand<br/>CanExecute: unsaved work]
    G[UnsavedWorkGuard.ConfirmLeave]
  end

  subgraph Core
    SS[SystemSessions.CreateNew / Open]
    OS[OpenSystem.Save]
  end

  HK -->|N| N --> G
  HK -->|O| O --> G
  G -->|ok| SS
  HK -->|S, if enabled| S --> OS
  HK -->|S, disabled| X[nothing happens]
```

The menu items show the same gesture (`InputGesture`). The view models don't change.
