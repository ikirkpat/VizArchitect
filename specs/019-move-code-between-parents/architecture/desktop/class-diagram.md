# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  direction LR

  namespace ViewModels {
    class SystemMapViewModel {
      Cut CodeCut? [NEW: map-wide, screen state]
      +ClearCutCommand [NEW: Esc]
      clears Cut when the plan closes [CHANGED]
      sets IsCut on every level's boxes [CHANGED]
      -FillCutTargets(cut) Task [NEW, D3: CodeMoveTargetsFor in the background, on Cut and each Changed]
    }
    class CodeCut {
      <<record>> [NEW]
      Node CodeBoxRef
      Name string
      Targets CodeMoveTargetsDto? [D3: null while checking]
    }
    class CodeMoveMenu {
      [NEW, like PackageGroupMenu]
      +ItemsFor(box) Cut, Paste
      +Cut(box) sets the map's Cut, starts FillCutTargets
      +Paste(target) Task [check in the background, D3]
      -TargetOf(selection, scope) CodeBoxRef
      -AskAboutUnusedLinks(check) Task~bool~
    }
    class CodeLevelViewModel {
      LevelBoxMenuItems [CHANGED: + Cut, Paste]
      +CutCommand [NEW: Ctrl+X]
      +PasteCommand [NEW: Ctrl+V, always enabled with a plan]
    }
    class MapBoxViewModel {
      IsCut bool [NEW]
    }
    class PlanReverter {
      ChangeCountOf() [CHANGED: + changes whose Follows is the item or inside it]
    }
    class MapText {
      Cut, Paste [NEW]
    }
    class DialogText {
      RemoveUnusedReference title, question format [NEW]
    }
  }

  namespace Map {
    class MapCanvas {
      DrawBox: IsCut → faded fill, dashed outline [CHANGED]
    }
  }

  namespace Views {
    class SystemMapView {
      key bindings Ctrl+X, Ctrl+V, Esc [CHANGED]
    }
    class MainWindow {
      Fit to View shortcut Ctrl+0 / Cmd+0, was Ctrl+V [CHANGED]
    }
  }

  class IOpenSystem {
    <<interface>>
    MoveCodeNode(node, toParent, removesUnusedLinks)
    CodeMoveCheckFor(node, toParent) any thread
    CodeMoveTargetsFor(node) any thread [NEW]
  }
  class MapActivity {
    RunInBackground(work) Task~T~
  }
  class IDialogService {
    <<interface>>
    Confirm(title, question, confirmText)
    ShowError(message)
  }

  CodeLevelViewModel --> PlanReverter
  SystemMapViewModel --> CodeCut
  SystemMapViewModel --> CodeLevelViewModel
  CodeLevelViewModel --> CodeMoveMenu
  CodeMoveMenu --> SystemMapViewModel : reads / sets Cut
  CodeMoveMenu --> IOpenSystem
  CodeMoveMenu --> IDialogService
  CodeMoveMenu --> MapActivity
  SystemMapViewModel --> MapActivity
  SystemMapViewModel --> IOpenSystem
  CodeLevelViewModel --> MapBoxViewModel
  MapCanvas --> MapBoxViewModel
  SystemMapView --> CodeLevelViewModel
  SystemMapView --> SystemMapViewModel
```

**Notes**

- Cut and Paste are on code boxes only, under a plan: Cut is grayed out with no plan open; Paste
  is grayed out unless something is cut and its `Targets` allow that box (null reason). While the
  targets are still being checked, Paste is grayed out. Ctrl+V stays enabled while something is
  cut, and shows the refusal in the error box.
- **Off the UI thread (D3).** On Cut, `FillCutTargets` runs `CodeMoveTargetsFor` with
  `MapActivity.RunInBackground`, like linking's `FillTargets`, and stores the verdicts on the cut
  only if it's still the cut item. Every `Changed` makes them stale: the map clears `Targets` and
  fills them again. Paste runs `CodeMoveCheckFor` with `RunInBackground` too, for its links, then
  calls `MoveCodeNode` back on the UI thread, which reuses that check's work (D4). If
  `MoveCodeNode` still refuses (something changed in between), its reason is shown as an error.
- Ctrl+V pastes into the selected box, or the level's scope (`CodeLevelViewModel.Scope.Box`)
  when nothing is selected.
- When `LinksLeftUnused` isn't empty, Paste asks once per link with `IDialogService.Confirm`,
  worded from `DialogText`; any Yes means `removesUnusedLinks: true`. (One question per link, since
  each names its two build units.)
- The details panel's Parent field stays, for moves inside the item's own build unit (request 2.1.3).
- Key bindings live on `SystemMapView`, like Ctrl+E, so text boxes keep their own Ctrl+X and Ctrl+V.
- **Ctrl+V only pastes (request 2.1.4).** `MainWindow` gives View → Fit to View `Key.D0` with the
  command key (Ctrl+0, Cmd+0) in place of `Key.V`, through the same `SetShortcut`, so no window key
  binding takes Ctrl+V. The UI tests that check Fit to View's gesture and press it
  (`MainWindowTests`, `KeyboardTests`) change to Ctrl+0.
