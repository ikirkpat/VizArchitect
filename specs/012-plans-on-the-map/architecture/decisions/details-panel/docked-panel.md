# Option A: Docked panel

The main window docks the plan's change list on the left and a details panel on the right of the
map, both shown only while a plan is open, and each collapsible. The details panel shows the
selected item's fields when it's a planned code item, a package, or an item just dropped from the
palette; otherwise it says to select one.

## Changes

| Layer | File | Change |
|---|---|---|
| Views | `MainWindow.axaml` | `DockPanel`: change list `Left`, details `Right`, palette `Top` above the map |
| Views | `PlanChangesPanel.axaml`, `PlanItemDetailsPanel.axaml`, `PalettePanel.axaml` [NEW] | user controls |
| View models | `PlanItemDetailsViewModel.cs` [NEW] | fields from `PlanningHelpDto`; Apply calls `IOpenSystem`; shows Core's message on a refused change |
| Text | `MapText.cs` / `WindowText.cs` | panel labels |
| Docs | `docs/architecture/components/vizarchitect-app-desktop/conventions.md` | exception: the planning details panel takes input without a modal dialog |

## Trade-offs

- ✅ Breaks only the modal-dialog rule.
- ✅ Same docking as the change list and banner; no map canvas changes.
- ✅ Easy to test headless (a plain user control).
- ⚠️ Two side panels narrow the map; both collapse to help.

## Class diagram

```mermaid
classDiagram
  class MainWindowViewModel {
    PlanChanges
    Details
    Palette
  }
  class PlanItemDetailsViewModel {
    Fields
    Apply()
    Error
  }
  class IOpenSystem {
    <<interface>>
  }
  MainWindowViewModel --> PlanItemDetailsViewModel
  PlanItemDetailsViewModel --> IOpenSystem
```

## Flow: edit a planned type's details

```mermaid
flowchart LR
  subgraph Views
    A[PlanItemDetailsPanel Apply]
  end
  subgraph ViewModels
    B[PlanItemDetailsViewModel]
  end
  subgraph Api
    C[IOpenSystem.EditCodeNode]
  end
  A --> B --> C
  C -- DomainRuleException --> D[message under fields]
  C -- Changed --> E[map and panels re-read]
```
