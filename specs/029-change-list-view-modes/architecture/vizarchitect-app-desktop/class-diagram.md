# Class Diagram: VizArchitect.App.Desktop (with Core and Core.Api)

```mermaid
classDiagram
  namespace CoreApi {
    class IOpenSystem {
      +PlanChanges
    }
    class PlanChangeDto {
      [CHANGED]
      +IsOwnChange
    }
    class IMachineSettings {
      [CHANGED]
      +ChangeListViewMode()
      +SetChangeListViewMode(mode)
    }
    class ChangeListViewMode {
      [NEW] enum
      Structured
      Compact
      Minimal
    }
  }
  namespace Core {
    class PlanChangeTree {
      [CHANGED]
      +Build() IsOwnChange per node
    }
    class PlanChangeNode {
      [CHANGED]
      +IsOwnChange
    }
    class PlanMapper {
      [CHANGED]
    }
    class MachineSettingsApi {
      [CHANGED]
    }
    class ICodeEditorSettings {
      [CHANGED]
      +ChangeListViewMode()
      +SetChangeListViewMode()
    }
  }
  namespace DesktopViewModels {
    class PlanChangesViewModel {
      [CHANGED]
      +ViewMode
      +IsStructured / IsCompact / IsMinimal
      +PickModeCommand
      +Reload()
    }
    class PlanChangeItemViewModel {
      [CHANGED]
      +Path
      +HasPath
    }
    class PlanChangeLayout {
      [NEW] static
      +Lay(entries, mode)
    }
    class PlanChangeLine {
      [NEW] record
      Change
      Path
      Children
    }
    class PlanChangePath {
      [NEW] static
      +Of(run)
    }
    class ChangeListModeMemory {
      [NEW] one per app
      +Last
      +Load()
      +Note(mode)
    }
    class MapViewState {
      [CHANGED]
      +ChangeListViewMode
    }
    class SystemMapViewModel {
      [CHANGED]
    }
    class AppSessionViewModel {
      [CHANGED]
    }
  }
  namespace DesktopViews {
    class PlanChangesPanel {
      [CHANGED]
      three-way mode choice
      path text
    }
  }

  PlanChangesPanel --> PlanChangesViewModel
  PlanChangesViewModel --> IOpenSystem
  PlanChangesViewModel --> PlanChangeLayout
  PlanChangesViewModel --> ChangeListModeMemory
  PlanChangesViewModel --> PlanChangeItemViewModel
  PlanChangeItemViewModel --> PlanChangeLine
  PlanChangeLayout --> PlanChangeLine
  PlanChangeLayout --> PlanChangePath
  PlanChangeLine --> PlanChangeDto
  PlanChangeLayout ..> ChangeListViewMode
  ChangeListModeMemory --> IMachineSettings
  AppSessionViewModel --> ChangeListModeMemory
  SystemMapViewModel --> PlanChangesViewModel
  SystemMapViewModel --> MapViewState
  IOpenSystem ..> PlanChangeDto
  PlanMapper --> PlanChangeNode
  PlanMapper ..> PlanChangeDto
  PlanChangeTree --> PlanChangeNode
  MachineSettingsApi ..|> IMachineSettings
  MachineSettingsApi --> ICodeEditorSettings
```

Notes:

- `PlanChangeTree` sets `IsOwnChange` when the item has its own plan entry, is flagged, is a link
  a move took along, or is a type with a member (not counting flow steps) that has its own entry.
  A method listed only for its flow changes is not changed itself; its flow steps are.
- `PlanChangeLayout.Lay` returns the tree as is for Structured. For Compact it folds an entry into
  its only child when the parent isn't `IsOwnChange` and both are a build unit, namespace, folder,
  file, type, external package or package group (by `PlanItemRef.Kind`, not a link or flow step);
  the system and components never fold. For Minimal it walks the tree in order and keeps each
  `IsOwnChange` entry as a childless line.
- `PlanChangePath.Of` writes the run's names: `#` after a build unit or external package, `/`
  after a namespace, folder, file or package group, `.` between types and members, nothing after a
  last type or member. Minimal paths start below the system.
- `ChangeListModeMemory` starts at Minimal, loads the saved mode once at startup, and on `Note`
  keeps the mode in memory and writes it through `IMachineSettings` off the UI thread. A failed read
  or write (`IOException`, `UnauthorizedAccessException`) shows its message through
  `IDialogService`; the mode in memory stays as it was (Minimal, after a failed read).
- The three choices' labels ("Structured", "Compact", "Minimal") are new constants in `MapText`.
- `IMachineSettings.ChangeListViewMode()` returns null when none was picked; the memory treats
  that as Minimal.
