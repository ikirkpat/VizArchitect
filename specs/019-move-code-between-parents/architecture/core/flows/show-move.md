# Flow: Show the move (request 6)

```mermaid
flowchart LR
  subgraph App[Desktop map / change list, command line]
    Read[CodeMapFor, PlanChanges, Current, code show]
  end
  subgraph Api[ApiAdapters]
    Read --> Mappers[CodeMapMapper, SystemMapper, PlanMapper]
  end
  subgraph Planning[PlannedSystem]
    Mappers --> Status[StatusOf]
    Status --> Item[owner or parent field → Moved]
    Status --> Link[code link with no entry, shown ends ≠ actual ends → Moved]
    Status --> Holders[old owner's and new owner's parents up to the system → Modified]
    Status --> Tagged[tagged link entries → New / Removed]
    Mappers --> Tree[PlanChangeTree: item under its new place, followed links under their new source]
    Mappers --> From[PlanMapper: moved from … names the old owner when it changed]
  end
  Tree --> App
  From --> App
  Status --> App
```
