# Desktop flow: File → Save (request 1.1, 3, 7)

```mermaid
flowchart LR
  subgraph ViewModels
    VM[MainWindowViewModel.SaveOpenSystem]
  end
  subgraph Dialogs
    P[PickFolderToSave]
    E[ShowError reason]
  end
  subgraph CoreApi[Core.Api]
    K[ISystemSessions.CheckFolder folder]
    S[IOpenSystem.Save folder?]
  end
  subgraph Disk[System folder]
    V[(id.vas  CHANGED; old .vas deleted on an ID change)]
  end
  VM -- never saved --> P --> K
  K -- "NotUsable (holds a .vas / not empty)" --> E
  K -- Usable --> S
  VM -- saved before --> S
  S --> V
```

- No desktop code change: the picker, the check and the save call are as today; the file's name and
  the rename come from Core's store.
