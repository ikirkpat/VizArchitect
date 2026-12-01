# System Architecture: Open in Editor

```mermaid
flowchart TB
  Architect([Architect]) --> Desktop
  Agent([AI agent or person]) -->|map show| Cli

  subgraph Apps["Front ends"]
    Desktop["VizArchitect.App.Desktop [CHANGED]\nOpen in Editor (menu + Ctrl+G), Edit → Code Editor…,\nLaunching/: starts the editor"]
    Cli["VizArchitect.App.Cli [CHANGED]\nmap show: each box carries `code`"]
  end

  subgraph Shared["Shared libraries"]
    Api["VizArchitect.Core.Api [CHANGED]\nCodeBoxDto.Spot, CodeSpotDto,\nIMachineSettings, CodeEditorDto"]
    Core["VizArchitect.Core [CHANGED]\nCodeNode.Spot, CodeSpotFinder,\nIDiskProbe, code editor settings"]
    Port["VizArchitect.CodePort [CHANGED]\nCodeNodeInfo.Spot (file + line)"]
    Net["VizArchitect.CodePort.Net [CHANGED]\nnotes each type's and member's file + line"]
  end

  subgraph Stores["Data stores"]
    Folder[("System folder\ncode/*.json nodes gain file + line")]
    EditorSettings[("Machine code editor settings [NEW]\ncode-editor.json")]
    Code[("The user's code\nexistence checked, read on generate")]
  end

  Editor[["Architect's code editor [NEW]\nstarted by the desktop"]]

  Desktop --> Api
  Cli --> Api
  Core -. implements .-> Api
  Core --> Port
  Net -. implements .-> Port
  Core --> Folder
  Core --> EditorSettings
  Core -->|exists? folder?| Code
  Net -->|reads| Code
  Desktop -->|starts with file + line| Editor
```

**Nuances**

- **Core knows, the app opens** (your direction). Core works out where a box's code is written: a
  full path on this machine, a path inside the code location, a line, or a problem. It also stores
  the picked editor as plain data. Only the desktop starts a program. The command-line app only
  prints the place.
- **Where code is written is noted at Generate / Refresh** by the language adapter: each type
  (its first file by path order, the same file the map shows it under) and each member (its own
  file). Core keeps it as a path inside the code location plus a line. A code file's path comes
  from its folders, and a build unit's from its code path. Nodes saved before this change have no
  place, so a type or member answers "refresh needed". The system folder's format version stays
  5: the new fields are optional.
- **Every box carries its place (D2).** `CodeMapFor` fills each box's `Spot` right after
  `CodeMapBuilder` works out the level. The builder stays disk-free; the disk checks (does the file
  exist, is the code path a folder) go through a new `IDiskProbe` port. `Spot` is null when the
  box has nothing to open: a namespace, folder, package or package node, a component, or a build
  unit with no code path, or one whose code path is a folder.
- **Read-only safe.** Open in Editor reads only. It never calls `Apply`, so it works while another
  app holds the edit lock.
- **Depends on request 009.** This branch is rebased onto `009-cli-for-agents`, because the
  command-line app exists only there.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where is the architect's picked code editor kept? | [editor-pick-storage](decisions/editor-pick-storage/question.md) | Decided: Core machine settings |
| D2 | How does an app ask Core where a box's code is written? | [code-spot-read](decisions/code-spot-read/question.md) | Decided: On every box |
| D3 | Where in the desktop app does "open this file in the editor" live? | [editor-launcher-home](decisions/editor-launcher-home/question.md) | Decided: Launcher interface |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C1: added the "offer Open in Editor" flow, for breakdown 1.3–1.5 (which boxes show the item, and
  the shortcut shown), separate from opening.
- C3: `IMachineSettings.CodeEditor()` was in the contract but only in the open flow; it's now also
  in the pick flow (it preselects the current pick).
- C4: added the new Launching layer to the desktop's `conventions.md` and the new settings file to
  `external-dependencies.md`.
- No ER diagrams: there's no database. File shapes are in the Core class diagram.
