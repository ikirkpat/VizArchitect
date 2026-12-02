# Desktop class diagram (VizArchitect.App.Desktop)

```mermaid
classDiagram
  class IDialogService {
    <<interface>>
    PickFolderToSave()
    PickSystemFileToOpen() CHANGED (was PickFolderToOpen)
    ShowError(message)
  }
  class AvaloniaDialogService {
    PickSystemFileToOpen() CHANGED: file picker, filter *.vas
  }
  class DialogText {
    PickSystemFileToOpenTitle CHANGED (was PickFolderToOpenTitle)
    SystemFileTypeName NEW
  }
  class WindowText {
    OpeningSystemFormat NEW: "Opening {0}…"
  }
  class MainWindowViewModel {
    MainWindowViewModel(..., startupSystemFile?) CHANGED
    OpenSystem() CHANGED
    OpenStartupSystemFile() NEW
    OpenSystemFile(path) NEW, private
    IsOpening NEW
    OpeningText NEW
    SaveOpenSystem()
  }
  class MainWindow {
    OnOpened() NEW: OpenStartupSystemFile
    OpeningOverlay NEW: over the window while IsOpening
  }
  class App {
    CreateMainWindow() CHANGED: first of desktop.Args
  }
  class ISystemSessions {
    <<interface>>
    Open(systemFilePath, editorId)
    SystemNameIn(systemFilePath)
    CheckFolder(folderPath)
  }
  class SystemFileFormat {
    <<static>>
    Extension
  }
  IDialogService <|.. AvaloniaDialogService
  AvaloniaDialogService ..> DialogText
  AvaloniaDialogService ..> SystemFileFormat
  App ..> MainWindowViewModel : startupSystemFile
  MainWindow --> MainWindowViewModel
  MainWindowViewModel --> IDialogService
  MainWindowViewModel --> ISystemSessions
```

- `SaveOpenSystem` and its folder check are unchanged; Core names the file.
- The test dialog fake follows the `IDialogService` rename.
