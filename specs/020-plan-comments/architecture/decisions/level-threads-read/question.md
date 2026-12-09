# D3: How does a map level learn which threads to show, and on what?

## Decision (2026-12-09)

Decided: A. One read per view.

## What this decision is solving

Each level needs to know which threads belong on it: on-node threads whose nodes or lines are on
the level (never the scope node itself), inside threads for the level's scope, and which items each
one is on, so it can put one marker on the first item drawn (Q1, Q13), count threads per item (Q14)
and show inside threads in the corner (Q15). Notes can change while the plan doesn't (the other
app's reply, Q6), and markers must follow without the map reloading.

| Today | Where |
|---|---|
| Core marks every box under a plan (`PlanStatus`, `IsOutsideDiffs`) on map reads; levels don't work these out | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:100`, `:118`; desktop conventions, "One view model per map level" |
| The world level reads `IOpenSystem.Current`, not `CodeMapFor` | Desktop components doc, `WorldLevelViewModel` |
| Hidden boxes (Hide, Diffs Only, closed boxes) are the level's own screen state | Desktop conventions, "Boxes can be hidden" |
| Levels already name boxes the way a plan does (`PlanItemRefs`) | `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanItemRefs.cs:9` |

## Fixed whatever is picked

- Core resolves each thread's targets against the plan as it stands (rule 4 of the request) and
  drops out-of-date threads.
- Core decides on-node vs inside (never the scope's own on-node threads; only its inside threads).
- The level decides what's drawn (hidden, closed, Diffs Only) and which drawn item is first, since
  only the map knows positions.

## The question

> "Does Core hand a level its threads through one new read for any view (`ThreadsOn`), which the
> level matches to its drawn boxes and lines; or does Core mark thread counts on the boxes and lines
> of every map read (`CodeMapDto`, `MethodFlowDto`, `SystemDto`)?"

## Why it matters

The desktop conventions say levels don't work out roll-ups, copies or which nodes show; Core does,
and marks DTOs (Diffs Only). Marks on map DTOs follow that pattern most closely. But marks arrive
only with a map read, and a map read happens on `Changed`; notes don't raise `Changed` (D1 A), so
another app's reply would not show until the next map reload. Both options are allowed by the
conventions.

## Options

| Option | File | Summary |
|---|---|---|
| A. One read per view | [threads-on-view.md](threads-on-view.md) | `IOpenSystem.ThreadsOn(ThreadViewRef)` gives the view's threads with their resolved targets; levels re-read it on `NotesChanged` and on `Changed`, and match targets to drawn items. |
| B. Marks on map DTOs | [marks-on-maps.md](marks-on-maps.md) | Each box and line DTO carries `ThreadIds`; inside threads ride on the map DTO; a `NotesChanged` forces a full map reload. |

## Recommendation

**A.** It works the same on every level (the world level included), and a new note only re-reads
threads, not the whole map, so a reply from the agent shows without redrawing or re-laying out
anything. Core still does all the thinking about which threads belong to the view. B is the better
choice if a future request needs thread counts in the command-line app's `map show` too.
