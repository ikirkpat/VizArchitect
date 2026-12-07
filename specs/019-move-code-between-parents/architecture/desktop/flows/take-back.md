# Flow: Take a move back in the desktop (request 7)

```mermaid
flowchart LR
  Planner([Planner]) -->|Revert Change on the moved box| Menu[box menu]
  Planner -->|Cut it, Paste at the old place| Paste[paste flow]
  subgraph ViewModels
    Menu --> Revert[PlanReverter: asks first when it drops more than one change, tagged links counted]
  end
  Revert --> Core[IOpenSystem.RevertPlanItem]
  Paste --> Move[IOpenSystem.MoveCodeNode]
  Core --> Changed[Changed → reload]
  Move --> Changed
```

`PlanReverter.ChangeCountOf` also counts the link changes whose `PlanChangeDto.Follows` is the
item (or something inside it), so the question before reverting names every change it drops.
