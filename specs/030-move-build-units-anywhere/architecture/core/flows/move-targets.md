# Flow: Verdict per component for a drag (request 5.5, 5.6)

```mermaid
flowchart LR
  Desktop([Desktop, background thread]) --> API[IOpenSystem.BuildUnitMoveTargetsFor list]
  subgraph Adapter[ApiAdapters: OpenSystemApi]
    API --> Snap[snapshot.Shown: planned view when a plan is open]
    Snap --> Each[for each component]
  end
  subgraph Domain[Systems: SoftwareSystem]
    Each --> Needed[MovesNeeded list, component]
    Needed --> Check[MoveRefusalFor needed, component]
  end
  Check --> Dto[BuildUnitMoveTargetsDto RefusedReasons]
  Dto --> Desktop
```

Nothing changes; it reads the snapshot of the last `Changed`, so it's safe off the UI thread.
