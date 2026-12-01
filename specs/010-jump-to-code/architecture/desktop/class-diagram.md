# Desktop class diagram (VizArchitect.App.Desktop)

```mermaid
classDiagram
  direction LR
  namespace Startup {
    class App {
      [CHANGED]
      gets IMachineSettings from the container
      new ProcessCodeEditorLauncher()
    }
  }
  namespace Launching {
    class ICodeEditorLauncher {
      [NEW]
      <<interface>>
      +Open(CodeSpotDto, CodeEditorDto?) Task
    }
    class ProcessCodeEditorLauncher {
      [NEW]
      picked editor: its command with file and line
      none: default app, UseShellExecute
      start failure → IOException
    }
    class KnownCodeEditors {
      [NEW]
      +VsCode Rider VisualStudio
      +Other
      +CommandFor(editor, spot)
    }
  }
  namespace ViewModels {
    class MapLevelViewModel {
      [CHANGED]
      +OpenInEditorCommand [NEW]
      #OpenInEditorMenuItem() [NEW]
    }
    class CodeLevelViewModel {
      [CHANGED]
      BoxMenuItems + Open in Editor
    }
    class ComponentLevelViewModel {
      [CHANGED]
      BoxMenuItems + Open in Editor
    }
    class MapBoxViewModel {
      [CHANGED]
      +Spot CodeSpotDto?
    }
    class MapMenuItemViewModel {
      [CHANGED]
      +ShortcutKey string?
    }
    class CodeEditorPicker {
      [NEW]
      +Pick() Task
    }
    class CodeEditorDialogViewModel {
      [NEW]
      RuleCheckedDialogViewModel
      +Editors +SelectedEditor +Command
      +Picked CodeEditorDto?
    }
    class MainWindowViewModel {
      [CHANGED]
      +PickCodeEditorCommand [NEW]
    }
    class SystemMapViewModel {
      [CHANGED]
      passes launcher + picker to levels
    }
  }
  namespace Views {
    class SystemMapView {
      [CHANGED]
      Ctrl+G / Cmd+G → Level.OpenInEditorCommand
    }
    class MainWindow {
      [CHANGED]
      Edit → Code Editor…
    }
    class CodeEditorDialog {
      [NEW]
    }
    class Text {
      [CHANGED]
      MapText.OpenInEditor, editor hint
      WindowText.CodeEditor
      DialogText.CodeEditor*
    }
  }
  namespace Dialogs {
    class AvaloniaDialogService {
      [CHANGED]
      CreateDialogFor + CodeEditorDialog
    }
  }
  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      +CodeMapFor() box.Spot
    }
    class IMachineSettings {
      [NEW]
      <<interface>>
    }
  }

  ProcessCodeEditorLauncher ..|> ICodeEditorLauncher
  ProcessCodeEditorLauncher --> KnownCodeEditors
  MapLevelViewModel --> ICodeEditorLauncher
  MapLevelViewModel --> IMachineSettings
  MapLevelViewModel --> CodeEditorPicker
  MapLevelViewModel --> MapBoxViewModel
  CodeLevelViewModel --|> MapLevelViewModel
  ComponentLevelViewModel --|> MapLevelViewModel
  CodeLevelViewModel --> IOpenSystem
  ComponentLevelViewModel --> IOpenSystem
  CodeEditorPicker --> CodeEditorDialogViewModel
  CodeEditorPicker --> IMachineSettings
  CodeEditorDialogViewModel --> KnownCodeEditors
  MainWindowViewModel --> CodeEditorPicker
  SystemMapViewModel --> MapLevelViewModel
  SystemMapView --> MapLevelViewModel
  MainWindow --> MainWindowViewModel
  CodeEditorDialog --> CodeEditorDialogViewModel
  App --> ICodeEditorLauncher
  App --> IMachineSettings
```

**Notes**

- `KnownCodeEditors` sits in `Launching/` because only the launcher and the editor dialog need it,
  and it holds how each editor is started. The dialog view model reads its names and IDs; it
  isn't an Avalonia type.
- `CodeEditorPicker` holds the "open the dialog, then save the pick" steps (collect, then apply).
  Edit → Code Editor… and the first-use hint both use it. It catches `IOException` /
  `UnauthorizedAccessException` and shows them through `IDialogService.ShowError`.
- The Other… command must contain `{file}` (and may contain `{line}`). `CodeEditorDialogViewModel`
  checks that and shows the reason under the field.
- Open in Editor isn't greyed out while the system is read-only; it changes nothing.
- `MapMenuItemViewModel.ShortcutKey` is the key letter ("G"). The map's menu view turns it into a
  `KeyGesture` with `PlatformKeys.CommandModifiers()`, so the menu shows Ctrl+G or Cmd+G, and view
  models stay free of Avalonia types.
