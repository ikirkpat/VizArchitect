# D1: Are the removals and marks that follow a change worked out when the plan is read, or saved in the plan?

## Decision (2026-12-15)

Decided: **A. Work it out when read** ([read-time.md](read-time.md)).

## What this decision is solving

A removal now takes along every link into the removed item, and the flow steps that use a removed
member. A signature change now marks the links ending at the member, their callers, and the flow
steps using it. None of these are changes of their own (request Q1, Q5): they aren't listed,
can't be reverted alone, and go when the change that caused them goes.

The code already has two ways of making something "follow" a change:

| What | Where | How it follows |
|---|---|---|
| Links **out of** a removed item show removed | `src/Core/VizArchitect.Core/Planning/PlannedSystem.cs:181` (`WholeStatusOf`), `Planning/PlanItemRef.cs:189` (a link is held by its source) | Worked out when the status is read. Nothing is saved. |
| Code links whose ends a move took along show moved | `Planning/PlannedSystem.cs:70` (`FollowedLinkPlaces`), `:165` | Worked out when read. Nothing is saved. |
| "Package reference" links a code move adds or removes | `Planning/PlanEditor.cs:191` (`FollowMoveLinks`), `Planning/PlanFields.cs` (`follows…` fields) | Saved as `LinkEntry`s tagged with the moved item; dropped when the move is folded back or reverted. |
| Reverting a change | `Editing/Changes/RevertPlanItemChange.cs:17` | Drops the item's entry (and the entries tagged with it). |
| Every status the map, flows, lines, Show Only Diffs and the command-line app show | `Planning/PlannedSystem.cs:138` (`StatusOf`) | One place: every reader goes through it. |

## Fixed no matter which option

- Only `VizArchitect.Core`'s `Planning/` changes. No endpoint, DTO, desktop or command-line code
  changes: they all read `StatusOf`.
- The change list (`PlanChangeTree`) lists only the change that caused the marks.
- A link or step the plan already removes stays removed; one it adds stays new.
- Which edits count as a signature change is D2.

## The question

> "Do we work out what follows a removal or a signature change each time the plan is read, or save
> it in the plan file when the edit is made?"

## Why it matters

What follows a change has to stay right when other things change: a code refresh finds a new
caller, another plan change adds a link, the user reverts. The [Core module doc](../../../../../docs/architecture/modules/VizArchitect.Core.md)
(Planning) documents both patterns: tagged entries for move links, and read-time "moved" links with
no entry. Both follow the conventions, so this is a choice between two valid options.

## Options

| Option | File | Summary |
|---|---|---|
| A. Work it out when read | [read-time.md](read-time.md) | `PlannedSystem` works out the followers from the plan's entries and the shown system, like links out of a removed item today. Nothing new is saved. |
| B. Save tagged entries | [stored-entries.md](stored-entries.md) | `PlanEditor.Fold` saves an entry per follower, tagged with its cause, like move links; reverting drops them. Needs a new "marked" entry change. |

## Recommendation

**A.** The request asks for exactly what links out of a removed item already do, and that's
worked out when read. It can't go stale: a caller the code gains later, or a link added after the
removal, is covered with nothing to update, and reverting or editing back to the code needs no
cleanup. B would be better only if the plan file had to carry the marks for something that
doesn't read it through `PlannedSystem`, and nothing does today.
