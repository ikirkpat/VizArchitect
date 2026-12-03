# D2: How does a plan record which packages are in a package group?

## Decision (2026-12-03)

**B. One entry per membership.**

## What this decision is solving

A plan can make, edit, rename and ungroup a package group and move packages in and out of groups
(request 3.4, 4, 5.3). Membership is by package name, a package is in at most one group, and moving
a package from group A to group B changes both (request 3.7, OQ6, OQ9).

| Today | Where |
|---|---|
| A plan entry is one item plus a string-to-string field map | `src/Core/VizArchitect.Core/Planning/Entries/PlanEntry.cs` |
| A changed entry holds only the fields that differ | `Planning/Entries/PlanEntry.cs`, `PlanEditor.Fold` |
| A code node's open-ended details are stored as prefixed fields, `detail.<name>` | `src/Core/VizArchitect.Core/Planning/PlanFields.cs:38` |
| `OverlayMerge` applies entries by rank: changes, removals, additions, parents first | `Planning/OverlayMerge.cs`, `PlanEntry.Rank` |

## What's fixed no matter which option

- A new `PackageGroupEntry` holds the group's ID, name and description; added, removed or changed.
- Adding a package name to a group takes it out of any other group (`SoftwareSystem.MovePackagesToGroup`),
  so the order entries are applied in doesn't matter.
- The group is "modified" when its members change; the packages themselves are unchanged.
- Plan files keep the same shape (`PlanEntryFileDocument`).

## The question

> "Should a group's members be fields on the group's own plan entry, or separate plan entries, one
> per package name?"

## Why it matters

The [Core module doc](../../../../../docs/architecture/modules/VizArchitect.Core.md) says a plan is
an item overlay with one entry per item, holding only what differs, and that entries are applied
through `SoftwareSystem`'s own methods. Both options fit; they differ in what "the item" is, and
so in what the change list and Revert Change show.

## Options

| Option | File | Summary |
|---|---|---|
| A. Member fields on the group entry | [member-fields.md](member-fields.md) | `package.<name>` fields on `PackageGroupEntry`, as `detail.<name>` works for code nodes. One entry per group. |
| B. One entry per membership | [membership-entries.md](membership-entries.md) | A new item kind, "package in group", with its own `PlanItemRef` and entry. |

## Recommendation

**A. Member fields on the group entry.** It matches the request (the group is "modified" when its
packages change; there is one change per group in the list), it reuses the `detail.` prefix
pattern, and Revert Change on the group puts its members back. B would be better if users needed to
revert one package's move without touching the rest of the group.
