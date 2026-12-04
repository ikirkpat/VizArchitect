# D1: Where is "which nodes stay under Diffs Only" worked out?

## Decision (2026-12-04)

Decided: A. Core marks, and leaves out on request.

## What this decision is solving

Diffs Only keeps a node only if it's a diff node (any plan status but "unchanged", flagged
included), is joined to one by a line drawn on the level (either direction, rolled up or not), or
holds a node that stays. Both apps need this: the desktop to hide nodes, the command-line app to
leave them out of `map show` and `flow show`.

| Today | Where |
|---|---|
| Core works out every code level's boxes and lines, each with its plan status | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:88`, `src/Core/VizArchitect.Core.Api/CodeBoxDto.cs`, `src/Core/VizArchitect.Core.Api/CodeLineDto.cs` |
| Core works out every method flow node, each with its plan status | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:98`, `src/Core/VizArchitect.Core.Api/FlowNodeDto.cs` |
| The desktop's world level builds its boxes and lines from `Current` (system, external systems, integrations) | `src/Apps/VizArchitect.App.Desktop/ViewModels/WorldLevelViewModel.cs:141`, `:229` |
| The System and component levels take boxes from `Current` and lines from `CodeMapFor` | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemLevelViewModel.cs:76`, `:99`; `ComponentLevelViewModel.cs:212`, `:242` |
| The command-line app's `map show` and `flow show` print what `CodeMapFor` and `MethodFlowFor` return | `src/Apps/VizArchitect.App.Cli/Commands/MapCommands.cs:76`, `FlowCommands.cs` |

## Fixed whatever is picked

- The rule itself (request breakdown 2, 3, 4.2) and that it follows the plan as it is after every
  `Changed` (request 4.3).
- In a method flow, "joined" means the tree's parent–child edges and arrows back; a node's
  ancestors hold it, the way an expanded box holds its children.
- The desktop's hiding stays screen state (D2 covers how it's kept).
- The command-line app asks with `--diffs-only` on `map show` and `flow show`, and each printed box
  or node says whether connected items were left out (request 8).

## The question

> "Does Core work out which nodes stay under Diffs Only, or does each app work it out from the
> plan statuses it already gets?"

## Why it matters

The desktop conventions say "Levels don't work out roll-ups, which nodes show, copies, class boxes
or arrows back; Core does", and "Product logic goes in `VizArchitect.Core`"
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`). The command-line
conventions say "Product rules live in Core … A command never checks a domain rule itself"
(`docs/architecture/components/vizarchitect-app-cli/conventions.md`). Code Style asks for DRY.
The rule must give the same answer in both apps.

## Options

| Option | File | Summary |
|---|---|---|
| A. Core marks, and leaves out on request | [core-marks.md](core-marks.md) | Core marks every box and flow node it returns (`IsOutsideDiffs`), and the world's system and external systems; with `DiffsOnly` on the request it leaves them out and marks `HasLeftOutNeighbors`. |
| B. Each app works it out | [apps-work-it-out.md](apps-work-it-out.md) | The desktop works it out in `MapLevelViewModel` from box and line plan statuses; the command-line app in `Running/`. Core doesn't change. |
| C. Core only leaves out | [core-leaves-out.md](core-leaves-out.md) | Core gets a `DiffsOnly` request flag only. The desktop reads each level twice (whole and diffs only) and hides the difference. |

## Recommendation

**A.** It keeps "which nodes show" in Core, as both apps' conventions ask, gives both apps one
rule, and costs the desktop no extra read: the marks ride on the reads it already makes. B is
smaller but breaks those conventions and writes the rule twice. C keeps the rule in Core but
doubles the desktop's slowest read on every level. B would only be better if the rule had to work
on screen state Core can't see, which it doesn't.
