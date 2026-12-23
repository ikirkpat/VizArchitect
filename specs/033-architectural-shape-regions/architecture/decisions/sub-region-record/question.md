# D7: How are a sub-region's place and share saved?

## Decision (2026-12-23)

Decided: A. Place and share on each sub-region, amended: reordering isn't a diff in a plan.

How that's read: with a plan open, the new place is saved in the plan and the map shows it. The
sub-region isn't listed, colored, counted or marked as modified for it. A changed share still is.
Reverting a sub-region's other changes keeps its place; discarding the plan's changes drops it.

## What this decision is solving

A sub-region fills a portion of the region around it, next to the other sub-regions (request 5.3). The
architect can reorder them, drag the borders between them, or share the region equally. Each level keeps
its own places and shares.

| Today | Where |
|---|---|
| A flow step in a plan records its order as "after this step" | `src/Core/VizArchitect.Core/Planning/PlanFields.cs:53` |
| Items of a kind load in ID order, so the order they were added in is lost | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:1006` |
| A plan entry has one line per item, and arrangements are fields on the region (D2) | [plan-region-entries](../plan-region-entries/question.md) |

## What's fixed no matter which option

- Being a sub-region is true on every level, and so is the order they were added in. Place and share are
  saved for each level.
- A share is a part of the whole region (0 to 1), so it survives the outer region being resized.
- With no saved share, a sub-region takes what its contents need. With no saved place, it's in the
  order it was added.
- Core can't know how much room contents need, since that depends on text size. The desktop draws a
  sub-region bigger than its share when it has to.
- Sub-regions are packed side by side and the free space comes after the last one. A level that leaves
  one out (request 2.1.5) closes up.
- Dragging a sub-region's border marks it as modified (request 13.3). Reordering did too when this was
  written; the decision above changed that.

## The question

> "Should each sub-region save its own place and share, should the outer region save the list, or should
> each sub-region save the angle it starts at?"

## Why it matters

The [Core module doc](../../../../../docs/architecture/modules/VizArchitect.Core.md) says a save writes
only the files a change touches. The choice decides what one drag writes, what the plan marks as
modified, and what happens when two people divide the same ring.

## Options

| Option | File | Summary |
|---|---|---|
| A. Place and share on each sub-region | [on-sub-region.md](on-sub-region.md) | A sortable place number and a share, for each level. |
| B. A list on the outer region | [on-outer-region.md](on-outer-region.md) | An ordered list of `{ region, share }`, for each level. |
| C. Start angle and share on each sub-region | [start-angle.md](start-angle.md) | Each says exactly where it begins, so gaps can stay between them. |

## Recommendation

**A. Place and share on each sub-region.** Moving one writes and marks only that one, as the request
asks, and two people adding sub-regions don't clash. **C** would be better if architects want gaps
between sub-regions, and **B** if the order matters more than who changed what.
