# System Architecture: Change List View Modes

Only the desktop app changes, with small additions to the Core and Core.Api modules it uses. No
service is added; the command-line app is untouched.

```mermaid
flowchart LR
  user([Architect]) --> desktop
  subgraph desktop[VizArchitect.App.Desktop CHANGED]
    panel[Change list panel: three-way mode choice]
    layout[Change list layout: Compact / Minimal]
    memory[Mode memory: one per app]
  end
  subgraph core[VizArchitect.Core + Core.Api CHANGED]
    tree[Change tree + IsOwnChange]
    settings[Machine settings: + change list view mode]
  end
  cli[VizArchitect.App.Cli unchanged] --> tree
  panel --> layout
  layout --> tree
  panel --> memory
  memory --> settings
  settings --> file[(code-editor.json)]
```

Nuances:

- Core marks each change list entry with whether the plan changed it itself (`IsOwnChange`); the
  desktop does the folding, flattening and paths (D1). The command-line app ignores the new field.
- The last picked mode is kept in the existing `code-editor.json` machine settings file, behind
  `IMachineSettings` (D2). Each window keeps its own mode; a split-off window copies it; any other
  new window, and the next run, starts with the last one picked.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where are the Compact and Minimal layouts worked out? | [layout-home](decisions/layout-home/question.md) | Decided: Desktop lays it out |
| D2 | Where is the last picked view mode kept on the machine? | [mode-storage](decisions/mode-storage/question.md) | Decided: Add to code-editor.json |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: added a flow for the command-line app's unchanged change list (C1); added
the Core.Api and Core module doc entries for the new DTO field and setting (C4); C3 passes with no
endpoints, since the desktop app has no API.
