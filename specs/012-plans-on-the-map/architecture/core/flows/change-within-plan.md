# Core flow: add, edit, move and remove things within a plan (request 3)

```mermaid
flowchart LR
  subgraph Api
    A1[today's writes: AddComponent, EditBuildUnit, RemoveExternalSystem, AddIntegration…]
    A2[plan-only writes: AddCodeNode, EditCodeNode, MoveCodeNode, RemoveCodeNode, MoveBuildUnit, Add/Edit/RemoveExternalPackage]
    A3[PlanningHelpFor owner]
  end
  subgraph ApiAdapters
    B[OpenSystemApi.ApplyEdit]
  end
  subgraph Planning
    H[PlanningHelpFinder: build unit's adapter ID → ICodePlanningHelp, or plain help]
    E[PlanEditor.Fold: find item's entry by PlanItemRef, add, update or drop it]
    K[ICodePlanningHelp.KeyFor: planned code key]
    M[OverlayMerge.Build with the folded plan]
  end
  subgraph Editing
    C[OpenSystem.Apply SetPlanEntryChange: takes edit lock]
    C0[OpenSystem.Apply today's change]
  end
  subgraph Systems
    S[SoftwareSystem.SetPlanEntry]
  end
  A1 --> B
  A2 --> B
  B -- no plan open, today's write --> C0
  B -- no plan open, plan-only write --> X0[DomainRuleException: open a plan first]
  B -- plan open --> C --> E
  E -- new code node --> K
  E --> M
  M -- the folded entry is flagged --> X1[DomainRuleException with the flag's reason, nothing changes]
  M -- ok --> S --> P[pending: plans/&lt;id&gt;.json]
  A3 --> H
```

**Folding** (`PlanEditor.Fold`)

| Item's entry now | Edit | Entry after |
|---|---|---|
| none | add | `Added` with its fields |
| none | edit, rename, move | `Changed` with the fields that differ from the actual state |
| none | remove | `Removed` |
| `Added` | edit, rename, move | `Added` with the new fields (stays new) |
| `Added` | remove | dropped, along with entries for items added inside it |
| `Changed` | edit back to the actual state's values | dropped |
| `Changed` | remove | `Removed` |

A rename or move of an existing parent re-keys the entries of items inside it, so they follow it.
