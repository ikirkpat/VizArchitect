# Flow: File → Save As… (request 1.2)

```mermaid
flowchart TB
  User([Planner]) --> Menu["File → Save As… / Command+Alt+S (only while a plan is open)"]
  subgraph ViewModels
    Menu --> Folder{system has a folder?}
    Folder -->|no| PickFolder[PickUsableFolder, as Save does]
    PickFolder -->|backed out| Stop[nothing saved]
    Folder -->|yes| PickFile
    PickFolder --> PickFile[IDialogService.PickPlanFileToSave current file name, its folder]
    PickFile -->|backed out| Stop
  end
  subgraph CoreApi[Core.Api]
    PickFile --> SaveAs["IOpenSystem.SavePlanAs(path, folder)"]
  end
  SaveAs -->|ok| Done[title loses *; Save toast; later saves go to the new file]
  SaveAs -->|DomainRuleException / IOException / SystemFolderException| Error[message box; unsaved work kept]
  SaveAs -->|EditLockedException| Locked[read-only banner, as Save]
```
