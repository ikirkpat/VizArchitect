# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  class MainWindow {
    OpenMenuItem [CHANGED, was OpenSystemMenuItem]
    SetShortcut(Ctrl/Cmd+O → OpenFileCommand) [CHANGED]
  }
  class AppSessionViewModel {
    +OpenFileCommand [CHANGED, was OpenSystemCommand]
    +OpenStartupFile()
    -OpenPlanFile(path) [CHANGED]
    -OpenHandedOverFile(path) [CHANGED]
    -OpenSystemFile(path) bool
    -IsSystemFile(path)$ [NEW]
    -IsPlanFile(path)$
    -ConfirmSwitchPlan() bool
  }
  class PlanSystemDialogViewModel {
    +PlanTitle
    +SystemFilePath
    +IsSystemFileFound
    +OpenSystemName string? [NEW]
    +HasOpenSystem bool [NEW]
    +Chosen string?
    +IsOpenSystemChosen bool [NEW]
    +UsePlansSystemCommand
    +UseOpenSystemCommand [NEW]
    +ChooseAnotherCommand
  }
  class PlanSystemDialog {
    closes on Chosen or IsOpenSystemChosen [CHANGED]
  }
  class UnsavedWorkGuard {
    +ConfirmLeave(openSystem) bool
    +ConfirmSwitchPlan(openSystem, activity) bool
  }
  class IDialogService {
    <<interface>>
    +PickSystemOrPlanFileToOpen() string? [NEW]
    +PickSystemFileToOpen() string?
    +ShowDialog(vm) bool
    +ShowError(message)
  }
  class WindowText { Open = "_Open…" [CHANGED, was OpenSystem] }
  class DialogText {
    PickSystemOrPlanFileToOpenTitle [NEW]
    SystemOrPlanFileTypeName [NEW]
    NotSystemOrPlanFileFormat [NEW]
    PlanSystemOtherLabel [NEW]
    UseOpenSystemButtonFormat [NEW]
  }
  class ISystemSessions { <<interface>> }
  class IOpenSystem { <<interface>> +IsSystemOf(PlanFileDto) [NEW] }

  MainWindow --> AppSessionViewModel
  PlanSystemDialog --> PlanSystemDialogViewModel
  AppSessionViewModel --> IDialogService
  AppSessionViewModel --> UnsavedWorkGuard
  AppSessionViewModel --> PlanSystemDialogViewModel
  AppSessionViewModel --> ISystemSessions
  AppSessionViewModel --> IOpenSystem
  PlanSystemDialogViewModel --> IDialogService
```

Test fakes change with them: `ScriptedDialogService.PickSystemOrPlanFileToOpen`,
`FakeOpenSystem.IsSystemOf`.
