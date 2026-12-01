# Core flow: list a plan's changes (request 4)

```mermaid
flowchart LR
  subgraph Api
    A[IOpenSystem.PlanChanges]
  end
  subgraph ApiAdapters
    B[OpenSystemApi] --> M[PlanMapper → PlanChangeDto tree]
  end
  subgraph Planning
    C[PlannedSystem.ChangeTree]
    C1[walk shown system: system → components → build units → namespaces or folders → types]
    C2[keep items whose status isn't Unchanged]
    C3[members: never their own node]
    C4[removed box: its contents aren't children]
    C5[lines, external systems, packages: under the level they're drawn on]
  end
  A --> B --> C --> C1 --> C2 --> C3 --> C4 --> C5 --> M --> A
  B -- no plan open --> E[empty list]
```

- `What` says what changed for renames and moves ("renamed from OrderService", "moved from
  Orders.Domain"), and lists every change kind when there are several.
- `Level` and `Box` tell a front end where to jump: for a box, the level that holds it; for a line,
  the level of its source item, with the source as `Box` (request 4.5).
