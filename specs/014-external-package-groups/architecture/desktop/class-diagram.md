# Desktop: class diagram

One diagram for every desktop action. Core is reached only through `IOpenSystem` (shown as the port).

```mermaid
classDiagram
  direction LR

  class MapSelection {
    <<NEW>>
    BoxKeys
    Lines
    SingleBox
    SingleLine
    Replace(boxes, lines)
    Add(boxes, lines)
    Toggle(box or line)
    Clear()
    Contains(key or line)
    ShownBoxes(level)
    ShownLines(level)
    Changed
  }
  class MapLevelViewModel {
    <<abstract, CHANGED>>
    Selection NEW
    SelectedBox REMOVED
    SelectedLine REMOVED
    BoxMenuItems CHANGED
    SelectionMenuItems NEW
    HasMenuItems(menu) NEW
    IsConnectedToSelection(line) CHANGED
    RemoveSelected() CHANGED
    CanRemove(item)* NEW
    RemoveRefOf(item)* NEW
    DropPackages(packageKeys, targetGroupKey?) NEW
    SelectAndCenter CHANGED
  }
  class ComponentLevelViewModel {
    <<CHANGED>>
    package and group menus
  }
  class CodeLevelViewModel {
    <<CHANGED>>
    package and group menus
  }
  class WorldLevelViewModel {
    <<CHANGED>>
    CanRemove, RemoveRefOf
  }
  class SystemLevelViewModel {
    <<CHANGED>>
    CanRemove, RemoveRefOf
  }
  class PackageGroupMenu {
    <<NEW>>
    GroupPackagesItem(selection)
    GroupItems(groupBox): Edit, Rename, Ungroup
  }
  class PackageGroupDialogViewModel {
    <<NEW>>
    ForAdd(packageNames, home)
    ForEdit(group)
    Accept()
  }
  class RenamePackageGroupDialogViewModel {
    <<NEW>>
    Accept()
  }
  class ItemDetailsDialogViewModel {
    <<abstract>>
  }
  class RenameDialogViewModel {
    <<abstract>>
  }
  class MapBoxViewModel {
    <<CHANGED>>
    IsPackageGroup NEW
    PackageGroupId NEW
    PackageName NEW
  }
  class AvaloniaDialogService {
    <<CHANGED>>
    CreateDialogFor: group dialogs
  }
  class IDialogService {
    <<interface>>
  }

  class MapCanvas {
    <<CHANGED>>
    PointerDrag: SelectingArea NEW, MovingBoxes CHANGED
    reads KeyModifiers NEW
    draws selection rectangle NEW
    OpenMenu skips empty menus CHANGED
    on release: drop packages NEW
  }
  class BoxPlacements {
    <<CHANGED>>
    BoxesInside(rect) NEW
    MoveAll(keys, delta) NEW
    DragFree(keys, delta) NEW
  }
  class PackageDrop {
    <<NEW>>
    TargetOf(dragged, releasePoint, placements)
  }

  class IToastService {
    <<interface, NEW>>
    Show(message)
  }
  class ToastWording {
    <<NEW>>
    TextOf(summary)
    ReloadedText
  }
  class MainWindowViewModel {
    <<CHANGED>>
    on Changed with Summary: toast NEW
    on FolderChanged: toast NEW
  }
  class IOpenSystem {
    <<interface>>
    Changed
    FolderChanged
    AddPackageGroup()
    EditPackageGroup()
    RemovePackageGroup()
    MovePackagesToGroup()
    RemoveItems()
  }

  MapLevelViewModel *-- MapSelection
  MapLevelViewModel <|-- WorldLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  ComponentLevelViewModel ..> PackageGroupMenu
  CodeLevelViewModel ..> PackageGroupMenu
  PackageGroupMenu ..> PackageGroupDialogViewModel
  PackageGroupMenu ..> RenamePackageGroupDialogViewModel
  ItemDetailsDialogViewModel <|-- PackageGroupDialogViewModel
  RenameDialogViewModel <|-- RenamePackageGroupDialogViewModel
  PackageGroupMenu ..> IDialogService
  AvaloniaDialogService ..|> IDialogService
  MapLevelViewModel o-- MapBoxViewModel
  MapCanvas ..> MapLevelViewModel
  MapCanvas ..> BoxPlacements
  MapCanvas ..> PackageDrop
  MapLevelViewModel ..> IOpenSystem
  PackageGroupDialogViewModel ..> IOpenSystem
  RenamePackageGroupDialogViewModel ..> IOpenSystem
  MainWindowViewModel ..> IOpenSystem
  MainWindowViewModel ..> ToastWording
  MainWindowViewModel ..> IToastService
```

**Notes**

- Text: `MapText.GroupPackages`, `MapText.Ungroup`; `DialogText.AddPackageGroupTitle`,
  `EditPackageGroupTitle`, `RenamePackageGroupTitle`. The group dialogs reuse the
  `ItemDetailsDialog` and `RenameDialog` windows.
- Toasts: `IToastService` is implemented by `AvaloniaToastService` over Avalonia's
  `WindowNotificationManager` (stacking, a few seconds, closable), registered like
  `AvaloniaDialogService`. Words come from `ToastText` (per `ChangeAction`, with count, target and
  plan forms), chosen in `ToastWording`.
- `MapBoxViewModel` gives a group box the key `package-group:<id>`.
- Read-only mode turns off Group Packages, Ungroup, Edit, Rename, package drops and Delete, like
  every other edit.
