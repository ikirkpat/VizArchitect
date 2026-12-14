# System architecture: Fast code item lookup by key

No service or module is added or removed. The change is inside the `VizArchitect.Core` module
(`Systems/`), which runs inside both apps. No Api, DTO, app, file format or port changes.

```mermaid
flowchart LR
  subgraph Apps["Desktop app / CLI"]
    UI[map, plan list, moves, flows, links, comments]
  end
  subgraph Core["VizArchitect.Core"]
    API[OpenSystemApi / ReadSnapshot]
    PL[Planning: PlannedSystem, PlanItemRef, OverlayMerge, PlanChangeTree, PlanItemNames, CodeNodeEntry]
    SYS["Systems: SoftwareSystem.CodeNodeOf / CodeNodesOf [CHANGED]"]
    OWN["owner lookup on SoftwareSystem [NEW]"]
    KEY["BuildUnitCode / ExternalPackage .NodeOf [NEW]"]
  end
  UI --> API --> PL --> SYS
  API --> SYS
  SYS --> OWN --> KEY
```

- The owner lookup on `SoftwareSystem` is thrown away by every write to its components or packages
  (D1). Because those writes all go through two private helpers, none can forget.
- Each build unit's code and each package builds its key lookup the first time it's asked, in a
  thread-safe way (D2), since snapshots are read from background threads.
- When two items share a key (two build units, two packages, or two code items), the first one in
  list order is still found.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How should the system find a build unit or package directly, when its lists keep changing? | [owner-lookup](decisions/owner-lookup/question.md) | Decided: A. Lookup on the system, dropped on change |
| D2 | When should a build unit's or package's key lookup be built? | [when-code-lookup-is-built](decisions/when-code-lookup-is-built/question.md) | Decided: A. Build on first use |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart. (No endpoints change.)
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: none.
