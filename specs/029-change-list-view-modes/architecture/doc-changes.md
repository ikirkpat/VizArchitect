# Architecture Doc Changes

No new service, module or test suite. No change to `services.md`, `service-level-diagram.md` or
`external-dependencies.md` (no new service, data store or outside system; `code-editor.json` is
already Core's machine settings file).

## `components/vizarchitect-app-desktop/conventions.md`

- **Interface Design → The screen**, the change list passage: replace "the change list on the left
  (a tree; clicking an entry goes to it the way a Find result does; …" with "the change list on
  the left (a three-way choice beside its Collapse button picks Structured, Compact or Minimal:
  Structured is a tree that follows the map; Compact is that tree with each run of single entries
  below the components folded onto one line, showing the last entry and the path of the ones
  above it (`#` after a build unit or external package, `/` after a namespace, folder, file or
  package group, `.` between types and members), folding whether or not an entry is open, and
  never into an entry the plan changed itself; Minimal is a flat list, in tree order, of only the
  entries the plan changed itself, each with its path from below the system. The mode is kept per
  window, copied to a split-off window, and the last one picked is kept on this machine
  (`IMachineSettings`) for the next run and any other new window, Minimal until one is picked.
  Clicking an entry goes to it the way a Find result does; …" and keep the rest.
- **Design Patterns → View models**, add a bullet after "Reload on `Changed`":
  "**The change list lays itself out.** `PlanChangesViewModel` turns Core's change tree into lines
  with `PlanChangeLayout` (Structured, Compact or Minimal) and `PlanChangePath`, plain classes
  unit tested without Core; Core only marks which entries the plan changed itself
  (`PlanChangeDto.IsOwnChange`). See decision D1 of
  [request 029](../../../../specs/029-change-list-view-modes/architecture/decisions/layout-home/question.md).
  `ChangeListModeMemory`, one per app in `AppSessionViewModel`, loads the last picked mode at
  startup and writes each pick through `IMachineSettings` in the background."

## `components/vizarchitect-app-desktop/components.md`

- `PlanChangesPanel.axaml(.cs)` row: after "a collapse button (…)", add "a three-way view mode
  choice beside it (Structured, Compact, Minimal)", and after "the change tree", add "(each line
  shows its path, when it has one)".
- `PlanChangesViewModel` row: add "`ViewMode` (with `IsStructured`, `IsCompact`, `IsMinimal` and
  `PickModeCommand`), starting at `ChangeListModeMemory.Last` and noted there on each pick; `Items`
  are laid out by `PlanChangeLayout` in that mode."
- New row `PlanChangeLayout`: "Turns the change tree into the lines a mode shows (`PlanChangeLine`:
  entry, path, child lines): Structured as is; Compact folds an entry into its only child when the
  parent isn't changed itself and both are build units, namespaces, folders, files, types,
  external packages or package groups; Minimal keeps each entry changed itself as a flat line, in
  tree order. Unit tested."
- New row `PlanChangePath`: "Writes a line's path from the entries above it: `#` after a build unit
  or external package, `/` after a namespace, folder, file or package group, `.` between types and
  members."
- New row `ChangeListModeMemory`: "The change list view mode last picked on this machine, one per
  app: loads it from `IMachineSettings` at startup (Minimal when none), keeps each pick and writes
  it in the background, showing a failed read or write through `IDialogService`."
- `PlanChangeItemViewModel` row (if listed; else add): "one line of the change list: its entry
  (the last of a folded run), `Path` / `HasPath`, and its child lines."
- `MapViewState` row: add "the change list view mode" to what a new window copies.

## `modules/VizArchitect.Core.Api.md`

- Contents list of DTOs: add `ChangeListViewMode`.
- `IMachineSettings` paragraph: replace with "`IMachineSettings` holds this machine's code editor
  pick and change list view mode: `CodeEditor`, `HasShownEditorHint` and `ChangeListViewMode`
  (null when none was picked) are reads; `SetCodeEditor`, `MarkEditorHintShown` and
  `SetChangeListViewMode` are writes returning `Task`. It needs no open system."
- Wherever `PlanChangeDto` is described: add "`IsOwnChange` says whether the plan changed the
  entry itself, rather than only holding changes."

## `modules/VizArchitect.Core.md`

- **`Settings/`** passage: replace "`ICodeEditorSettings` / `JsonCodeEditorSettings` keep this
  machine's code editor pick (a `CodeEditorChoice`) and whether the hint was shown, in their own
  file, `code-editor.json`." with "`ICodeEditorSettings` / `JsonCodeEditorSettings` keep this
  machine's code editor pick (a `CodeEditorChoice`), whether the hint was shown, and the change
  list view mode last picked in the desktop, in their own file, `code-editor.json` (see decision D2
  of [request 029](../../../specs/029-change-list-view-modes/architecture/decisions/mode-storage/question.md))."
- Planning passage on `ChangeTree` (`PlanChangeTree`, which follows the map): add "; each node says
  whether the plan changed it itself (`IsOwnChange`: its own entry, a flag, a link a move took
  along, or a type with a member that has its own entry, flow steps not counted)".
