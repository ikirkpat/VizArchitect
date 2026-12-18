# VizArchitect.App.Desktop: class diagram

```mermaid
classDiagram
  direction LR

  class ItemDetailsDialogViewModel {
    <<abstract>>
  }
  class SystemDetailsDialogViewModel {
    [CHANGED]
    IsMachineOnly [NEW]
    IsSystemFiles [NEW]
    ArtifactsFolder [NEW]
    ShowsFolder [NEW]
    BrowseFolderCommand [NEW]
    Accept() [CHANGED]
  }
  class SystemDetailsDialog {
    <<view>>
    [NEW]
    ID, name, description
    Save code artifacts to...
    folder + Browse…
  }
  class AppSessionViewModel {
    SaveOpenSystem() [CHANGED: asks carry-over]
    ShowCodeArtifactsCommand [NEW]
  }
  class SystemMapViewModel {
    ShowsNoCodeArtifactsHint [NEW]
    EditSystemDetails() [CHANGED: passes dialogs]
  }
  class CodeArtifactsDialogViewModel {
    [NEW]
    Entries
    DeleteCommand
  }
  class CodeArtifactsEntryViewModel {
    [NEW]
    SystemFile
    Folder
    Size
    IsMissing
    IsOpenSystem
  }
  class CodeArtifactsDialog {
    <<view>>
    [NEW]
  }
  class IDialogService {
    <<interface>>
    PickCodeArtifactsFolder(startFolder) [NEW]
    AskCodeArtifactsCarryOver(move) CodeArtifactsCarryOver? [NEW]
    Confirm(...)
  }
  class DialogText {
    [CHANGED: Save code artifacts to..., options, warnings, carry-over question]
  }
  class MapText {
    [CHANGED: no-code-artifacts hint]
  }
  class WindowText {
    [CHANGED: Code Artifacts on This Machine…]
  }
  class IOpenSystem {
    <<interface>>
  }
  class IMachineSettings {
    <<interface>>
  }

  SystemDetailsDialogViewModel --|> ItemDetailsDialogViewModel
  SystemDetailsDialog ..> SystemDetailsDialogViewModel
  SystemDetailsDialogViewModel --> IOpenSystem
  SystemDetailsDialogViewModel --> IDialogService
  SystemMapViewModel ..> SystemDetailsDialogViewModel
  SystemMapViewModel --> IOpenSystem
  AppSessionViewModel --> IOpenSystem
  AppSessionViewModel --> IDialogService
  AppSessionViewModel ..> CodeArtifactsDialogViewModel
  CodeArtifactsDialogViewModel --> IMachineSettings
  CodeArtifactsDialogViewModel --> IOpenSystem
  CodeArtifactsDialogViewModel --> IDialogService
  CodeArtifactsDialogViewModel --> CodeArtifactsEntryViewModel
  CodeArtifactsDialog ..> CodeArtifactsDialogViewModel
```

- `AvaloniaDialogService.CreateDialogFor` maps `SystemDetailsDialogViewModel` to the new
  `SystemDetailsDialog` before `ItemDetailsDialogViewModel`, as it does for `BuildUnitDialogViewModel`.
- All new words live in `DialogText`, `MapText` and `WindowText`.
