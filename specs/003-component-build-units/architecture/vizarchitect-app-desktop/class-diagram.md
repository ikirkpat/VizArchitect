# Class diagram: VizArchitect.App.Desktop and the VizArchitect.Core changes it needs

## App

```mermaid
classDiagram
  direction TB

  namespace Views {
    class SystemMapView {
      breadcrumbs row [NEW]
      MapMenu ← Level.MapMenuItems [CHANGED]
      BoxMenu ← Level.BoxMenuItems [CHANGED]
      Delete, Back → Level.RemoveSelectedCommand [CHANGED]
      empty hint over canvas [NEW]
    }
    class BuildUnitDialog {
      [NEW] RuleCheckedDialog
      ID, name, description, code path
    }
    class CodePathDialog {
      [NEW] RuleCheckedDialog
      code path
    }
    class CodePathField {
      [NEW] UserControl
      text box, Browse file…, Browse folder…
    }
    class RenameDialog {
      x:DataType RenameDialogViewModel [CHANGED]
    }
  }

  namespace Map {
    class MapCanvas {
      Level: MapLevelViewModel [NEW]
      Boxes, SelectedBox [REMOVED] read from Level
      BoxOpenCommand [NEW] double-click
      states: weak table level → LevelScreenState [NEW]
      OnLevelChanged() [NEW]
    }
    class LevelScreenState {
      [NEW]
      Placements: BoxPlacements
      Viewport: MapViewport
    }
  }

  namespace ViewModels {
    class SystemMapViewModel {
      Level: MapLevelViewModel [NEW]
      Breadcrumbs [NEW]
      OpenComponent(id) [NEW]
      GoToSystemLevelCommand [NEW]
      component level cache [NEW]
      StatusText, CodeLocationText
      EditSystemDetails, SetCodeLocation
      component commands [REMOVED] moved to SystemLevelViewModel
    }
    class MapLevelViewModel {
      <<abstract>> [NEW]
      Boxes: MapBoxViewModel[]
      SelectedBox
      MapMenuItems, BoxMenuItems
      EmptyHint, IsEmpty
      Depth
      OpenBoxCommand
      RemoveSelectedCommand
      Reload(change)
    }
    class SystemLevelViewModel {
      [NEW]
      AddComponent, OpenComponent
      EditComponent, RenameComponent, RemoveComponent
    }
    class ComponentLevelViewModel {
      [NEW]
      ComponentId
      AddBuildUnit, EditBuildUnit, RenameBuildUnit
      EditCode, RemoveBuildUnit
      FollowIdChange(newId)
    }
    class MapBoxViewModel {
      [CHANGED] was ComponentBoxViewModel
      Id, Key, Name, PreviousKey
    }
    class MapMenuItemViewModel {
      [NEW] Header, Command
    }
    class BreadcrumbViewModel {
      [NEW] Text, Command, IsCurrent
    }
    class BuildUnitDialogViewModel {
      [NEW] ItemDetailsDialogViewModel
      ForAdd(), ForEdit()
      CodePath: CodePathFieldViewModel
      Accept()
    }
    class CodePathDialogViewModel {
      [NEW] RuleCheckedDialogViewModel
      CodePath: CodePathFieldViewModel
      Accept()
    }
    class CodePathFieldViewModel {
      [NEW]
      Text
      CanBrowse
      BrowseFileCommand, BrowseFolderCommand
    }
    class RenameDialogViewModel {
      <<abstract>> [NEW]
      Title, IdText, Name
    }
    class RenameComponentDialogViewModel {
      [CHANGED] derives RenameDialogViewModel
    }
    class RenameBuildUnitDialogViewModel {
      [NEW]
      Accept()
    }
    class ItemDetailsDialogViewModel
    class RuleCheckedDialogViewModel
  }

  namespace Dialogs {
    class IDialogService {
      <<interface>>
      PickCodeFile(startFolder) [NEW]
      PickCodeFolder(startFolder) [CHANGED]
      ShowDialog(vm)
      Confirm(...)
    }
  }

  SystemMapView --> SystemMapViewModel : binds
  SystemMapView --> MapCanvas
  MapCanvas --> MapLevelViewModel
  MapCanvas --> LevelScreenState
  SystemMapViewModel --> MapLevelViewModel
  SystemMapViewModel --> BreadcrumbViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> MapMenuItemViewModel
  SystemLevelViewModel ..> SystemMapViewModel : OpenComponent
  ComponentLevelViewModel ..> BuildUnitDialogViewModel : creates
  ComponentLevelViewModel ..> CodePathDialogViewModel : creates
  ComponentLevelViewModel ..> RenameBuildUnitDialogViewModel : creates
  ItemDetailsDialogViewModel <|-- BuildUnitDialogViewModel
  RuleCheckedDialogViewModel <|-- CodePathDialogViewModel
  RuleCheckedDialogViewModel <|-- RenameDialogViewModel
  RenameDialogViewModel <|-- RenameComponentDialogViewModel
  RenameDialogViewModel <|-- RenameBuildUnitDialogViewModel
  BuildUnitDialogViewModel --> CodePathFieldViewModel
  CodePathDialogViewModel --> CodePathFieldViewModel
  CodePathFieldViewModel --> IDialogService
  BuildUnitDialog --> BuildUnitDialogViewModel : binds
  CodePathDialog --> CodePathDialogViewModel : binds
  BuildUnitDialog --> CodePathField
  CodePathDialog --> CodePathField
  RenameDialog --> RenameDialogViewModel : binds
```

