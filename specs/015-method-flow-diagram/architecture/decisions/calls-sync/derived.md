# A. Worked out on merge

| Layer | File | Change |
|---|---|---|
| Core | `Planning/OverlayMerge.cs` | `[CHANGED]` after flow step entries, calls `SoftwareSystem.SyncPlannedCalls(member)` for each method with flow entries |
| Core | `Systems/SoftwareSystem.Flows.cs` | `[NEW]` `SyncPlannedCalls`: adds the "calls" links the flow uses and the code doesn't have, and marks removed those the flow no longer uses |
| Core | `Flows/FlowUses.cs` | `[NEW]` the members a flow uses (walks steps and inner functions) |
| Core | `Planning/PlannedSystem.cs` | `[CHANGED]` those links get a status (added / removed) from the sync, shown under the method in the change tree |

No API change.

**Trade-offs**

- ✅ One record (the flow); links can't drift from it.
- ✅ Reverting a step, or a refresh, gives the right links for free.
- ⚠️ A "calls" link made this way can't be reverted on its own; it goes with its steps.
- ⚠️ The plan file doesn't list these links; the change list works them out.

```mermaid
classDiagram
  class OverlayMerge { +Build() CHANGED }
  class SoftwareSystem { +SyncPlannedCalls(member) NEW }
  class FlowUses { +Of(flow) NEW }
  OverlayMerge --> SoftwareSystem
  SoftwareSystem --> FlowUses
```

```mermaid
flowchart LR
  subgraph Planning
    Merge[OverlayMerge.Build] --> Steps[apply FlowStepEntries] --> Sync[SyncPlannedCalls per changed method]
  end
  Sync --> Links[planned calls links: added / removed]
  Links --> Map[CodeMapBuilder: colors + roll-ups]
```
