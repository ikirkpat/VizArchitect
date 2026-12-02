# System architecture: map actions without freezing (bug 001)

```mermaid
flowchart LR
  Planner([Planner])
  subgraph Desktop["VizArchitect.App.Desktop (one process)"]
    direction LR
    View["Map canvas + loading bar [CHANGED]"]
    VM["Level view models + MapActivity [NEW]"]
    subgraph CoreMod["VizArchitect.Core (module, in-process)"]
      Api["OpenSystemApi [CHANGED]: reads from ReadSnapshot [NEW]"]
      Rules["SoftwareSystem, CodeIndex, CodeMapBuilder, PlannedSystem [CHANGED]: faster"]
    end
  end
  Disk[(System folder)]
  Cli["VizArchitect.App.Cli (unchanged, gets the Core speed-ups)"]

  Planner --> View --> VM
  VM -- "writes, UI thread" --> Api
  VM -- "slow reads, Task.Run" --> Api
  Api --> Rules
  Api -- "Changed (UI thread)" --> VM
  Api --> Disk
  Cli --> Api
```

Notes:

- **Most of the time comes back from the speed fixes in Core**, not from threads:
  - the call-target check uses a hash set instead of scanning every link for every target;
  - the code map indexes links by owner, remembers ancestor chains and each line end's shown box;
  - the planned view remembers each item's plan status.
- **Only the level on screen reloads after a change** (D2). A hidden level marks itself out of date
  and reloads when it's shown again. Closed levels stop listening.
- **Slow reads run off the UI thread** (D1): `CodeMapFor` and `LinkTargetsFor` are safe from any
  thread, because they read an unchanging `ReadSnapshot` taken on the UI thread at each `Changed`.
  The desktop calls them through `Task.Run`. Writes and `Changed` stay on the UI thread, as today.
- **`MapActivity`** runs every map action's slow part, through an `IBackgroundRunner` port
  (`Task.Run` and `Task.Delay` in the app, a fake in tests). Other map actions aren't accepted while one
  runs: menus, the palette and the canvas's clicks are ignored, but pan and zoom work. After
  250 ms the loading bar shows across the top of the map. A reload result that's older than the
  latest change is thrown away.
- Code generation keeps its own busy overlay (`IsGenerating`), unchanged.
- No Api signature, data store or file format changes. No endpoints, so no API contract.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How do the slow reads run without freezing the window? | [slow-reads-off-ui-thread](decisions/slow-reads-off-ui-thread/question.md) | Decided: A. Thread-safe reads, desktop runs them in the background |
| D2 | How do levels that aren't on screen keep up with changes? | [levels-off-screen](decisions/levels-off-screen/question.md) | Decided: A. Each level listens, and reloads only when shown |
| D3 | How are the time targets checked, now and later? | [timing-check](decisions/timing-check/question.md) | Decided: A. A new performance test suite |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C2: added `Integration` (the "calls" link and the links it's checked against) and `PlannedSystem`
  (a plan change's statuses) to the class diagram.
- C3: no endpoints, so there's nothing to check. `IOpenSystem`'s signatures are unchanged.
- C4: added the `services.md` row for the new performance test project, and the Core.Api note that
  the two reads are thread-safe.
