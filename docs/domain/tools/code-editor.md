# Code Editor

A code editor is the app on the architect's machine where they read and change code, such as
Visual Studio Code or JetBrains Rider. The architect picks one once per machine, from
**Edit → Code Editor…**. When they pick **Open in Editor** (or press Ctrl+G) on a
[Build Unit](../map/build-unit.md), [Code File](../map/code/code-file.md),
[Type](../map/code/type.md) or [Member](../map/code/member.md), the product opens that item's file
in their code editor, at the line where it's written. Until they pick one, the computer's default
app for that kind of file opens it instead, at the top. The file's full place on the machine comes
from the system's [Code Location](../storage/code-location.md) on that machine.

**Also known as:** "editor" for short. The pick is `CodeEditorChoice` in Core and `CodeEditorDto`
in the API.

**Rules:**
- The pick is kept on this machine only, since each person's editor is installed on their own
  machine. It's never part of the system, so picking one is never unsaved work. The architect can
  change it at any time, and every later Open in Editor uses it.
- The known editors are Visual Studio Code, JetBrains Rider and Visual Studio, plus **Other…**,
  where the architect types the command that starts their editor. That command must contain
  `{file}`, where the file's path goes, and may contain `{line}`, where its line goes.
- Visual Studio opens the file but can't go to a line.
- Until an editor is picked, the computer's default app opens the file at the top. The first time
  that happens on a machine, a hint says so and offers to pick a code editor.
- Opening code only reads it. It never changes the system or the code, and works while the system
  is read only.
- If the file can't be opened, nothing opens and the architect is told why: no code location set
  on this machine, code not found, the build unit must be refreshed first, or the picked editor
  couldn't be started.
- The command-line app never opens an editor. Its `map show` read gives each item's `code` (file,
  path inside the code location, line, or the problem) instead.

**In code:**

- **Domain** — the pick is `CodeEditorChoice`, kept per machine by `JsonCodeEditorSettings` behind
  `ICodeEditorSettings` (`src/Core/VizArchitect.Core/Settings/`). Where a box's code is on this
  machine is worked out by `CodeSpotFinder`
  (`src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs`).
- **Data** — `<app-data>/VizArchitect/code-editor.json` on each machine, next to the machine's
  code location settings (`JsonCodeEditorSettings`,
  `src/Core/VizArchitect.Core/Settings/JsonCodeEditorSettings.cs`).
- **UI** — picked in Edit → Code Editor… (`CodeEditorDialogViewModel` and `CodeEditorPicker`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/`, and `CodeEditorDialog`,
  `src/Apps/VizArchitect.App.Desktop/Views/CodeEditorDialog.axaml`). Open in Editor is
  `MapLevelViewModel.OpenInEditorCommand` (Ctrl+G, Cmd+G on macOS) and `CodeEditorOpener`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/`). The editor is started by
  `ProcessCodeEditorLauncher`, with the commands in `KnownCodeEditors`
  (`src/Apps/VizArchitect.App.Desktop/Launching/`).
- **API** — `IMachineSettings` and `CodeEditorDto` (`src/Core/VizArchitect.Core.Api/`),
  implemented by `MachineSettingsApi`
  (`src/Core/VizArchitect.Core/ApiAdapters/MachineSettingsApi.cs`); where a box's code is, as
  `CodeSpotDto` on each `CodeBoxDto` (`src/Core/VizArchitect.Core.Api/`).

**Related:**

- **opens** [Build Unit](../map/build-unit.md) — the file its code path points to, at the top
- **opens** [Code File](../map/code/code-file.md) — at the top
- **opens** [Type](../map/code/type.md) — at the line where it's declared
- **opens** [Member](../map/code/member.md) — at the line where it's declared
- **opens** [Method Flow](../map/code/flow/method-flow.md) — each node, a type or member at the line
  where it's declared and a step at the line where it's written

**Sources:** [Request 011](../../../specs/011-jump-to-code/request.md),
`src/Core/VizArchitect.Core/Settings/`, `src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs`,
`src/Core/VizArchitect.Core.Api/`, `src/Core/VizArchitect.Core/ApiAdapters/MachineSettingsApi.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/`, `src/Apps/VizArchitect.App.Desktop/Views/`,
`src/Apps/VizArchitect.App.Desktop/Launching/`, `src/Apps/VizArchitect.App.Desktop/Text/`
