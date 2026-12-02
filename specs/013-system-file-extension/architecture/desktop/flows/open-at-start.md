# Desktop flow: open the system file the app is started with (request 5.5, OQ7)

```mermaid
flowchart LR
  subgraph Startup
    A["App.CreateMainWindow: first of desktop.Args  NEW"]
  end
  subgraph Views
    W["MainWindow.Opened  NEW"]
  end
  subgraph ViewModels
    VM["MainWindowViewModel.OpenStartupSystemFile  NEW"]
    O["OpenSystemFile: shared with File → Open system  NEW"]
  end
  subgraph Dialogs
    E[ShowError message]
  end
  subgraph CoreApi[Core.Api]
    S[ISystemSessions.Open systemFile, null]
  end
  subgraph Disk[System folder]
    V[(name.vas + item files)]
  end
  A -- startupSystemFile --> VM
  A --> W --> VM
  VM -- none given --> Z[nothing: starts empty]
  VM --> O --> S --> V
  S -- IOpenSystem --> M[Show: new map]
  S -. SystemFolderException / IOException .-> E
```

- Only the first argument is used. A relative path is taken from the folder the app was started
  in (Core's `FolderOf` makes it full).
- It opens on `Opened`, not before, so an error box has the main window as its owner.
- No Core or Api change: it's the same `ISystemSessions.Open` as File → Open system.
