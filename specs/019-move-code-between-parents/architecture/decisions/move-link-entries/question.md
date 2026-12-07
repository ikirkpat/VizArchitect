# D1: How does a move record the build-unit links it adds or removes?

## Decision (2026-12-07)

Decided: A. Tagged link entries.

## What this decision is solving

A move to another build unit can make one build unit use another with no "package reference"
link between them. The plan must then add that link (request OQ5). It can also leave a saved link
that no code uses any more, which the planner may ask to remove (OQ10). Those link changes must
happen together with the move, and be undone together with it, by Revert Change or by moving the
item back (request 7.1, 7.2, and the all-or-nothing requirement).

| Today | Where |
|---|---|
| A plan holds one entry per changed item; a link is its own `LinkEntry` (Added or Removed) | `src/Core/VizArchitect.Core/Planning/Entries/LinkEntry.cs` |
| One user action can write several entries in one change: `SetPlanEntryChange` folds a list of `PlanEdit`s and refuses them all if any is flagged | `src/Core/VizArchitect.Core/Editing/Changes/SetPlanEntryChange.cs:38`, `:77` |
| A flow step edit follows its "calls" links: `FollowCallsLinks` adds or removes a `LinkEntry` from the step's use counts | `src/Core/VizArchitect.Core/Planning/PlanEditor.cs:66`, `:300` |
| Reverting a step works the "calls" links out again from the counts | `src/Core/VizArchitect.Core/Editing/Changes/RevertPlanItemChange.cs:101` |
| An edit that matches the actual state again drops its entry | `src/Core/VizArchitect.Core/Planning/PlanEditor.cs:112` |

## Fixed whatever is picked

- Core works out which links the move needs (`BuildUnitDependencies`, in `Systems/`), and the
  same read (`IOpenSystem.CodeMoveCheckFor`) tells the apps before the move, so the desktop can ask
  and the command line can report.
- Added links are "new" and removed ones "removed" on the map and in the change list, like any
  link change.
- A link the planner added or removed by hand is never touched by a move or its revert.

## The question

> "Does the move write the build-unit links it adds or removes as their own link entries, tagged
> with the move they belong to; as fields inside the move's own entry; or as plain link entries
> that are worked out again from the code when the move is reverted?"

## Why it matters

The VizArchitect.Core module doc says every plan change is a `PlanEntry` merged through
`SoftwareSystem`'s own methods, with no second copy of the rules, and that statuses come from
entries. Revert Change and "move it back" must undo the link changes exactly, without dropping a
link the planner made by hand. All three options follow the conventions; they differ in how
revert finds what to undo.

## Options

| Option | File | Summary |
|---|---|---|
| A. Tagged link entries | [tagged-link-entries.md](tagged-link-entries.md) | Each link the move adds or removes is a normal `LinkEntry`, with fields naming the moved item. Revert and "move back" drop the entries tagged with that item. |
| B. Inside the move entry | [inside-move-entry.md](inside-move-entry.md) | The move's own `CodeNodeEntry` lists the links it adds and removes in its fields; applying the move applies them too. |
| C. Worked out again | [worked-out-again.md](worked-out-again.md) | Plain `LinkEntry`s, like "calls" links. Revert keeps a "package reference" entry only while code still needs it. |

## Recommendation

**A.** The links stay ordinary link entries, so every screen, status and Revert Change on a link
works as it does today, and the tag tells revert exactly what the move did. C would be simpler,
but it can't tell a link the planner added by hand with no code using it yet from one a move
added, so a revert could drop the planner's own link. B would be better only if a move's links
should never be reverted on their own; today every link change can be.
