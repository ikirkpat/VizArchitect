# D4: How do flow edits in a plan keep the map's "calls" links in step?

## Decision (2026-12-03)

Decided: B. Written as link entries.

## What this decision is solving

In a plan, adding a method's first use of a member adds a planned "calls" link between them, and
removing its last use removes it. Those links show in plan colors on the map like any planned
link, and roll up as usual.

| Today | Where |
|---|---|
| A plan can add or remove a "calls" link with a `LinkEntry` | `src/Core/VizArchitect.Core/Planning/Entries/LinkEntry.cs` |
| Planned code links go through `SoftwareSystem`'s `Planned…` code-link methods | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Code.cs` |
| Merging applies entries by rank; there's no second copy of the rules | `src/Core/VizArchitect.Core/Planning/OverlayMerge.cs:22` |

## Fixed whatever is picked

- Only methods whose flow the plan changes are affected; other "calls" links are the code's.
- Uses count the same way the adapter counts them (a private helper's uses are the public
  method's), so a flow and its links agree.
- The resulting links have plan statuses, colors and roll-ups like other planned links.

## The question

> "Are the planned 'calls' links worked out from the planned flow when the plan is merged, or
> written into the plan as their own link entries when the flow is edited?"

## Why it matters

[VizArchitect.Core](../../../../../docs/architecture/modules/VizArchitect.Core.md) says a plan's
entries are checked by merging them through `SoftwareSystem`'s methods, with no second copy of the
rules. If links are written as entries, two records say the same thing and can drift apart (for
example, after reverting one step). If they're worked out, the plan file doesn't show them, and
the change list must still show them.

## Options

| Option | File | Summary |
|---|---|---|
| A. Worked out on merge | [derived.md](derived.md) | After flow step entries apply, `OverlayMerge` recomputes each changed method's outgoing "calls" links from its planned flow. |
| B. Written as link entries | [link-entries.md](link-entries.md) | `PlanEditor.Fold` adds or removes a `LinkEntry` when a flow edit adds the first or removes the last use. |

## Recommendation

**A.** The flow is the one record, so links can't drift from it. Reverting a step, or a refresh
changing the code, gives the right links with no extra bookkeeping. B is better if the architect
should be able to revert a "calls" link on its own while keeping the step. The request doesn't ask
for that.
