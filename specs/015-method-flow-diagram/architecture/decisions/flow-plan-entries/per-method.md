# B. One entry per method

| Layer | File | Change |
|---|---|---|
| Domain.Common | `ItemKind.cs` | `[CHANGED]` `MethodFlow` |
| Core.Api | `PlanItemRef.cs` | `[CHANGED]` `ForMethodFlow(member)` |
| Core | `Planning/Entries/MethodFlowEntry.cs` | `[NEW]` the whole planned flow, plus the flow it was based on |
| Core | `Planning/OverlayMerge.cs` | `[CHANGED]` replaces the method's flow; flags it when the code's flow differs from the base |
| Core | `Systems/SoftwareSystem.Flows.cs` | `[NEW]` `SetPlannedFlow` |
| Core | `Flows/FlowDiff.cs` | `[NEW]` works out which steps are added, moved or removed, for colors |

**API contract**

```text
AddFlowStep / EditFlowStep / MoveFlowStep / RemoveFlowStep   (same as A; each rewrites the method's one entry)
RevertPlanItem(PlanItemRef.ForMethodFlow(member))            reverts every flow change to the method at once
errors: DomainRuleException (no plan open, step gone, bad place)
```

**Trade-offs**

- ✅ One entry per method; the merge is one replace.
- ✅ Planning a new method's flow from empty is natural.
- ⚠️ Any change to the method's code flags every planned edit to it.
- ⚠️ Revert is all or nothing per method, unlike other plan changes.
- ⚠️ Colors need a diff between base and planned flow.

```mermaid
classDiagram
  class PlanEntry
  class MethodFlowEntry { +PlannedFlow +BaseFlow NEW }
  class FlowDiff { +StatusOf(step) NEW }
  PlanEntry <|-- MethodFlowEntry
  MethodFlowEntry --> FlowDiff
```

```mermaid
flowchart LR
  Edit[flow edit] --> Api[OpenSystemApi] --> Fold[PlanEditor.Fold: MethodFlowEntry] --> Merge[OverlayMerge: SetPlannedFlow]
  Merge -->|base differs from code| Flag[PlanFlag on whole method]
```
