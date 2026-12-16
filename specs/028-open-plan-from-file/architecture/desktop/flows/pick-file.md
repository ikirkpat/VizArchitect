# Flow 2: Pick the file (request 2, 2.1)

```mermaid
flowchart LR
  subgraph ViewModels
    C[AppSessionViewModel.OpenFile]
    R{extension}
  end
  subgraph Dialogs
    P[IDialogService.PickSystemOrPlanFileToOpen NEW<br/>title: Open a system or plan file; .vas and .vap]
    E[IDialogService.ShowError]
  end
  C --> P
  P -- null --> X([nothing happens])
  P -- path --> R
  R -- .vas --> S[Flow 3]
  R -- .vap --> Pl[Flow 4]
  R -- other --> E
  E -. DialogText.NotSystemOrPlanFileFormat NEW, D2 .-> A([Architect])
```
