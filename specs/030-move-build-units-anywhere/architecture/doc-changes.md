# Architecture doc changes

No service, module or test suite is added, and no data store or external system changes, so
`services.md`, `service-level-diagram.md` and `external-dependencies.md` don't change.

## `modules/VizArchitect.Core.Api.md`

**Conventions / plan mode paragraph:** in "Plan-only writes (code nodes, packages,
`MoveBuildUnit`, and the flow writes …)", drop `MoveBuildUnit`, and add after it:

> `MoveBuildUnits` takes a list of `BuildUnitRef`s and a target component, with or without a plan:
> build units already in the target are skipped, and any other refusal throws and moves none.
> `BuildUnitMoveTargetsFor` reads a refused reason (or none) per component for those build units,
> from the snapshot, so it's safe off the UI thread. `FindRequest.Kinds` limits `Find` to some
> kinds of item; null finds every kind.

## `modules/VizArchitect.Core.md`

**Project layout, `Systems/` entry (line 66):** replace "`MarkRemoved`, `MoveBuildUnit` and the `Planned…` code, package and
code-link methods" with:

> `MarkRemoved`, the `Planned…` code, package and code-link methods, and the build unit moves:
> `MovesNeeded` (leaves out build units already in the target), `MoveRefusalFor` (the one rule
> check) and `MoveBuildUnits`, which moves each with `MoveBuildUnit`, re-pointing its links, code
> links and package group home levels.

**Project layout, `Editing/Changes/` list (line 220), and "Every change goes through `OpenSystem.Apply`" (around lines 410 and 430, beside `EditBuildUnitChange`'s new-ID files):** add `MoveBuildUnitsChange`: moves build units to another
component in the actual state; at save it writes each build unit's file under its new component and
deletes the old one, with its code file, and rewrites the link, code and package group files that
point at it.

**Project layout, `Finding/` entry (line 303):** `ItemFinder.Find` takes the kinds to keep (null for all).

## `components/vizarchitect-app-desktop/conventions.md`

**The screen, "Code items move with Cut and Paste…" bullet:** add a sibling bullet after it:

> - **Build units move by dragging them onto a component, or with Move to Component….** On a
>   component's level, dragging build units' boxes (one, or every selected one) out of their
>   component's box and dropping them on the level's empty space moves them into the component
>   being viewed; dropping them into another component's box moves them there. With or without a
>   plan. While dragged, the component that would take them is outlined in blue (a frame inside
>   the map's edge for the viewed component), or shown with the not-allowed look when Core would
>   refuse; the verdicts are read once, aside, when the drag starts
>   (`IOpenSystem.BuildUnitMoveTargetsFor`). Dropped anywhere else, the drag only moves boxes.
>   Move to Component… (Ctrl+M) on one or more selected build units (on a component's level or a
>   code level; lines in the selection are ignored) opens a dialog laid out like Find that lists
>   only components (`FindRequest.Kinds`); its OK moves them. Build units already in the target
>   are skipped; any other refusal moves none.

**"Actions on what's under the pointer are in right-click menus" bullet:** build unit menu becomes
"Open, Edit, Rename, Edit Code, Generate Code / Refresh Code, Expand / Collapse, Move to
Component…, Remove"; add "Remove and Move to Component… also work on another component's build
unit shown on a component's level".

**"Menu items have shortcuts" bullet:** add "Move to Component… is Ctrl+M (Cmd+M) on the map,
shown in the box menu."

**"Dialogs that ask for the same fields share one window" bullet:** change "Add and Edit build unit
use the build unit dialog (ID, name, description, code path)" to add ", and Edit's component
picker, with or without a plan".

## `components/vizarchitect-app-desktop/components.md`

- `ComponentLevelViewModel` row: add "Build units (own, and another component's shown here) move
  on a drop onto the level's space or another component's box (`StartBuildUnitDrag`,
  `MoveVerdictFor`, `DropBuildUnits`), and can be removed from here."
- `CodeLevelViewModel` row: add "Move to Component… on other build units' boxes."
- `BuildUnitDialogViewModel` row: change "under a plan, `Components` and the selected component
  let Edit move the build unit" to "`Components` and the selected component let Edit move the
  build unit (`MoveBuildUnits`)".
- New row `MoveToComponentDialogViewModel`: "Move to Component…: `SearchText` asks
  `IOpenSystem.Find` for components only on every change; `Results` (`FoundItemViewModel` rows)
  with the first selected; OK calls `MoveBuildUnits` for the build units it was opened with, and a
  refusal shows under the list."
- `Map/` list: add "`BuildUnitMoveDrop.cs` works out which component a released or hovering drag
  of build units goes into: the smallest component box under the pointer, the viewed component on
  empty space, or none."
- `MapCanvas.Dragging` description: add "build units inside a component's box move freely, like
  grouped packages, and are dropped through `BuildUnitMoveDrop`."
- Views list: add `MoveToComponentDialog`.

## `components/vizarchitect-app-cli/components.md`

`BuildUnitCommands` entry: `build-unit move` works with or without `--plan`, through
`MoveBuildUnits`.

## Outside `docs/architecture/`

These aren't architecture docs, but they say "Plan only" for the move and must change with it:

- `docs/cli/commands.md`, `### build-unit move`: drop "**Plan only.**"; add "Without `--plan`,
  changes the system as it is now."
- `docs/cli/vizarchitect.1`, `build-unit move`: drop "Plan only."
- `docs/cli/answers-and-failures.md`: drop the "open a plan first" failure for `build-unit move`.
- Domain docs: the changes listed in `request.md` (Build Unit, Plan Change).
