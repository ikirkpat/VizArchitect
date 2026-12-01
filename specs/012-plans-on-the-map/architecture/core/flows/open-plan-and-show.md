# Core flow: open a plan and show the system as planned (request 2, 5, 6)

```mermaid
flowchart LR
  subgraph Api
    A0[IOpenSystem.OpenPlan id]
    A1[Current / CodeMapFor / Find / LinkTargetsFor]
  end
  subgraph ApiAdapters
    B[OpenSystemApi]
    M[SystemMapper / CodeMapMapper / PlanMapper: + PlanStatus]
  end
  subgraph Editing
    C[OpenSystem.OpenPlanId]
    V[OpenSystem.PlannedView: rebuilt on Changed and reload]
  end
  subgraph Planning
    D[OverlayMerge.Build actual, plan]
    D1[SoftwareSystem.Copy]
    D2[apply entries by Rank through SoftwareSystem methods]
    D3[PlannedSystem: shown + statuses + flags]
  end
  subgraph CodeMaps_Finding[CodeMaps / Finding]
    G[CodeMapBuilder on shown system, box and line statuses, roll-ups combine]
    H[ItemFinder on shown system]
  end
  A0 --> B --> C
  C -- no such plan --> X[DomainRuleException]
  A1 --> B --> V
  V -- no plan open --> N[actual state, PlanStatus null]
  V --> D --> D1 --> D2 --> D3
  D3 --> G --> M
  D3 --> H --> M
  D3 --> M
  M --> A1
```

**Statuses** (`PlannedSystem.StatusOf`)

| Entry | Statuses |
|---|---|
| `Added` | `New` (everything inside it too) |
| `Removed` | `Removed` (everything inside it too) |
| `Changed`, ID or name differs | `+ Renamed` |
| `Changed`, parent differs (component, namespace, folder, file, type) | `+ Moved` |
| `Changed`, any other field differs | `+ Modified` |
| holds a changed item at any depth, and isn't new or removed | `+ Modified` |
| none of the above | `Unchanged` |

A rolled-up line is `New` if every changed link in it is new, `Removed` if every changed link in it
is removed, `Modified` if it holds any other change, and `Unchanged` otherwise.
