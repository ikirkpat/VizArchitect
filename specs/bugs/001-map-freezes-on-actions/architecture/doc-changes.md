# Architecture doc changes

## New test suite (D3)

```text
/mich-docs-init-test-suite "Performance tests: time VizArchitect.Core's map reads (call targets under a plan, a component's code map) and a plan change followed by the shown level's code map, against a temporary copy of sample_systems/MiRead opened through AddVizArchitectCore, failing over the targets in specs/bugs/001-map-freezes-on-actions/request.md (0.5 s for call targets, 1 s for the rest), marked [Trait(\"Category\", \"Performance\")] and run only in a Release build with -c Release --filter Category=Performance, since the targets are for release builds, in tests/Core/VizArchitect.Core.PerformanceTests"
```

## `docs/architecture/services.md`

**Dev/CI-Only Tooling**, new row:

| Project | Purpose | Source |
|---|---|---|
| VizArchitect.Core.PerformanceTests | Times Core's map reads and plan changes against a copy of `sample_systems/MiRead`, failing over the targets, which are for release builds; run only on demand (`-c Release --filter Category=Performance`); no CI pipeline yet | `tests/Core/VizArchitect.Core.PerformanceTests` |

`service-level-diagram.md` and `external-dependencies.md`: no change. No service, data store or
external system is added or removed.

## `docs/architecture/components/vizarchitect-app-desktop/conventions.md`

**View models**, replace the sentence "Any `IOpenSystem.Changed` ends linking. Each level
subscribes to `IOpenSystem.Changed` and reloads itself." with:

> Any `IOpenSystem.Changed` ends linking. Each level subscribes to `IOpenSystem.Changed`, but
> reloads only while it's shown (`IsShown`, set by `SystemMapViewModel`). A hidden level marks
> itself out of date, keeps the ID changes it missed, and reloads when it's shown again.
> `SystemMapViewModel` calls `Close()` on a level it drops, which stops it listening.

**View models**, new bullet after **Reload on `Changed`**:

> - **Slow reads in the background, through `MapActivity`.** A map action's slow part (a level's
>   reload, working out call targets) runs through the shared `MapActivity`. While it runs, other
>   map actions aren't accepted (pan and zoom still work), and after `MapActivity.BarDelay` the
>   loading bar shows. A level builds its request on the UI thread, calls `IOpenSystem.CodeMapFor`
>   or `LinkTargetsFor` through `Task.Run`, and applies the result back on the UI thread, only if
>   no newer reload started meanwhile. Writes stay on the UI thread. Code generation keeps its own
>   busy overlay (`IsGenerating`).

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

**Views → Windows and dialogs**, `SystemMapView.axaml(.cs)` row: after "the busy overlay while
code is generating (the rest of the view is disabled)," add "the thin loading bar across the top
of the map while a map action runs (`Activity.IsBarShown`),".

**Map drawing**, `MapCanvas` row: add "While the level is busy (`IsBusy`), it ignores everything
but pan and zoom."

**View Models → Main window and map**, rows:

| Class | Purpose |
|---|---|
| `MapActivity` [NEW] | Runs a map action's slow part: `IsBusy` while any runs (other map actions wait), and `IsBarShown` once one has run longer than `BarDelay` (250 ms). Runs the work and waits out the delay through `IBackgroundRunner`. One per open system, held by `SystemMapViewModel` and shared by its levels. |
| `IBackgroundRunner` / `TaskBackgroundRunner` [NEW] | Runs work off the UI thread (`Task.Run`) and waits (`Task.Delay`). Built in `App.axaml.cs` and passed to `MainWindowViewModel`. Tests use an inline fake that runs work at once, or a held one that finishes when told. |
| `SystemMapViewModel` [CHANGED] | Add: "`Activity` (the `MapActivity`); setting `Level` hides the old level and shows the new one; dropping a level calls its `Close()`." |
| `MapLevelViewModel` [CHANGED] | Add: "`IsShown` (reloads an out-of-date level when set), `IsBusy`, `Close()`, and an async reload whose result is dropped if a newer one started." |
| `LinkingViewModel` [CHANGED] | Replace with: "The link being drawn: source box, source point, and the verdicts from `IOpenSystem.LinkTargetsFor`, which arrive after it starts (`TargetsReady`; `VerdictFor` is null until then)." |

## `docs/architecture/modules/VizArchitect.Core.Api.md`

**One method per user action; writes return nothing**, add after the `CodeMapFor` sentence:

> `CodeMapFor`, `LinkTargetsFor` and `Find` are safe to call from any thread: they show the system
> as of the last `Changed`. Everything else is called on the thread that opened the system.

## `docs/architecture/modules/VizArchitect.Core.md`

**Project layout → `ApiAdapters/`**: add "`ReadSnapshot`, the unchanging copy of the state that
`CodeMapFor`, `LinkTargetsFor` and `Find` read (the shown system, the planned view, the build units
marked new, the code location, and a lazy `CodeIndex` and `CodeSpotFinder`), taken on each
`Changed`, so those reads are safe from any thread".

**Project layout → `CodeMaps/`**: replace "`CodeIndex` indexes nodes and links for it;
`OpenSystemApi` keeps one until the next `Changed`." with "`CodeIndex` indexes nodes, links by the
build unit or package at each end, and each node's ancestors, for it; each `ReadSnapshot` keeps
one."

**Project layout → `CodeSpots/`**: replace "keeping one finder until the next `Changed`" with
"each `ReadSnapshot` keeps one finder".

**Project layout → `Planning/`** (the `PlannedSystem` entry): add "It remembers each item's
statuses, since a planned view never changes once built."
