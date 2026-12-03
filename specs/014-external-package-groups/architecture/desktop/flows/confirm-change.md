# Flow: confirm a change with a toast (request 9, D5)

```mermaid
flowchart LR
  User([Architect]) --> Act[any change: menu, dialog, drag, Delete, palette, plan menu, Save, Generate]
  subgraph Core[Core.Api]
    Act --> W[IOpenSystem write] --> Ch[Changed with Summary]
    Other[(Another app saves the folder)] --> FC[FolderChanged]
  end
  subgraph ViewModels
    Ch --> MW[MainWindowViewModel] --> TW[ToastWording.TextOf: action, names or count, target, in plan title]
    FC --> MW2[MainWindowViewModel] --> RT[ToastWording.ReloadedText]
    W -. some refused .-> Err[IDialogService.ShowError, as today]
  end
  subgraph Dialogs
    TW --> TS[IToastService.Show]
    RT --> TS
    TS --> N[AvaloniaToastService: WindowNotificationManager, stacked, fades, closable]
  end
```

Examples: "Serilog removed from group Logging", "3 items removed in plan Add payments", "Saved".
View-only actions never call a write, so they never toast.
