# A. One entry per step

| Layer | File | Change |
|---|---|---|
| Domain.Common | `ItemKind.cs` | `[CHANGED]` `FlowStep` |
| Core.Api | `PlanItemRef.cs` | `[CHANGED]` `ForFlowStep(member, stepKey)` |
| Core | `Planning/Entries/FlowStepEntry.cs` | `[NEW]` fields: kind, uses, text, parent, branch, after |
| Core | `Planning/PlanItemRef.cs`, `PlanEditor.cs`, `PlanFields.cs` | `[CHANGED]` flow step refs and fields |
| Core | `Planning/OverlayMerge.cs` | `[CHANGED]` applies flow step entries after code nodes, through `SoftwareSystem.Flows` |
| Core | `Systems/SoftwareSystem.Flows.cs` | `[NEW]` `AddPlannedFlowStep`, `EditPlannedFlowStep`, `MovePlannedFlowStep`, `RemovePlannedFlowStep` |
| Core | `Planning/PlanChangeTree.cs` | `[CHANGED]` step entries roll up to their method, listed as modified under its type |

**API contract**

```text
AddFlowStep(FlowStepDraft)            FlowStepDraft: Member CodeBoxRef, Kind FlowNodeKind, Uses CodeBoxRef?, Text string?, Place FlowPlace
EditFlowStep(FlowStepRef, FlowStepDraft)
MoveFlowStep(FlowStepRef, FlowPlace)  FlowPlace: Parent string?, Branch int, After string?
RemoveFlowStep(FlowStepRef)           FlowStepRef: Member CodeBoxRef, Key string
RevertPlanItem(PlanItemRef.ForFlowStep(...))  (existing)
errors: DomainRuleException (no plan open, step gone, bad place, kind needs uses/text)
```

**Trade-offs**

- ✅ Per-step colors, flags and reverts, the same as every other plan change.
- ✅ A refresh flags only steps whose parent or "after" step is gone.
- ⚠️ Moves and reorders need anchors; a step after a planned step anchors on a planned key.
- ⚠️ More entries in the plan file for heavy edits.

```mermaid
classDiagram
  class PlanEntry
  class FlowStepEntry { +Kind +Uses +Text +Parent +Branch +After NEW }
  class SoftwareSystem { +AddPlannedFlowStep() +MovePlannedFlowStep() NEW }
  PlanEntry <|-- FlowStepEntry
  FlowStepEntry --> SoftwareSystem
```

```mermaid
flowchart LR
  subgraph App
    Edit[drag / details panel / flow move]
  end
  subgraph Core
    Api[OpenSystemApi.MoveFlowStep] --> Wrap[SetPlanEntryChange] --> Fold[PlanEditor.Fold: FlowStepEntry]
    Fold --> Merge[OverlayMerge: SoftwareSystem.MovePlannedFlowStep]
    Merge -->|anchor gone| Flag[PlanFlag]
  end
  Edit --> Api
```
