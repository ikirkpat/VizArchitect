# D1: Where are the Compact and Minimal layouts worked out?

## Decision (2026-12-17)

Desktop lays it out ([desktop-layout.md](desktop-layout.md)).

## What this decision is solving

Compact folds runs of single entries onto one line with a path; Minimal flattens the list to the
entries the plan changed itself, each with its path. Something has to turn the change tree into
those lines.

| Today | Where |
|---|---|
| Core builds the change tree, one shape only | `src/Core/VizArchitect.Core/Planning/PlanChangeTree.cs:16` |
| Core.Api hands it out as a tree of entries | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:370`, `PlanChangeDto.cs:16` |
| The desktop shows each entry as it comes | `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs:136` |
| The map's own folding is worked out in the desktop, in a plain class | `src/Apps/VizArchitect.App.Desktop/Map/BoxFolding.cs:11` |
| An entry doesn't say whether the plan changed it itself or only holds changes | `PlanChangeDto.cs:16` (status is "Modified" either way) |

## Fixed no matter which option

- Core works out **whether an entry is changed itself** (its own change, a flag, a followed link,
  or a type standing in for its members' changes) and adds it to each entry as `IsOwnChange`. That
  is a plan rule, so it belongs in Core either way.
- Structured mode stays the tree Core gives today.
- The command-line app doesn't change.

## The question

> "Does Core lay out the Compact and Minimal lines, or does the desktop lay them out from the tree
> Core already gives?"

## Why it matters

`docs/architecture/components/vizarchitect-app-desktop/conventions.md` says product logic goes in
Core behind Core.Api, and also keeps screen-only arrangement (the map's `BoxFolding`) in the
desktop as plain, testable classes. Folding and flattening a list is how one screen arranges data,
but the paths and folding rules come from the request's domain rules. Both readings are allowed.

## Options

| Option | File | Summary |
|---|---|---|
| Desktop lays it out | [desktop-layout.md](desktop-layout.md) | A plain desktop class turns Core's tree (plus `IsOwnChange`) into Compact or Minimal lines. |
| Core lays it out | [core-layout.md](core-layout.md) | `IOpenSystem` gets a way to ask for the change list in a mode; Core returns ready lines with their paths. |

## Recommendation

**Desktop lays it out.** It matches how the map's folding already works (`BoxFolding`), keeps
Core.Api to one shape of change list that both apps share, and the only plan rule involved
(changed itself) still lives in Core. Core laying it out would be better if the command-line app
were ever to offer these modes too.
