# D1 option C: Worked out again

## Changes

| Layer | File | Change |
|---|---|---|
| Planning | `Planning/PlanEditor.cs` | `FollowPackageReferences(entries, planned)`: for every pair of build units, add a "package reference" entry where code now needs one; drop an Added one no code needs, and a Removed one code needs again |
| Editing | `Editing/Changes/RevertPlanItemChange.cs` | After reverting a code item, run `FollowPackageReferences` again, as for "calls" links |

## Trade-offs

- ✅ Closest to how "calls" links follow a method flow today.
- ✅ No tag fields.
- ⚠️ Can't tell a hand-made "package reference" link with no code using it from one a move added:
  a revert would drop the planner's own link.
- ⚠️ A removal the planner agreed to is undone whenever some later edit makes code use the link
  again, even if the planner wanted it gone.

## Class diagram

```mermaid
classDiagram
  class PlanEditor { +FollowPackageReferences(entries, planned) [NEW] }
  class RevertPlanItemChange { re-follows package references [CHANGED] }
  RevertPlanItemChange --> PlanEditor
```

## Flow: move with link changes

```mermaid
flowchart LR
  subgraph Api[OpenSystemApi]
    M[MoveCodeNode] --> Ch[SetPlanEntryChange: move edit]
  end
  subgraph Planning
    Ch --> F[Fold move] --> P[FollowPackageReferences over every build unit pair]
  end
  P --> Plan[(plan entries)]
```
