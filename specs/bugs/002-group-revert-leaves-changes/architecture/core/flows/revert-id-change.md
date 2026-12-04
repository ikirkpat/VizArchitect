# Flow: reverting a group's ID change leaves no package naming the new ID (request action 3, guard)

```mermaid
flowchart LR
  User([Planner reverts a group with a new ID]) --> R[RevertPlanItemChange]
  subgraph Planning
    R --> E["EntriesInside(group at new ID): own entry + memberships naming the new ID (packages in it now)"]
  end
  E --> K[(remaining entries name no new ID)]
  K --> User
```

Already works (`PlanEditor.WithMembershipsFollowingGroupId` keeps memberships on the shown ID, and
they're inside the group). Covered by a guard test.
