# Flow: See or plan a method flow

Request actions 4, 5 and 7. Unchanged: flows are in memory on `CodeNode.Flow` after loading, as
today, so drawing, `flow show` and plan edits never touch flow files.

```mermaid
flowchart TB
  subgraph Front[Desktop or CLI]
    A[Scope into a method / flow show / flow add…]
  end
  subgraph Api[Core.Api]
    M[IOpenSystem.MethodFlowFor / AddFlowStep…]
  end
  subgraph Core[Core]
    B[MethodFlowBuilder: expands used members' flows from memory]
    P[PlanEditor: flow step entry into the plan]
  end
  subgraph Disk[System folder]
    PF[(plan file)]
  end
  A --> M --> B
  M --> P --> PF
```
