# Flow: delete a plan, wherever its file is (request 4.4)

```mermaid
flowchart TB
  App([Desktop / CLI]) --> Del["IOpenSystem.DeletePlan(PlanRef)"]
  subgraph Editing
    Del --> Lock[OpenSystem.Apply: take edit lock]
    Lock --> Change[DeletePlanChange: FilesToDelete = ItemRef.ForPlan place]
    Change --> Remove[SoftwareSystem.RemovePlan place]
    Remove --> Save[Save: desktop right away, CLI after the command]
    Save --> Forget[IRecentPlans.Forget, if it was outside a plans folder]
  end
  subgraph Storage
    Save --> Delete[File.Delete at FilePathOf place]
  end
  Delete --> Disk[(that .vap only; copies untouched)]
```
