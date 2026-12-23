# D2: How does a plan record changes to a region?

## Decision (2026-12-23)

Decided: A. Placements on their own.

## What this decision is solving

A plan can add, edit, rename, remove, recolor, reshape, nest and arrange a region, and place nodes in
it (request 13). Each of these makes the region modified, is listed, and can be taken back with
Revert Change. The choice decides how finely changes can be taken back.

| Today | Where |
|---|---|
| A plan entry is one item plus a string-to-string field map | `src/Core/VizArchitect.Core/Planning/Entries/PlanEntry.cs` |
| Open-ended details are prefixed fields, `detail.<name>` | `Planning/PlanFields.cs:41` |
| A package group's entry holds its ID, name and description | `Planning/Entries/PackageGroupEntry.cs:10` |
| Each package in a group is its own entry, shown under the group ([014 D2](../../../../014-external-package-groups/architecture/decisions/group-plan-entries/question.md)) | `Planning/Entries/PackageMembershipEntry.cs:11` |
| Memberships apply last, after everything else is added | `Planning/Entries/PackageMembershipEntry.cs:18` |

## What's fixed no matter which option

- A region has its own `RegionEntry` with ID, name, description, shape, color and parent region.
- Region connections use the link entries every other link uses.
- The region is modified; the placed node isn't.
- A field that no longer lines up flags its entry and leaves it out of the planned view, as today.
- Plan files keep the same shape.

## The question

> "Which of a region's changes should be entries of their own in the plan: none, each placed node, or
> each placed node and each level's arrangement?"

## Why it matters

The [Core module doc](../../../../../docs/architecture/modules/VizArchitect.Core.md) says a plan is
an item overlay with one entry per item, holding only what differs. All three fit that; they differ
in what counts as an item. An entry is also what the change list shows as a line, and what Revert
Change takes back.

## Options

| Option | File | Summary |
|---|---|---|
| A. Placements on their own | [placement-entries.md](placement-entries.md) | One entry per placed node; arrangement is `arrangement.<part>.<level>` fields on the region's entry. |
| B. All on the region | [all-on-region.md](all-on-region.md) | One entry per region, holding placements and arrangements as prefixed fields. |
| C. Placements and arrangements on their own | [arrangement-entries.md](arrangement-entries.md) | As A, plus one entry per region and level for its position, rotation and size. |

## Recommendation

**A. Placements on their own.** It matches what you picked for package groups, so an architect can take
back one node's placement alone, and moving a node between regions is one change instead of two.
Position, rotation and size stay details of the region, as the request calls them. **C** would be
better if architects often want to undo a move on one level while keeping the region's other edits.