Also changed, not drawn:
- `AvaloniaDialogService.CreateDialogFor` maps `BuildUnitDialogViewModel` → `BuildUnitDialog`,
  `CodePathDialogViewModel` → `CodePathDialog`, and `RenameDialogViewModel` (both kinds) →
  `RenameDialog`; `PickCodeFile` uses `StorageProvider.OpenFilePickerAsync`; both code pickers
  start in the given folder.
- `MapText` gets `Open`, `AddBuildUnit`, `EditCode`, `EmptySystemHint`, `EmptyComponentHint`;
  `DialogText` gets `AddBuildUnitTitle`, `EditBuildUnitTitle`, `RenameBuildUnitTitle`,
  `EditCodeTitle`, `CodePathLabel`, `BrowseFile`, `BrowseFolder`, `RemoveBuildUnitTitle`,
  `RemoveBuildUnitQuestionFormat`.
- `SystemMapView` gets name constants for the breadcrumbs and the empty hint; `BuildUnitDialog` and
  `CodePathDialog` expose their controls' names for the UI tests.
- `MainWindowViewModel` is unchanged: a new or opened system makes a new `SystemMapViewModel`,
  which starts on the System level.

## Core

```mermaid
classDiagram
  direction TB

  namespace Systems {
    class SoftwareSystem {
      Components
      AddBuildUnit(componentId, id, name, description, codePath) [NEW]
      EditBuildUnit(componentId, currentId, id, name, description, codePath) [NEW]
      RemoveBuildUnit(componentId, id) [NEW]
      EditComponent() [CHANGED] keeps build units
      MoveComponentsTo() [CHANGED] keeps build units
      Restore(..., build units) [CHANGED]
    }
    class Component {
      Id, Name, Description, SystemId
      BuildUnits [NEW]
    }
    class BuildUnit {
      [NEW]
      Id, Name, Description
      CodePath?
      ComponentId
    }
    class CodePath {
      [NEW] record
      Value
      Parse(relative)
    }
  }

  namespace Editing {
    class OpenSystem {
      CodeLocation
      CodePathFor(text) CodePath [NEW]
      Apply(change)
      Save() [CHANGED] build unit refs
    }
    class AddBuildUnitChange {
      [NEW]
    }
    class EditBuildUnitChange {
      [NEW]
      ComponentId, CurrentId, Id
    }
    class RemoveBuildUnitChange {
      [NEW]
    }
    class EditComponentChange {
      ApplyTo() [CHANGED] ID change rewrites build unit files
    }
    class RemoveComponentChange {
      ApplyTo() [CHANGED] deletes build unit files
    }
  }

  namespace Storage {
    class ItemRef {
      ForBuildUnit(componentId, id) [NEW]
      IsBuildUnit [NEW]
    }
    class BuildUnitFileDocument {
      [NEW]
      Id, Name, Description, CodePath, ComponentId
    }
    class JsonSystemFolderStore {
      FormatVersion = 2 [CHANGED]
      build-units/componentId.id.json [NEW]
    }
  }

  SoftwareSystem "1" --> "*" Component
  Component "1" --> "*" BuildUnit
  BuildUnit --> CodePath
  OpenSystem --> SoftwareSystem
  OpenSystem ..> CodePath : makes
  AddBuildUnitChange --> SoftwareSystem
  EditBuildUnitChange --> SoftwareSystem
  RemoveBuildUnitChange --> SoftwareSystem
  AddBuildUnitChange --> ItemRef
  EditBuildUnitChange --> ItemRef
  RemoveBuildUnitChange --> ItemRef
  JsonSystemFolderStore --> BuildUnitFileDocument
  JsonSystemFolderStore --> ItemRef
```

No entity relationship diagram: nothing here touches a database. No API contract: the app has no
API.
