# Desktop class diagram

```mermaid
classDiagram
  direction LR

  namespace Views {
    class MainWindow {
      <<CHANGED axaml>>
      Plan menu
      DockPanel: palette Top, changes Left, details Right
    }
    class PlanDialog {
      <<NEW>>
    }
    class OpenPlanDialog {
      <<NEW>>
    }
    class PlanChangesPanel {
      <<NEW>>
    }
    class PalettePanel {
      <<NEW>>
    }
    class PlanItemDetailsPanel {
      <<NEW>>
    }
    class MapCanvas {
      <<CHANGED>>
      FillOf / BorderOf by plan look
      line color by plan look
      flag badge
      palette drop target
    }
  }

  namespace ViewModels {
    class MainWindowViewModel {
      <<CHANGED>>
      NewPlan / OpenPlan / EditPlan / ClosePlan / DeletePlan commands
      Title: + plan title
      PlanChanges
      Palette
      Details
      IsPlanOpen
    }
    class PlanDialogViewModel {
      <<NEW>>
      Id
      Title
      Description
      Links
    }
    class OpenPlanDialogViewModel {
      <<NEW>>
      Plans
      Selected
    }
    class PlanChangesViewModel {
      <<NEW>>
      Header (plan title)
      Items
      IsCollapsed
      Reload()
    }
    class PlanChangeItemViewModel {
      <<NEW>>
      Name
      KindLabel
      StatusLabels
      Look
      What
      Problem
      Children
      JumpCommand
      RevertCommand
    }
    class PaletteViewModel {
      <<NEW>>
      Kinds for the level shown
      Reload(level)
    }
    class PaletteItemViewModel {
      <<NEW>>
      Kind
      Label
    }
    class PlanItemDetailsViewModel {
      <<NEW>>
      Draft or selected item
      Fields from PlanningHelpDto
      Parent (move)
      Apply()
      Error
    }
    class PlanLook {
      <<NEW enum + static Of>>
      None
      New
      Removed
      Changed
      Of(PlanStatusDto)
    }
    class SystemMapViewModel {
      <<CHANGED>>
      GoTo(level, box)  shared with Find
      SelectionChanged → Details
    }
    class MapLevelViewModel {
      <<CHANGED>>
      Revert Change menu item
      DropFromPalette(kind, spot)
    }
    class CodeLevelViewModel {
      <<CHANGED>>
      Remove and linking on code boxes under a plan
    }
    class MapBoxViewModel {
      <<CHANGED>>
      PlanLook
      PlanStatusText
      PlanProblem
    }
    class MapLineViewModel {
      <<CHANGED>>
      PlanLook
      PlanProblem
    }
    class FoundItemViewModel {
      <<CHANGED>>
      PlanLook
    }
    class UnsavedWorkGuard {
      <<CHANGED>>
      ConfirmLeave(openSystem)
      ConfirmSwitchPlan(openSystem): Save / Discard / Cancel, Discard reloads
    }
    class BuildUnitDialogViewModel {
      <<CHANGED>>
      Component pick under a plan (move)
    }
  }

  namespace Dialogs {
    class IDialogService {
      <<interface CHANGED>>
      ShowPlanDialog()
      PickPlan()
      AskUnsaved(canDiscard)
    }
  }

  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      Plans
      OpenPlanId
      PlanChanges
      PlanningHelpFor()
      StartPlan() EditPlan() DeletePlan()
      OpenPlan() ClosePlan()
      DiscardUnsavedChanges()
      RevertPlanItem()
      AddCodeNode() EditCodeNode() MoveCodeNode() RemoveCodeNode()
      MoveBuildUnit()
      Add/Edit/RemoveExternalPackage()
    }
  }

  MainWindowViewModel --> PlanChangesViewModel
  MainWindowViewModel --> PaletteViewModel
  MainWindowViewModel --> PlanItemDetailsViewModel
  MainWindowViewModel --> SystemMapViewModel
  MainWindowViewModel ..> IDialogService
  MainWindowViewModel --> UnsavedWorkGuard
  UnsavedWorkGuard ..> IOpenSystem
  PlanChangesViewModel o-- PlanChangeItemViewModel
  PlanChangeItemViewModel ..> SystemMapViewModel : GoTo
  PaletteViewModel o-- PaletteItemViewModel
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel o-- MapBoxViewModel
  MapLevelViewModel o-- MapLineViewModel
  MapBoxViewModel ..> PlanLook
  MapLineViewModel ..> PlanLook
  FoundItemViewModel ..> PlanLook
  PlanChangeItemViewModel ..> PlanLook
  MainWindowViewModel --> IOpenSystem
  PlanChangesViewModel --> IOpenSystem
  PaletteViewModel --> IOpenSystem
  PlanItemDetailsViewModel --> IOpenSystem
  MapLevelViewModel --> IOpenSystem
  MainWindow ..> MainWindowViewModel
  PlanChangesPanel ..> PlanChangesViewModel
  PalettePanel ..> PaletteViewModel
  PlanItemDetailsPanel ..> PlanItemDetailsViewModel
  MapCanvas ..> MapBoxViewModel
  MapCanvas ..> MapLineViewModel
```

**Notes**

- `PlanLook.Of` turns statuses into one look: `New` → `New`, `Removed` → `Removed`, any of
  `Modified`, `Renamed`, `Moved` → `Changed`, `Unchanged` or no plan → `None`. `MapCanvas` turns a
  look into brushes: green, red or yellow, darker in scope and lighter outside scope (from
  `Distance`, as blue is today). Not-owned boxes keep their gray fill and take the color on their
  border. The brushes are new `static readonly` fields next to `OwnedBoxFill` and `ExternalBoxFill`.
- A flagged box or line shows a warning badge (`ShownBadge`, as "code not found" does) with the
  problem in its tooltip.
- Every panel, the palette and the plan menu items re-read on `IOpenSystem.Changed`, like the map
  does. Read-only mode (another app holds the lock) turns off the palette, Apply, Revert and the
  plan write commands; opening and closing a plan stay on.
- Wording is constants in `WindowText` (Plan menu), `MapText` (panel headers, status labels,
  hints) and `DialogText` (plan dialogs, the confirmations).
