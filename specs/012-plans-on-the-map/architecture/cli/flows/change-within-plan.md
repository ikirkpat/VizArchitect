# CLI flow: change things within a plan (request 3.3)

```mermaid
flowchart LR
  Agent([Agent]) --> A
  subgraph Commands
    A1[component / build-unit / external-system / link add, edit, remove]
    A2[build-unit move, code add/edit/move/remove, package add/edit/remove]
    A3[code kinds owner]
  end
  subgraph Running
    P[ScopeText: owner, node, link ends]
    R[SystemFolderRunner.Change under the plan]
    Q[SystemFolderRunner.Read]
  end
  subgraph Api
    W1[today's writes → plan entries]
    W2[MoveBuildUnit, AddCodeNode, EditCodeNode, MoveCodeNode, RemoveCodeNode, Add/Edit/RemoveExternalPackage]
    H[PlanningHelpFor owner]
  end
  A[agent] --> A1 & A2 & A3
  A1 --> P --> R --> W1
  A2 --> P
  R --> W2
  A3 --> Q --> H
  W2 -- no plan --> X[rule failure: open a plan first]
  W1 & W2 -- refused --> Y[rule failure with Core's reason]
  W1 & W2 --> O[Save → answer with planStatus, planId]
```
