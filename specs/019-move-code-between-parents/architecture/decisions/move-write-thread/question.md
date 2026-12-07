# D4: How much of the move itself is worked out off the UI thread?

## Decision (2026-12-07)

Decided: B. Reuse the check.

## What this decision is solving

After the checks (D3), the move is written. Today every plan edit is applied on the thread that
opened the system, and costs three plan merges there: `SetPlanEntryChange` merges the plan before
and after the edit to refuse a new flag, and `RaiseChanged` merges it again to rebuild the planned
view. A move also has to work out the build-unit links it adds and leaves unused (D1), which is
one more merge unless that answer can be reused.

| Today | Where |
|---|---|
| A plan edit merges the plan before and after, on the owner thread | `src/Core/VizArchitect.Core/Editing/Changes/SetPlanEntryChange.cs:68`, `:74` |
| Every `Changed` rebuilds the planned view on the owner thread | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:896` |
| The snapshot for background reads is taken right after, on the owner thread | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:835` |
| A slow write can return `Task` and read before applying (`GenerateCode`: reads code in the background, then applies one change) | `OpenSystemApi.cs:369`; Core module doc, "Every change goes through `OpenSystem.Apply`" |

## Fixed whatever is picked

- The edit is applied by `OpenSystem.Apply` on the owner thread, with the edit lock, as one
  `SetPlanEntryChange` (all or nothing).
- The background check (D3) runs on the snapshot either way.

## The question

> "Does `MoveCodeNode` work out its link edits on the owner thread; reuse the background check's
> answer when nothing changed since; or should the planned view itself be rebuilt off the UI thread
> after every change?"

## Why it matters

The Core module doc says every change goes through `OpenSystem.Apply`, and the Core.Api doc says
everything but the snapshot reads is called on the owner thread. Options A and B keep that. Option C
changes when the planned view is ready after every plan edit, not just moves, which goes beyond this
request.

## Options

| Option | File | Summary |
|---|---|---|
| A. On the owner thread | [owner-thread.md](owner-thread.md) | `MoveCodeNode` works out the link edits with one more merge, then applies, all on the owner thread. |
| B. Reuse the check | [reuse-check.md](reuse-check.md) | `OpenSystemApi` keeps the last `CodeMoveCheckFor` answer with its snapshot; if the snapshot is still current, `MoveCodeNode` uses its edits and only applies. |
| C. Background planned view | [background-planned-view.md](background-planned-view.md) | B, plus `OpenSystem` rebuilds the planned view and the snapshot on a background thread after every change, raising `Changed` when it's ready. |

## Recommendation

**B.** The working-out happens once, in the background, and the owner thread only does what every
plan edit already does. C would take the most work off the UI thread, but it changes the timing of
every plan edit and every read of the planned view, so it deserves its own request; it's the better
choice if plan edits in general feel slow on big systems.
