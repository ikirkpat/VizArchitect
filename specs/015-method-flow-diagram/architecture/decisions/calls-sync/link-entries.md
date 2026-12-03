# B. Written as link entries

| Layer | File | Change |
|---|---|---|
| Core | `Planning/PlanEditor.cs` | `[CHANGED]` folding a flow edit also adds or removes a `LinkEntry` when it's the first or last use |
| Core | `ApiAdapters/OpenSystemApi.cs` | `[CHANGED]` flow edits are applied as one `SetPlanEntryChange` holding the step entry and any link entry |
| Core | `Planning/PlanReverter` path (`RevertPlanItemChange`) | `[CHANGED]` reverting a step re-checks first/last use and adds or drops the link entry |

No API change.

**Trade-offs**

- ✅ Each link is in the plan file, and can be reverted on its own.
- ⚠️ Two records for one fact; reverting a step, or a refresh, must fix the link entries too.
- ⚠️ "First use" and "last use" are checked when folding, against a planned view that may change.

```mermaid
classDiagram
  class PlanEditor { +Fold() CHANGED }
  class FlowStepEntry
  class LinkEntry
  PlanEditor --> FlowStepEntry
  PlanEditor --> LinkEntry
```

```mermaid
flowchart LR
  Edit[AddFlowStep] --> Fold[PlanEditor.Fold] --> Step[FlowStepEntry]
  Fold -->|first use| Link[LinkEntry: calls added]
```
