# D2: How does a drag know, before the drop, that a component would refuse the build units?

## Decision (2026-12-17)

Decided: A. All targets on drag start.

## What this decision is solving

While build units are dragged over a component, that component is highlighted, or shown as not
allowed when the move would be refused (request 5.5, 5.6). Whether a move is refused (an ID or
name taken in the target) is a domain rule, so Core must answer it. The drag can't wait on Core
on the UI thread.

| Where | What's there today |
|---|---|
| `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:136` | `LinkTargetsFor`: a verdict per build unit, read once when linking starts, used for the not-allowed look |
| `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:530` | `CodeMoveTargetsFor`: a refused reason per target, read once in the background on Cut |
| `src/Apps/VizArchitect.App.Desktop/ViewModels/SharedCodeCut.cs:85` | runs `CodeMoveTargetsFor` through `MapActivity.RunInBackground` |
| `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Dragging.cs:79` | the canvas asks `CodeMoveDrop` for the box under the pointer on every move |

## Fixed no matter which option

- The drop itself calls `IOpenSystem.MoveBuildUnits`, which checks again; a refusal there shows an
  error and nothing moves.
- `Map/BuildUnitMoveDrop` [NEW] works out which component is under the pointer (the viewed
  component's space, or another component's box). That's screen math, not a rule.
- The not-allowed look is the one linking already uses.

## The question

> "Should the desktop ask Core for every component's verdict once when the drag starts, or ask for
> one component each time the pointer moves over a new one?"

## Why it matters

Domain rules belong in Core, and front ends only ask (desktop `conventions.md`, Thematic Rules).
Reads that grow with the system run off the UI thread through `MapActivity` (desktop
`conventions.md`, View models). Request 019 decided the same question for code moves as "all
targets once" (decision D3 there), and linking does the same.

## Options

| Option | File | Summary |
|---|---|---|
| A. All targets on drag start | [targets-on-drag-start.md](targets-on-drag-start.md) | New `BuildUnitMoveTargetsFor(buildUnits)` returns a refused reason (or none) per component; read once in the background when the drag passes its threshold. |
| B. One check per hover | [check-on-hover.md](check-on-hover.md) | New `BuildUnitMoveCheckFor(buildUnits, toComponentId)`; asked in the background each time the pointer enters a new component. |

## Recommendation

**A. All targets on drag start.** It matches how linking and code moves already work, so there's
one pattern to learn. A system has few components, so one read is cheap, and the hover look never
waits. Pick B only if systems grow to many hundreds of components, where one read per hover would
be cheaper than one for all.
