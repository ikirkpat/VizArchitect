# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  direction LR

  class MainWindowViewModel {
    SavePlanAsCommand [NEW]
    NewPlan: passes Save to… path [CHANGED]
    OpenPlan: list or Browse… [CHANGED]
    OpenPlanFile(path): system open → guard, OpenPlanFile; none → ask which system [CHANGED]
    OnFileHandedOver(path) [NEW]
  }
  class PlanDialogViewModel { SaveToPath; BrowseSaveToCommand  [CHANGED, new plans only] }
  class OpenPlanDialogViewModel { Plans with path for recent; BrowseCommand; PickedFile  [CHANGED] }
  class PlanSystemDialogViewModel { PlanTitle; SystemFilePath; IsSystemFileFound; UsePlansSystem; ChooseAnother; Chosen  [NEW] }
  class IDialogService { <<interface>> PickPlanFileToOpen() [NEW]; PickPlanFileToSave(suggestedName, startFolder) [NEW]; PickSystemFileToOpen(); ShowDialog(vm) }
  class IRunningApp { <<interface>> HandOver(path); Listen(); FileHandedOver  [NEW] }
  class UnsavedWorkGuard { ConfirmLeave; ConfirmSwitchPlan }
  class SystemMapViewModel { uses OpenPlanRef where it used OpenPlanId [CHANGED] }
  class IOpenSystem { <<interface>> }
  class ISystemSessions { <<interface>> }

  MainWindowViewModel ..> PlanDialogViewModel
  MainWindowViewModel ..> OpenPlanDialogViewModel
  MainWindowViewModel ..> PlanSystemDialogViewModel
  MainWindowViewModel ..> IDialogService
  MainWindowViewModel ..> IRunningApp
  MainWindowViewModel ..> UnsavedWorkGuard
  MainWindowViewModel --> SystemMapViewModel
  MainWindowViewModel ..> ISystemSessions
  SystemMapViewModel ..> IOpenSystem
  PlanDialogViewModel ..> IDialogService
  OpenPlanDialogViewModel ..> IDialogService
  PlanSystemDialogViewModel ..> IDialogService
```

Views and wiring (not drawn):

- `MainWindow.axaml`: a File → Save As… item (`SavePlanAsMenuItem`), shown only while a plan is
  open. In `SetMenuShortcuts`, Command+Alt+S is set through `PlatformKeys.CommandModifiers()`.
  The code-behind raises the window when `FileHandedOver` arrives.
- `PlanDialog.axaml`: a "Save to:" line with the path (the plans folder by default) and a Save
  to… button, on new plans only.
- `OpenPlanDialog.axaml`: recent plans listed after the folder's, with their path, plus a
  Browse… button.
- `PlanSystemDialog.axaml` [NEW]: the plan's title, the system file path (or "not found at …"),
  Open with This System (off when not found), Choose Another System…, and Cancel.
- `Launching/PipeRunningApp.cs` [NEW] implements `IRunningApp` (D3). `Program.cs` hands a `.vap`
  argument over before starting Avalonia. `App.axaml.cs` starts `Listen()`.
- `AvaloniaDialogService`: two pickers for `.vap` files (open and save) and a branch for
  `PlanSystemDialogViewModel`. `ScriptedDialogService` gets matching `Answer…` queues.
- Text: `WindowText.SavePlanAs` ("Save _As…"). `DialogText` gets the Save to, Browse…, and
  plan-system dialog strings, the picker titles, and `PlanFileTypeName`.
- `OpenPlan` is enabled with no plans in the folder, so Browse… can be reached.
