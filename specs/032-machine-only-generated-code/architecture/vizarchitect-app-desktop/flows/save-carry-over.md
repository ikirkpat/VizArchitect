# Flow: File → Save asks move / delete / leave (breakdown 2.4, 5, 5.1)

```mermaid
flowchart TB
  User([Architect]) --> Save["File → Save"]
  subgraph VM[View models]
    S["AppSessionViewModel.SaveOpenSystem CHANGED"]
  end
  subgraph Dialogs
    Ask["IDialogService.AskCodeArtifactsCarryOver NEW: Move / Delete / Leave / Cancel"]
  end
  subgraph Api[Core.Api]
    P["IOpenSystem.PendingCodeArtifactsMove NEW"]
    Sv["IOpenSystem.Save(folder, carryOver) CHANGED"]
  end
  Save --> S --> P
  P -->|null or FromHasData false| Sv
  P -->|FromHasData| Ask
  Ask -->|Cancel| Stop([nothing saved])
  Ask -->|Move / Delete / Leave| Sv
```

- The question names both folders ("This system's files" or the machine folder's path).
- Leaving the app with unsaved work goes through the same `SaveOpenSystem`, so it asks too.
