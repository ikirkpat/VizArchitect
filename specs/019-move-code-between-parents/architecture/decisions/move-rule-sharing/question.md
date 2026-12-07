# D5: How do the move, the one-target check and the every-target check share the move rules?

## Decision (2026-12-07)

Decided: A. One after-move graph.

## What this decision is solving

D3 added a second way to answer "would this move make a build-unit loop?": the move (and the
one-target check) move the code on a copy of the system and look for a loop, while the
every-target check (`CodeMoveTargetsFor`) uses a faster graph test (`LoopAfterMove`) and needs a
test to prove both give the same answers. That's the same rule written twice. A third copy of the
idea already exists: the saved-link loop check walks links the same way.

| Today / current design | Where |
|---|---|
| The saved-link loop check walks one pattern's links breadth-first (`Reaches`) and refuses with `LoopReason` | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs:246-292` |
| A move inside one owner checks kind and "inside itself" inline, then moves | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs:127-142`, `RequireKindFits` `:380`, `IsAtOrInside` `:435` |
| Design: `MovePlannedCodeNode` moves, then `RequireNoBuildUnitLoop` → `BuildUnitDependencies.LoopIn` on the moved system | `core/class-diagram.md` |
| Design: `CodeMoveCheckFor` copies the snapshot's system and runs the move on the copy | `core/flows/check-move.md` |
| Design: `PlannedCodeMoveTargetsFor` uses `CodeMoveRefusalOf` + `BuildUnitDependencies.LoopAfterMove`, with a test that it matches the move | `core/class-diagram.md` notes |

## Fixed whatever is picked

- The kind, "inside itself" and same-name rules live once, in `CodeMoveRefusalOf`, and the move
  throws on its answer.
- The rules stay in `Systems/` on `SoftwareSystem`, and still run inside every plan merge, so a
  saved move that now makes a loop is flagged.
- D3 (all targets on Cut) and D4 (the write reuses the check) stand.

## The question

> "Do the move and both checks share one 'dependencies after the move' calculation, or does
> everything go through the real move on a copy, or do we keep the fast copy with a test that
> keeps it in step?"

## Why it matters

The Core module doc puts domain rules in `Systems/`, once ("Domain rules live in `Systems/`"); a rule
written twice can drift, and the planner would see Paste enabled where the move then refuses, or
grayed out where it would work. The checks also run on every Cut and after every change, and the
Core.Api doc asks for snapshot reads that grow with the system to stay off the UI thread, so how
much each costs matters.

## Options

| Option | File | Summary |
|---|---|---|
| A. One after-move graph | [one-after-move-graph.md](one-after-move-graph.md) | `BuildUnitDependencies` becomes a value: built once from the system, `WithMove` gives the graph after a move, and it answers the loop, the links needed and the links left unused. The move, the one-target check and every-target check all call one `CodeMoveVerdictFor`. Loop paths come from one shared path finder that `Reaches` uses too. No system copies. |
| B. Everything through the real move | [real-move-on-copies.md](real-move-on-copies.md) | No graph shortcut: the every-target check copies the system and runs `MovePlannedCodeNode` once per target. |
| C. Keep two, test they agree | [two-with-agreement-test.md](two-with-agreement-test.md) | The current design: the move works on the moved system, the targets use `LoopAfterMove`, and a test checks they agree. |

## Recommendation

**A.** The rule exists once and every caller asks the same function, so the checks can't disagree
with the move, and no test is needed to keep two copies in step. It's also the cheapest: one graph
per snapshot, no system copies, and each target costs only the moved item's links. B would be
right if systems stayed small, since it needs no new graph code; C has no advantage over A.
