# D3: How does a plan record the changes made to a method's flow?

## Decision (2026-12-03)

Decided: A. One entry per step.

## What this decision is solving

Under a plan, the architect can add and remove member uses, decisions, loops, try blocks and
exits, reorder steps, and move steps between branches, and can build a planned method's flow from
empty. Each changed step is drawn in its plan color. A change that no longer lines up with the
code (for example, the step it was placed after is gone) is flagged. The method is listed as
modified, under its type.

| Today | Where |
|---|---|
| A plan is a list of `PlanEntry` records, one per item, each `Added`, `Removed` or `Changed`, with fields | `src/Core/VizArchitect.Core/Planning/Entries/PlanEntry.cs`, `CodeNodeEntry.cs` |
| An edit made under a plan is folded into its item's entry | `src/Core/VizArchitect.Core/Planning/PlanEditor.cs` |
| Entries are applied to a copy of the actual state by rank, and an entry that no longer fits is flagged | `src/Core/VizArchitect.Core/Planning/OverlayMerge.cs:22` |
| Revert works on one `PlanItemRef` | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` (`RevertPlanItem`) |

## Fixed whatever is picked

- Flow edits are plan-only writes on `IOpenSystem` (`AddFlowStep`, `EditFlowStep`,
  `MoveFlowStep`, `RemoveFlowStep`), wrapped in `SetPlanEntryChange` like other plan edits, and
  refused with no plan open.
- A step is named by its member and a step key. The adapter makes the keys from the step's place
  in the code; a planned step gets a new key from Core.
- The method shows as modified and its type is listed as modified; the merge goes through
  `SoftwareSystem`'s own methods, with no second copy of the rules.

## The question

> "Does a plan keep one entry per changed step, or one entry per method holding its whole planned
> flow?"

## Why it matters

[VizArchitect.Core](../../../../../docs/architecture/modules/VizArchitect.Core.md) builds plans as
item overlays, with flags per entry and revert per `PlanItemRef`. The request wants each step in
its own color, and a flag when "the step it was placed after is gone". That needs to know which
step each change hangs off. The choice also decides how much a refresh can change before every
planned edit to a method is flagged.

## Options

| Option | File | Summary |
|---|---|---|
| A. One entry per step | [per-step.md](per-step.md) | `FlowStepEntry` per added, removed, moved or edited step, placed by parent, branch and the step it comes after. |
| B. One entry per method | [per-method.md](per-method.md) | `MethodFlowEntry` holds the method's whole planned flow and the flow it was based on. |

## Recommendation

**A.** It matches how every other plan change works: one item, one entry, one color, one revert,
one flag. A refresh flags only the steps whose anchor moved, not the whole method. B is simpler
to merge, and is the better choice if flows will mostly be planned from scratch, but any change to
the method's code flags all of its planned edits at once.
