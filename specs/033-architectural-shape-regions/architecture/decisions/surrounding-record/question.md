# D6: Which region records that one surrounds another?

## Decision (2026-12-23)

Decided: B. The outer region.

## What this decision is solving

A hollow region can surround one region in its middle (request 1.2.2). It's true on every level. The two
share an edge, so resizing either resizes the other (request 2.3.2). The files, plans and the
command-line app all need one clear place for "who is in whose middle" and for the shared edge's size.

| Today | Where |
|---|---|
| A package group lists what's in it; the package doesn't name its group | `src/Core/VizArchitect.Core/Systems/PackageGroup.cs:38` |
| Neither region code nor files exist yet; a nested region will name the region around it | [class diagram](../../vizarchitect-core/class-diagram.md) |
| A saved center is measured from the region around it (D3) | [saved-position-basis](../saved-position-basis/question.md) |

## What's fixed no matter which option

- A middle holds at most one region, and surrounding can't go in a circle. Core refuses both.
- A surrounded region's center is the center of the one around it. It has no saved center of its own.
- Its rotation is measured from the one around it, as D3 does for nesting, so an onion turns with one
  write.
- It's in the same region as the one around it, worked out from it and never saved twice.
- An empty middle's size is saved on the hollow region, for each level.
- Putting a region in a middle, or taking it out, marks both as modified in a plan (request 13.3).

## The question

> "Should the inner region, the outer region, or both record that one surrounds the other, and the size
> of the edge they share?"

## Why it matters

The [Core module doc](../../../../../docs/architecture/modules/VizArchitect.Core.md) keeps one JSON file
per item, and a plan entry holds only what differs. If the shared edge is saved twice, a Git merge or a
partly reverted plan can leave the two sizes different, which would show as a gap or an overlap.

## Options

| Option | File | Summary |
|---|---|---|
| A. The inner region | [inner-region.md](inner-region.md) | `surroundedBy` on the inner one. Its own size is the shared edge. |
| B. The outer region | [outer-region.md](outer-region.md) | `middle: { region, width, height }` on the hollow one. The inner one's size comes from it. |
| C. Both | [both-regions.md](both-regions.md) | Each names the other and saves its own edge; every write changes both. |

## Recommendation

**A. The inner region.** The shared edge is saved once, so a gap can't be saved. It also reads the same
way as nesting, where the inner region names the one around it. **B** would be better if people mostly
read the outer region's file to see how an onion is built.
