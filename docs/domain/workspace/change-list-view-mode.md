# Change List View Mode

A change list view mode is how a [Map Window](map-window.md)'s plan change list lays out the
[Plan Changes](../planning/plan-change.md) of the open [Plan](../planning/plan.md). There are
three: Structured, the tree that follows the map from the system down; Compact, that tree with
each run of single entries below the components folded onto one line with its path; and Minimal,
a flat list of only the entries the plan changes itself, each with its path. The architect picks
one with the three-way choice beside the change list's Collapse button. It's screen state: it's
never saved with the system or the plan, and picking one is never unsaved work.

**Also known as:** "view mode" for short; `ChangeListViewMode` in the code (`Structured`,
`Compact`, `Minimal`). A Compact line standing for several entries is a "folded line".

**Rules:**
- A window shows one mode at a time. Each window keeps its own; a window split off from another
  starts with that window's mode.
- The last mode picked in any window is kept on this machine. A new run of the app, and a window
  not split off from another, starts with it, or with Minimal when none was ever picked.
- Opening another plan, collapsing the list or hiding it doesn't change the mode; it applies again
  when the list shows.
- In Compact, an entry folds into its parent's line when it's the only entry inside that parent and
  the parent is "Modified" only because of what's inside it. This repeats down the run. A parent
  the plan changes itself keeps its own line. Folding looks at what's in the list, not at which
  entries are open.
- In Compact, the system and components always keep their own line. Build units, namespaces, code
  folders, code files, types, external packages and package groups can fold. Methods, flow steps,
  links and external systems never fold.
- A folded line shows the last entry of its run (its name, kind, status, rename or move note and
  warning), the path of the entries above it, and takes the place of the top entry of its run. It
  acts as that last entry: going to it, opening or closing it, and Revert Change.
- In Minimal, a line is listed only for an entry the plan changes itself: a box, a type whose
  members changed, a flow step or a link. Entries "Modified" only because of what's inside them
  aren't listed. Lines keep the Structured tree's order and have no entries inside them.
- A Minimal line's path starts at the component; an entry with nothing above it but the system has
  none. A link's path leads to the box its source is drawn in.
- A path puts `#` after a build unit or external package, `/` after a namespace, folder, file,
  package group or component, and `.` between types and methods, with nothing after the last.
- The command-line app's list of changes has no view modes; it keeps its tree.

**In code:**

- **Domain** — whether the plan changes an entry itself is worked out by `PlanChangeTree`
  (`src/Core/VizArchitect.Core/Planning/PlanChangeTree.cs`) as `PlanChangeNode.IsOwnChange`
  (`src/Core/VizArchitect.Core/Planning/PlanChangeNode.cs`).
- **Data** — the last mode picked is kept in this machine's `code-editor.json` by
  `JsonCodeEditorSettings` (`src/Core/VizArchitect.Core/Settings/JsonCodeEditorSettings.cs`).
- **UI** — the three-way choice in `PlanChangesPanel`
  (`src/Apps/VizArchitect.App.Desktop/Views/PlanChangesPanel.axaml`); the window's mode is
  `PlanChangesViewModel.ViewMode`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs`), copied to a new window
  by `MapViewState` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapViewState.cs`); the lines are
  laid out by `PlanChangeLayout` and `PlanChangePath`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangeLayout.cs`, `PlanChangePath.cs`); the
  last pick is kept by `ChangeListModeMemory`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/ChangeListModeMemory.cs`).
- **API** — `ChangeListViewMode` (`src/Core/VizArchitect.Core.Api/ChangeListViewMode.cs`),
  `IMachineSettings.ChangeListViewMode` and `SetChangeListViewMode`
  (`src/Core/VizArchitect.Core.Api/IMachineSettings.cs`), and `PlanChangeDto.IsOwnChange`
  (`src/Core/VizArchitect.Core.Api/PlanChangeDto.cs`).

**Related:**

- **belongs to** [Map Window](map-window.md) — each window has its own; the last one picked is also
  kept on the machine
- **lays out** [Plan Change](../planning/plan-change.md) — the entries of the open plan's change
  list

**Sources:** [Request 029](../../../specs/029-change-list-view-modes/request.md),
[its design](../../../specs/029-change-list-view-modes/architecture/system-architecture.md),
`src/Core/VizArchitect.Core/Planning/PlanChangeTree.cs`,
`src/Core/VizArchitect.Core/Settings/JsonCodeEditorSettings.cs`,
`src/Core/VizArchitect.Core.Api/ChangeListViewMode.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangeLayout.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangePath.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/ChangeListModeMemory.cs`
