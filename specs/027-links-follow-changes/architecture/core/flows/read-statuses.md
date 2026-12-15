# Flow: See the removals and marks (request 3, 8, 9)

Every reader already gets its plan status from `PlannedSystem.StatusOf`, so none of them change.

```mermaid
flowchart LR
  subgraph Apps[Desktop / CLI unchanged]
    D[map boxes and lines: red / yellow, Show Removed, Show Only Diffs, Expand Diffs]
    FL[method flow steps]
    CL[change list: causes only]
    CLI[CLI map, flow, link reads: planStatus; plan status]
  end
  subgraph Api[Core.Api unchanged]
    R[CodeMapFor, MethodFlowFor, links, ChangeTree reads]
  end
  subgraph Mappers[Core ApiAdapters unchanged]
    CM[CodeMapMapper, SystemMapper, FlowMapper, PlanMapper]
  end
  subgraph Planning[Core Planning]
    B[CodeMapBuilder, LineTally, DiffFocus, DiffOpening unchanged]
    T[PlanChangeTree: ChangedPlaces + followed move links unchanged]
    PS[PlannedSystem.StatusOf CHANGED: removed by target / use, marked, ripple-up]
    CF[ChangeFollowers NEW]
  end

  D --> R
  FL --> R
  CL --> R
  CLI --> R
  R --> CM --> B --> PS
  CM --> PS
  R --> T --> PS
  PS --> CF
```

- The change list lists `ChangedPlaces`, which holds entries only, so followers show on the map
  and in flows but never as their own row (request 8).
