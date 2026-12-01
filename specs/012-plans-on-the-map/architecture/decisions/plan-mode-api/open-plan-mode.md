# Option A: Plan mode on `IOpenSystem`

`IOpenSystem` gains `OpenPlanId`, `OpenPlan(ItemId)` and `ClosePlan()`. The open plan is session
state in `OpenSystem` (like `MarkedNew`): never saved. While it's set, `OpenSystemApi` wraps each
write's change in an `AddPlanStepChange` and maps reads from the planned view.

## Changes

| Layer | File | Change |
|---|---|---|
| Api | `IOpenSystem.cs` | `OpenPlanId`, `OpenPlan`, `ClosePlan`, plus the fixed plan-level members |
| Core / Editing | `Editing/OpenSystem.cs` | `OpenPlanId`, `PlannedView` (rebuilt on `Changed`), `OpenPlan`, `ClosePlan` |
| Core / ApiAdapters | `ApiAdapters/OpenSystemApi.cs` | a `ApplyEdit(change)` helper: plan open → `AddPlanStepChange(planId, step)`, else the change; reads use `PlannedView.Shown` when a plan is open |
| Desktop | `ViewModels/MainWindowViewModel.cs` | Plan menu calls `OpenPlan` / `ClosePlan`; title shows the plan |
| CLI | `Running/SystemFolderRunner.cs` | after `Open`, calls `OpenPlan(call.PlanId)` when a plan is named |
| Tests | `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.cs` | the new members |

## API contract change

| Member | Kind | Shape |
|---|---|---|
| `OpenPlanId` | read | `ItemId?` |
| `OpenPlan(ItemId planId)` | write | `void`; throws `DomainRuleException` (no such plan) |
| `ClosePlan()` | write | `void` |

## Trade-offs

- ✅ No front-end call site changes for today's gestures and commands.
- ✅ Keeps "one method per user action" and "view models call only `IOpenSystem`".
- ✅ The CLI's `--plan` is one call in one place (`SystemFolderRunner`).
- ⚠️ The same call means two things depending on the mode, so a front end has to show the mode
  clearly (the desktop title and panel, the CLI's `planId`).
- ⚠️ Writes that can't go into a plan (generating, grouping, code location) need to be listed so
  they're clearly not wrapped.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    OpenPlanId
    OpenPlan(id)
    ClosePlan()
    AddComponent()
    CodeMapFor()
  }
  class OpenSystemApi {
    ApplyEdit(change)
  }
  class OpenSystem {
    OpenPlanId
    PlannedView
    Apply(change)
  }
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> OpenSystem
```

## Flow: a desktop gesture under a plan

```mermaid
flowchart LR
  subgraph Desktop
    A[SystemLevelViewModel Add component]
  end
  subgraph Api
    B[IOpenSystem.AddComponent]
  end
  subgraph Core
    C[OpenSystemApi.ApplyEdit]
    D[OpenSystem.Apply AddPlanStepChange]
  end
  A --> B --> C
  C -- no plan --> E[OpenSystem.Apply AddComponentChange]
  C -- plan open --> D
  D --> F[Changed] --> A
```
