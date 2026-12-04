# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  class MainWindowViewModel {
    +IsPlanOpen
    +IsDiffsOnly NEW
    +ToggleDiffsOnlyCommand NEW
  }
  class SystemMapViewModel {
    +IsDiffsOnly NEW
    +ToggleDiffsOnly() NEW
    +TurnOffDiffsOnly() NEW
    -OnOpenSystemChanged() CHANGED  turns off when OpenPlanId is null
  }
  class MapLevelViewModel {
    <<abstract>>
    +IsDiffsOnly NEW  set by SystemMapViewModel
    +HiddenBoxes CHANGED  Hide's list ∪ hidden by Diffs Only
    +ShownEmptyHint NEW
    -hidden
    -shownByHand NEW
    -allLines NEW
    -connectionsShownBetween NEW
    -turnOffDiffsOnly Action NEW
    #ReplaceBoxes() CHANGED
    #ReplaceLines() CHANGED
    #ShowConnectedNodesMenuItem() NEW
    +Show(boxes) CHANGED
    -Hide() CHANGED
    -ShowAllHidden() CHANGED
    -ShowConnectedNodes() NEW
  }
  class MapBoxViewModel { +IsOutsideDiffs NEW }
  class HiddenBoxViewModel { +Key +Name +KindLabel }
  class WorldLevelViewModel { CHANGED marks from SystemDto / ExternalSystemDto; menu item }
  class SystemLevelViewModel { CHANGED marks from CodeMapFor boxes; menu item }
  class ComponentLevelViewModel { CHANGED marks from CodeMapFor boxes; menu item }
  class CodeLevelViewModel { CHANGED marks from CodeBoxDto; menu item }
  class MethodFlowLevelViewModel { CHANGED marks from FlowNodeDto; menu item }
  class ShowHiddenDialogViewModel { lists HiddenBoxes; Show(picked) }
  class IOpenSystem { <<interface>> }

  MainWindowViewModel --> SystemMapViewModel
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel <|-- WorldLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- MethodFlowLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> HiddenBoxViewModel
  ShowHiddenDialogViewModel --> MapLevelViewModel
  MapLevelViewModel --> IOpenSystem
```

- **Views:** in `MainWindow.axaml`, `DiffsOnlyMenuItem` goes under the View menu's check items, next
  to Show Other Build Units. It has `ToggleType="CheckBox"`, `StaysOpenOnClick`,
  `IsChecked="{Binding IsDiffsOnly}"` and `IsVisible="{Binding IsPlanOpen}"`.
  `SystemMapView.axaml` binds the empty hint to `ShownEmptyHint`.
- **Text:** `WindowText.DiffsOnly` ("_Diffs Only"), `MapText.ShowConnectedNodes` ("Show Connected
  Nodes") and `MapText.DiffsOnlyEmptyHint` ("Nothing in this plan changes here.").
- **Box menu:** Show Connected Nodes goes right after Hide, before Show Connections To / From This.
  It's listed only when the selected box has a neighbor hidden by Hide or Diffs Only (on the
  method flow, only while Diffs Only is on).
- **Fakes:** `FakeOpenSystem` (in `VizArchitect.App.Fakes`) sets `IsOutsideDiffs` on the boxes it
  returns from a list the test gives it.
