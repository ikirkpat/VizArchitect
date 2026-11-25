# Class diagram: VizArchitect.App.Desktop (and the Core change it needs)

```mermaid
classDiagram
  direction TB

  namespace Views {
    class MainWindow {
      sets HotKey + InputGesture on
      New, Open, Save menu items [CHANGED]
    }
    class SystemMapView {
      component buttons [REMOVED]
      ScrollViewer [REMOVED]
      MapMenu: Add component [NEW]
      BoxMenu: Edit, Rename, Remove [NEW]
      KeyBindings Delete, Back [NEW]
    }
    class RenameDialog {
      [NEW] RuleCheckedDialog
      ID, name
    }
  }

  namespace Map {
    class MapCanvas {
      Boxes
      SelectedBox (two-way)
      MapMenu, BoxMenu [NEW]
      LaidOutBoxes (map units)
      OnPointerPressed() [CHANGED]
      OnPointerMoved() [NEW]
      OnPointerReleased() [NEW]
      OnPointerWheelChanged() [NEW]
      Render() [CHANGED] one transform
    }
    class MapViewport {
      [NEW]
      Zoom (0.25–4)
      Pan
      ToMapPoint(screen)
      ZoomAt(screen, steps)
      PanBy(delta)
      Reset()
    }
    class BoxPlacements {
      [NEW]
      Sync(boxes)
      PlaceNextNewAt(spot)
      Move(key, topLeft)
      BoundsOf(key)
      BoxAt(mapPoint)
      Clear()
    }
    class BoxLayout
  }

  namespace ViewModels {
    class MainWindowViewModel {
      OnOpenSystemChanged(args) [CHANGED]
    }
    class SystemMapViewModel {
      Boxes
      SelectedBox
      AddComponentCommand
      EditComponentCommand
      RenameComponentCommand [NEW]
      RemoveComponentCommand
      ReloadBoxes(change) [CHANGED]
    }
    class ComponentBoxViewModel {
      ComponentId
      Key
      Name
      PreviousKey: string? [NEW]
    }
    class RenameComponentDialogViewModel {
      [NEW]
      IdText
      Name
      Accept()
    }
    class RuleCheckedDialogViewModel
    class ComponentDialogViewModel {
      ForAdd()
      ForEdit()
    }
  }

  namespace Dialogs {
    class IDialogService {
      <<interface>>
      ShowDialog(vm)
      Confirm(...)
    }
  }

  namespace Core {
    class OpenSystem {
      Changed: EventHandler~SystemChangedEventArgs~ [CHANGED]
      Apply(change)
    }
    class SystemChangedEventArgs {
      [NEW]
      Change: ISystemChange?
    }
    class EditComponentChange {
      CurrentId [NEW]
      Id [NEW]
    }
  }

  SystemMapView --> MapCanvas
  SystemMapView --> SystemMapViewModel : binds
  MainWindow --> MainWindowViewModel : binds
  RenameDialog --> RenameComponentDialogViewModel : binds
  MapCanvas --> MapViewport
  MapCanvas --> BoxPlacements
  BoxPlacements --> BoxLayout
  MapCanvas --> ComponentBoxViewModel
  SystemMapViewModel --> ComponentBoxViewModel
  SystemMapViewModel --> IDialogService
  SystemMapViewModel --> OpenSystem
  SystemMapViewModel ..> EditComponentChange : reads IDs
  SystemMapViewModel ..> RenameComponentDialogViewModel : creates
  SystemMapViewModel ..> ComponentDialogViewModel : creates
  RuleCheckedDialogViewModel <|-- RenameComponentDialogViewModel
  RenameComponentDialogViewModel --> OpenSystem : Apply EditComponentChange
  OpenSystem --> SystemChangedEventArgs
  MainWindowViewModel --> OpenSystem
```

Also changed, not drawn: `AvaloniaDialogService.CreateDialogFor` maps
`RenameComponentDialogViewModel` → `RenameDialog`; `MapText` gets `RenameComponent` and shorter
menu labels; `DialogText` gets `RenameComponentTitle`. `SystemMapView`'s
`AddComponentButtonName`, `EditComponentButtonName` and `RemoveComponentButtonName` constants are
removed; `MapCanvas` and its menus get name constants for the UI tests.

No entity relationship diagram: nothing here touches a database. No API contract: the app has no
API.
