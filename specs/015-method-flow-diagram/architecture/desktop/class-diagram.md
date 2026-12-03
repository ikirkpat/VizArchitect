# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  direction TB
  class SystemMapViewModel { +OpenFlowLevel(box) CHANGED }
  class MapLevelViewModel
  class CodeLevelViewModel { +Open: HasFlow boxes open a flow level CHANGED }
  class MethodFlowLevelViewModel {
    +Member CodeBoxRef
    +Collapsed paths
    +HighlightedCopyKey
    +Reload() via MapActivity
    +Toggle(path)
    +Select(node)
    +Drop(kind, onNode)
    +MoveStep(step, onNode)
    NEW
  }
  class MapBoxViewModel { +CopyKey +Path +ClassBoxId +IsHighlighted +BranchLabel CHANGED }
  class MapLineViewModel { +Label from branch +IsArrowBack CHANGED }
  class BoxShape { Decision Loop TryBlock Exit ClassBox CHANGED }
  class PaletteViewModel { +flow kinds on a flow level CHANGED }
  class PaletteItemKind { MemberUse Decision Loop TryBlock Exit CHANGED }
  class PlanItemDetailsViewModel { +for a flow step: text, uses picker CHANGED }
  class FlowUsesPicker { +Search(text) via IOpenSystem.Find NEW }
  class MapActivity { +RunInBackground() }
  class CodeEditorOpener
  class FlowTreeLayout { +Lay(root, orientation) NEW }
  class MapCanvas { +draws new shapes, class frames, branch labels, arrows back CHANGED }
  class BoxLook { +Highlight CHANGED }
  class MapText { +flow text CHANGED }
  class IOpenSystem
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- MethodFlowLevelViewModel
  SystemMapViewModel --> MethodFlowLevelViewModel
  CodeLevelViewModel --> SystemMapViewModel
  MethodFlowLevelViewModel --> MapBoxViewModel
  MethodFlowLevelViewModel --> MapLineViewModel
  MethodFlowLevelViewModel --> MapActivity
  MethodFlowLevelViewModel --> CodeEditorOpener
  MethodFlowLevelViewModel --> IOpenSystem
  MapBoxViewModel --> BoxShape
  PaletteViewModel --> PaletteItemKind
  PlanItemDetailsViewModel --> FlowUsesPicker
  FlowUsesPicker --> IOpenSystem
  MapCanvas --> FlowTreeLayout
  MapCanvas --> BoxLook
  MapCanvas --> MethodFlowLevelViewModel
```

- One level object per member visited, kept by `SystemMapViewModel` like code levels; it
  re-reads on `Changed` only while shown.
- Copies are matched by `CopyKey` from Core; the view model never works out what's a copy.
- `FlowTreeLayout` is plain math in `Map/`, unit tested, and follows View → Layout (top to bottom
  or left to right). Dragged positions are screen state, kept in `LevelScreenState`.
