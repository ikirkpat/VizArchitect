# Folded Box

A folded box is one box drawn on a code level or a component's level of the map in place of a run of open boxes where
each one shows only the next, such as namespace Core showing only MiRead, which shows only Storage.
Its header lists each level of the run on its own line, each indented one step more than the one
above, and its inside shows the last level's contents. The map works it out each time the level is
drawn; nobody creates it, and it ends as soon as the run breaks. Each level's line still acts as
that level's own box.

**Also known as:** the levels' lines are "label lines". `FoldedChain` in the code, for the run of
levels it stands for.

**Rules:**
- It's drawn only on levels that show code: code levels (a build unit's, a namespace's, a
  folder's, a type's) and a component's level.
- An open box folds into its only shown box when that box is open and shows something itself. A
  closed or empty only box doesn't fold, and hidden boxes don't count.
- Namespaces, code folders, code files, types, build units and external packages can be levels of
  one. A package group never is.
- A level that a drawn line starts or ends at is kept apart: it doesn't join the level above or take
  in the level below. The levels above and below it can still fold. Once the line is hidden or
  removed, it can fold, and the map redraws.
- Each level's line keeps that level's own color, plan look, marks and +/− toggle; the outline takes
  the last level's. A build unit's line also keeps its status under its name, so it's taller, and
  its link icons on hover.
- A click on a level's line selects that level, a right-click opens its menu, a double-click drills
  into it, Find selects it and centers on its line without unfolding, and a palette entry dropped
  on it, in a plan, goes into that level. The inside of the box is the last level.
- Dragging a level's line moves the whole box. Dragging an existing box over a level's line only
  moves it.
- A selection box around it selects every level and its shown contents.
- Folds are never saved: they're worked out again each time what's shown, opened or lined up on the
  level changes.

**Watch out:** a folded box isn't a new kind of item in the system's code. It's only how the map
draws several open boxes together; each level is still its own namespace, type or other item.

**In code:**

- **UI** — worked out by `BoxFolding` (`src/Apps/VizArchitect.App.Desktop/Map/BoxFolding.cs`) for
  levels whose `MapLevelViewModel.FoldsBoxes` is true (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`, and
  `ComponentLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs`), laid out as a `FoldedChain`
  (`src/Apps/VizArchitect.App.Desktop/Map/FoldedChain.cs`) by `NestedBoxLayout`
  (`src/Apps/VizArchitect.App.Desktop/Map/NestedBoxLayout.cs`), and drawn by `MapCanvas`
  (`src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Folds.cs`).

**Related:**

- **stands for** [Namespace](namespace.md) — one or more, each a level
- **stands for** [Code Folder](code-folder.md) — one or more, each a level
- **stands for** [Code File](code-file.md) — one or more, each a level
- **stands for** [Type](type.md) — one or more, each a level
- **stands for** [Build Unit](../build-unit.md) — as a level, on a code level or a component's
  level
- **stands for** [External Package](../external-package.md) — as a level
- **is kept apart by** [Integration](../../integration/integration.md) — at a level a drawn line
  starts or ends at

**Sources:** [Request 018](../../../../specs/018-fold-single-child-boxes/request.md),
[Architecture 018](../../../../specs/018-fold-single-child-boxes/architecture/system-architecture.md),
`src/Apps/VizArchitect.App.Desktop/Map/BoxFolding.cs`,
`src/Apps/VizArchitect.App.Desktop/Map/FoldedChain.cs`,
`src/Apps/VizArchitect.App.Desktop/Map/NestedBoxLayout.cs`,
`src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Folds.cs`,
`tests/Apps/VizArchitect.App.Desktop.UiTests/FoldTests.cs`
