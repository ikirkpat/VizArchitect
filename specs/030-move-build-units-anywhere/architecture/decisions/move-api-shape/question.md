# D1: How does a front end ask Core to move several build units at once?

## Decision (2026-12-17)

Decided: A. One list method.

## What this decision is solving

Move to Component…, Ctrl+M and dragging move every selected build unit as one change: build units
already in the target are skipped, and any other refusal moves none of them (request 8). Today
Core moves one build unit at a time, and only under a plan.

| Where | What's there today |
|---|---|
| `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:463` | `void MoveBuildUnit(ItemId componentId, ItemId id, ItemId toComponentId)`: one build unit, plan only |
| `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:621` | turns it into one plan edit through `ApplyPlanOnlyEdit` |
| `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitDialogViewModel.cs:107` | Edit dialog calls it for one build unit |
| `src/Apps/VizArchitect.App.Cli/Commands/BuildUnitCommands.cs:277` | `build-unit move` calls it for one build unit |
| `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:280` | `RemoveItems` already takes a list and makes one change for many items |

## Fixed no matter which option

- Core does the skip-and-all-or-nothing rule, in a new domain `SoftwareSystem.MoveBuildUnits`.
  Front ends never check it themselves.
- Outside a plan, the move is a new `MoveBuildUnitsChange` (`ISystemChange`). Inside a plan, it's
  one `SetPlanEntryChange` with one edit per build unit that moves.
- It works with or without a plan, for the desktop app and the command-line app.

## The question

> "Should Core's single-build-unit move be replaced by one that takes a list, or should the list
> move be added beside it?"

## Why it matters

The C# style and code hygiene rules ask for DRY code and no dead or duplicate paths
(`docs/conventions/code-style.md`). Front ends talk to Core only through `IOpenSystem`
(desktop `conventions.md`, Thematic Rules). Two move methods mean two paths to keep in step. One
list method means every caller of the single move changes.

## Options

| Option | File | Summary |
|---|---|---|
| A. One list method | [one-list-method.md](one-list-method.md) | Replace `MoveBuildUnit` with `MoveBuildUnits(IReadOnlyList<BuildUnitRef>, ItemId toComponentId)`; the Edit dialog and the command-line app pass a list of one. |
| B. List beside single | [list-beside-single.md](list-beside-single.md) | Keep `MoveBuildUnit` for the Edit dialog and the command-line app; add `MoveBuildUnits` for the new desktop ways. |

## Recommendation

**A. One list method.** There's one move rule, so there should be one way in. The single move
becomes a list of one, so the Edit dialog and the command-line app follow the same rule as the
new ways, with no copy of the logic. Pick B only if you want the command-line app's API to stay
untouched for agents that call Core directly. None do today.
