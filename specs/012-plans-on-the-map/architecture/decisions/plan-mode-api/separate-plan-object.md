# Option B: Separate `IOpenPlan`

`IOpenSystem.OpenPlan(ItemId)` returns an `IOpenPlan` that has its own `Current`, `CodeMapFor`,
`Find`, and its own copy of every write (`AddComponent`, `EditBuildUnit`, `AddIntegration`, …),
plus the planning-only writes. Front ends hold either the open system or the open plan and call
whichever is in use.

## Changes

| Layer | File | Change |
|---|---|---|
| Api | `IOpenPlan.cs` [NEW] | every read and write `IOpenSystem` has that a plan can take, plus planning-only ones |
| Api | `IOpenSystem.cs` | `OpenPlan(id)` returns `IOpenPlan`; plan-level members |
| Core / ApiAdapters | `ApiAdapters/OpenPlanApi.cs` [NEW] | implements `IOpenPlan` over `OpenSystem` and the plan |
| Desktop | every view model that changes or reads the system | holds an "edit target" (`IOpenSystem` or `IOpenPlan`) and calls it; or a new shared interface both implement |
| CLI | every command | picks `IOpenSystem` or `IOpenPlan` per call |
| Tests | `FakeOpenPlan.cs` [NEW] | a second fake with the same members |

## API contract change

| Member | Kind | Shape |
|---|---|---|
| `IOpenSystem.OpenPlan(ItemId planId)` | factory | `IOpenPlan` |
| `IOpenPlan` | interface | same reads and writes as `IOpenSystem`'s editing members, plus `Id`, `Close()` |

## Trade-offs

- ✅ Impossible to change the actual state by mistake while holding the plan.
- ✅ Two plans, or a plan and the actual state, could be read side by side later.
- ⚠️ Doubles every write on the Api, and every front-end call site has to pick a target.
- ⚠️ Front ends already call `IOpenSystem` everywhere; this is a wide change to view models and
  commands, against "keep a change scoped to what was asked".
- ⚠️ Two fakes to keep in step.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    OpenPlan(id) IOpenPlan
    AddComponent()
  }
  class IOpenPlan {
    <<interface>>
    Id
    AddComponent()
    CodeMapFor()
    Close()
  }
  class OpenSystemApi
  class OpenPlanApi
  IOpenSystem <|.. OpenSystemApi
  IOpenPlan <|.. OpenPlanApi
  OpenSystemApi ..> OpenPlanApi : creates
```

## Flow: a desktop gesture under a plan

```mermaid
flowchart LR
  subgraph Desktop
    A[SystemLevelViewModel Add component]
    B{plan open?}
  end
  subgraph Api
    C[IOpenSystem.AddComponent]
    D[IOpenPlan.AddComponent]
  end
  A --> B
  B -- no --> C
  B -- yes --> D
  D --> E[OpenPlanApi → OpenSystem.Apply AddPlanStepChange]
```
