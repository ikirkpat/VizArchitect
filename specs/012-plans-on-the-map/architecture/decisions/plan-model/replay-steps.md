# Option A: Replay steps

A plan is an ordered list of **plan steps**. Each step is one of today's change kinds (add, edit,
remove a component, build unit, external system or link; edit the system's details) or a new
planning-only kind (add, edit, move, remove a code node; add, edit, remove an external package;
add, remove a code link; move a build unit). Core replays the steps over a copy of the actual state
to get the planned system, puts removed items back to get the shown system, and tracks each item's
identity through the replay to give it its statuses.

## Changes

| Layer | File | Change |
|---|---|---|
| Domain | `Systems/SoftwareSystem.cs` | `Plans` list; `AddPlan`, `EditPlan`, `RemovePlan`, `AddPlanStep`, `RevertPlanItem`; `Copy()` for replay |
| Domain | `Planning/Plan.cs` [NEW] | ID, title, description, links, created/updated, ordered `Steps` |
| Domain | `Planning/IPlanStep.cs` [NEW] | `ApplyTo(SoftwareSystem)` and `EffectsOn(PlanTracker)` (what it adds, removes, renames, moves, modifies) |
| Domain | `Planning/Steps/*Step.cs` [NEW] | one class per step kind, wrapping the `SoftwareSystem` call the matching change makes |
| Domain | `Planning/PlanReplay.cs` [NEW] | copies the actual state, applies each step (catching `DomainRuleException` as a flag), records effects |
| Domain | `Planning/PlanTracker.cs` [NEW] | follows each item from its place in the actual state to its place in the plan; gives statuses and ripple-up |
| Domain | `Planning/PlannedSystem.cs` [NEW] | the shown system (planned + removed items put back), statuses per item, flags, change tree |
| Domain | `Systems/CodeNode.cs`, `SoftwareSystem.Code.cs` | planned code nodes (hand-made, with details) and planned packages |
| Editing | `Editing/Changes/*PlanChange.cs` [NEW] | `AddPlanChange`, `EditPlanChange`, `RemovePlanChange`, `AddPlanStepChange`, `RevertPlanItemChange`; each writes `ItemRef.ForPlan` |
| Storage | `Storage/PlanFileDocument.cs`, `PlanStepFileDocument.cs` [NEW] | `plans/<id>.json`: details plus steps, each with a `kind` and its fields |
| Storage | `Storage/JsonSystemFolderStore.cs` | read and write `plans/`; format version 6 |

## Trade-offs

- ✅ A step obeys the same `SoftwareSystem` rules as a change to the actual state; no rule is written twice.
- ✅ Flags come free: a step that throws on replay is flagged with Core's own message.
- ✅ Renames and moves are steps, so "OrderService renamed to OrdersService" is exact, not guessed.
- ✅ New step kinds reuse the change classes' shape, so the pattern is familiar.
- ⚠️ The shown system is rebuilt by replaying every step after each change and each reload. It's
  fast for plans of tens or hundreds of steps; very long plans could get slow.
- ⚠️ Reverting one item drops its steps; later steps that relied on them (a link to a renamed
  item) become flagged until the planner fixes them.
- ⚠️ The plan file is a list of steps, so it reads as history, not as the end result.

## Class diagram (planning in Core)

```mermaid
classDiagram
  class SoftwareSystem {
    Plans
    AddPlan()
    AddPlanStep()
    RevertPlanItem()
    Copy()
  }
  class Plan {
    Id
    Title
    Steps
  }
  class IPlanStep {
    <<interface>>
    ApplyTo(system)
    EffectsOn(tracker)
  }
  class PlanReplay {
    Build(actual, plan) PlannedSystem
  }
  class PlanTracker {
    StatusesOf(item)
    OriginalOf(item)
  }
  class PlannedSystem {
    Shown
    StatusOf(item)
    Flags
    ChangeTree()
  }
  SoftwareSystem "1" o-- "*" Plan
  Plan "1" o-- "*" IPlanStep
  PlanReplay ..> IPlanStep
  PlanReplay ..> PlanTracker
  PlanReplay --> PlannedSystem
```

## Flow: show the system under a plan

```mermaid
flowchart LR
  subgraph Api
    A[OpenSystemApi.Current / CodeMapFor]
  end
  subgraph Editing
    B[OpenSystem.PlannedView]
  end
  subgraph Planning
    C[PlanReplay.Build]
    D[PlanTracker]
  end
  subgraph Systems
    E[SoftwareSystem.Copy]
    F[step.ApplyTo]
  end
  A --> B --> C --> E
  C --> F
  F -- DomainRuleException --> G[flag step]
  C --> D
  C --> H[PlannedSystem: shown system + statuses + flags]
  H --> A
```

## Flow: add a step under a plan

```mermaid
flowchart LR
  subgraph Api
    A[OpenSystemApi.AddComponent]
  end
  subgraph Editing
    B[OpenSystem.Apply AddPlanStepChange]
  end
  subgraph Systems
    C[SoftwareSystem.AddPlanStep]
  end
  subgraph Planning
    D[PlanReplay of plan + new step]
  end
  A --> B --> C --> D
  D -- step throws --> E[DomainRuleException: refused, nothing changes]
  D -- ok --> F[step appended, plans/id.json pending]
```
