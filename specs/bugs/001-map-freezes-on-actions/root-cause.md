- **Verdict**: valid
- **Severity**: high — the call-start freeze (about 45 seconds in a Debug build, 12 seconds in Release) makes drawing a call between code items under a plan nearly unusable on a real-sized system. The 1–3 second freezes hit every change and some scope-ins. No data is at risk. It grows with system size, so it gets worse as systems grow.

# Root Cause

## Found

Yes

## Summary

There are three causes, all proven by measurement on `sample_systems/MiRead`, which has 14,615 code items and 33,750 links.

1. **The call-start freeze.** Under a plan, starting a call from a method gives a verdict for every type and member in the system: 12,220 of them. For each one, it checks whether that call already exists by reading through all 33,750 links. That is about 412 million comparisons, each of which makes two throwaway copies of a link. It takes 11–12 s in Release and about 45 s in Debug. Without that list check, the same verdicts take 1–2 ms.
2. **The 1–3 second freezes.** The map keeps every level opened in the session (the world and system levels, every component level, every code level). Every one of them reloads on every change, whether or not it's on screen. Closed code levels never stop listening, so they keep reloading too. The component level's reload builds its code view from scratch: it rolls up every code link touching the component's build units. That takes about 0.4 s in Release and 1.8 s in Debug for MiRead's Core component, with or without a change, because nothing is cached. So a change made while looking at a class still pays for the Core component level behind it, plus about 55 ms (Debug) for each code level opened earlier. Scoping into the Core component pays that same 1.8 s.
3. **No busy sign.** All of this runs straight on the UI thread, inside the click or change handler, with no `await`. The window can't redraw until the work ends. So no loading sign could show, and none exists for these actions. The only busy state the map has is the one shown while code is being generated.

## Detailed Explanation

### Measurements

All taken on a copy of `sample_systems/MiRead` with an empty plan `perf` open. The class scoped into is `SisService`, and the call starts from its constructor's "reference" source point.

| What | Release | Debug |
|---|---|---|
| Opening the system | 1.3–1.6 s | 5.2 s (9.6 s through the desktop app) |
| Opening the plan (building the planned view) | 2 ms | 93 ms (desktop) |
| **Call targets for one method, under the plan** | **11.6–12.8 s** | **45.5 s** (44.3 s through the desktop app) |
| Same call targets, without a plan (CLI `link targets --no-plan`) | under 0.1 s (1.4 s including CLI startup) | — |
| Verdicts with the full link list passed in | 10,981 ms | 47,902 ms |
| Verdicts with an empty link list | 1 ms | 2 ms |
| The same number of "already linked?" lookups using a hash set | 21–24 ms | — |
| Code view of the Core component level (each call, nothing cached) | 378–595 ms | 1,755–1,833 ms |
| Code view of a class level / a build unit level | 6–34 ms / 55 ms | about 20 ms |
| A plan change, desktop app, 4 levels opened (system, Core, build unit, class) | — | 1,983–2,039 ms |
| A plan change, desktop app, about 13 levels opened | — | 2,531–2,542 ms |
| Scope into the Core component (desktop app) | — | 1,870 ms |
| Scope into a build unit / folder / class (desktop app) | — | 18–165 ms |

The desktop app most likely runs as a Debug build. Its timings match the reporter's "over 30 seconds" for the call and "about 1–3 seconds" for other actions.

### 1. Call-start freeze

- Clicking a source point on a box calls `StartLinking` synchronously from the pointer handler (`MapCanvas.Links.cs:216`). That calls `IOpenSystem.LinkTargetsFor` (`MapLevelViewModel.cs:257`).
- For a code end under a plan, Core answers with `PlannedCodeLinkTargetsFor` on the planned view (`OpenSystemApi.cs:154–156`).
- `PlannedCodeLinkTargetsFor` (`SoftwareSystem.Planning.cs:217–231`) does three things:
  - copies `AllLinks()` into a list once (33,750 links);
  - loops over `CodeEnds()`: every type and member of every build unit and package, 12,220 for MiRead;
  - calls `PlannedCodeVerdictFor` for each one.
- `PlannedCodeVerdictFor` (`SoftwareSystem.Planning.cs:262–280`) builds the would-be link. It then runs `links.Any(existing => existing.IsSameLinkAs(link))` over the whole list.
- `IsSameLinkAs` (`Integration.cs:30–33`) compares `this with { IsFromCode = false } == other with { IsFromCode = false }`. That makes two new record copies on every comparison.
- So the work is 12,220 × 33,750 ≈ 412 million comparisons and about 824 million short-lived copies.

A profile (`dotnet-trace`, Release) puts the main thread's time in `PlannedCodeLinkTargetsFor` → `PlannedCodeVerdictFor`, with `Any`, `Integration.Equals`, `LinkEnd.Equals` and `Integration.<Clone>$` under it. Calling `PlannedCodeVerdictFor` by reflection for the same 12,220 targets takes 10,981 ms with the real link list and 1 ms with an empty one. That isolates the cost to the full scan.

Nothing after the Core call costs much. The desktop's 44.3 s for `StartLinking` matches the 45.5 s for the Core call alone in Debug.

### 2. One-to-three-second freezes

- `SystemMapViewModel` keeps every level it creates:
  - component levels in `componentLevels` (`SystemMapViewModel.cs:129–135`);
  - code levels in `codeLevels` (`SystemMapViewModel.cs:150–158`).
- Each level subscribes to `IOpenSystem.Changed` in its constructor (`MapLevelViewModel.cs:48`) and never unsubscribes. No `Changed -=` exists in any level. Closing a code level (`CloseCodeLevel`, `SystemMapViewModel.cs:574`) and a grouping change (`SystemMapViewModel.cs:458–462`) only unhook `PropertyChanged`. So a closed level keeps reloading.
- On every change, each level's `OnOpenSystemChanged` (`MapLevelViewModel.cs:1001–1007`) runs `Reload`, whether or not it's on screen.
- `ComponentLevelViewModel.Reload` (`ComponentLevelViewModel.cs:169–189`) asks Core for `CodeMapFor(CodeScopeRef.ForComponent(...))` each time.
- In Core, `OpenSystemApi.CodeMapFor` (`OpenSystemApi.cs:82–92`) reuses the code index but rebuilds the map from scratch every call. A profile of repeated Core component maps puts about 99% of the build in `CodeMapBuilder.AddLines` (`CodeMapBuilder.cs:523–554`). It walks every link touching the component's owners (`CodeIndex.LinksTouching`, a linear filter over all links). For each end it finds the deepest shown box (`DeepestShownBoxOf`, `CodeMapBuilder.cs:772–792`, which walks the ancestor chain). It also looks up each line's plan status (`PlannedSystem.StatusOf` through `LineTally`).
  - About 72% of the build is the shown-box search.
  - About 25% is the plan-status lookups.
- The other levels are cheap (6–55 ms each), but they add up. Opening about 9 more code levels added about 500 ms to each change in Debug.
- Scoping into the Core component builds the same 1.8 s code view once. Scoping into a build unit, folder or class takes 18–165 ms, so those scope-ins and expands are short. Expanding inside the Core component level rebuilds its code view, so it pays the 1.8 s.

### 3. No busy sign

- `StartLinking`, `Reload` and the change handlers are plain synchronous methods called on the UI thread. None awaits anything.
- The only busy state on the map is `IsGenerating`, set by `RunGeneration` (`SystemMapViewModel.cs:196–213`) for code generation and refresh. Map actions never set it.
- So the window can't repaint during the work, and nothing tells the user it's busy.

## Suspected Code Paths

- `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs:217` — `PlannedCodeLinkTargetsFor` gives a verdict for every type and member in the system, under a plan.
- `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs:262` — `PlannedCodeVerdictFor` scans the full link list for each target (`links.Any(...IsSameLinkAs...)`).
- `src/Core/VizArchitect.Core/Systems/Integration.cs:30` — `IsSameLinkAs` makes two record copies on every comparison.
- `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs:283` — `CodeEnds` enumerates every type and member of every owner.
- `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:151` — `LinkTargetsFor` routes code ends under a plan to the planned path.
- `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:82` — `CodeMapFor` rebuilds the whole map on every call. Only the index is cached, and it's dropped on every change (`OpenSystemApi.cs:610–616`).
- `src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs:523` — `AddLines` walks every link touching the scope's owners. This is the bulk of the component level's cost.
- `src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs:772` — `DeepestShownBoxOf` walks the ancestor chain for each line end.
- `src/Core/VizArchitect.Core/CodeMaps/CodeIndex.cs:54` — `LinksTouching` is a linear filter over all links.
- `src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs:60` and `src/Core/VizArchitect.Core/CodeMaps/LineTally.cs:96` — the plan status of each line, through `PlannedSystem.StatusOf` (`src/Core/VizArchitect.Core/Planning/PlannedSystem.cs:116`).
- `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs:216` — the click on a source point calls `StartLinking` synchronously.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:250` — `StartLinking` calls Core on the UI thread.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:48` and `:1001` — every level subscribes to changes, never unsubscribes, and reloads on each change.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:127` and `:144` — every component and code level opened is kept.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:574` — closing a code level doesn't stop it listening for changes.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs:169` — the component level asks Core for the full component code view on every reload.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:196` — `RunGeneration`, the only busy state the map has, used only for code generation.

## Root Cause Checklist

- [x] It's a cause, not a symptom: it explains *why* the bug happens, not just *what* happens
- [x] It's backed by evidence: a code path, log line, stack trace, screenshot, or failing test
- [x] It explains every symptom in `symptoms.md` (the Actual Behavior, and why it differs from the Expected Behavior)
- [x] It fits the Reproduction Steps in `symptoms.md`

## Investigation

### Attempt 1 — 2026-12-02

**Setup.** Worked on a copy of `sample_systems/MiRead` in the session scratchpad, with an empty plan `perf` started through the CLI. The sample itself was not changed.

**CLI timing.** `link targets` from `SisService`'s constructor, "reference" point:
- with the plan: 13.5 s, with 12,220 verdicts;
- with `--no-plan`: 1.4 s, all of it CLI startup and load, with no verdicts.

**Timing harness.** A throwaway console harness, kept in the scratchpad only at `/tmp/claude-1000/-home-lydian-Projects-OAISD-VizArchitect/9d107a1a-4e99-4c60-9f76-50dea4135c1f/scratchpad/harness/`. It references Core and reaches the planned view by reflection. It timed:
- `PlannedCodeLinkTargetsFor` in Release and Debug;
- the verdict function with the full link list and with an empty one;
- the same number of lookups using a hash set;
- `Current`, `OverlayMerge.Build`, and `CodeMapFor` for class, build unit and component scopes.

**Profiling.** Used `dotnet-trace`, installed to the scratchpad, on the call-target path and on repeated component code maps.

**Desktop timing.** A throwaway headless UI test drove the real desktop view models against MiRead with real Core: open, open plan, scope into Core, its build unit and `SisService`, plan changes with 4 and about 13 levels opened, then `StartLinking`. It was deleted from the repo afterwards. A copy is at `/tmp/claude-1000/-home-lydian-Projects-OAISD-VizArchitect/9d107a1a-4e99-4c60-9f76-50dea4135c1f/scratchpad/ZzThrowawayPerfTests.cs`.

**Ruled out as significant:**
- building the planned view (0–93 ms);
- reading the system (`Current`, 0–6 ms);
- code views of class, folder and build unit levels (6–165 ms);
- the desktop's work after the Core call on call-start.

**Not tested:**
- Real on-screen rendering. Headless runs don't draw with the GPU, so drawing time on a real screen isn't measured. The headless timings already account for the reported freezes.
- Whether the reporter's app runs as a Debug build. Inferred from the timings matching.

**Note.** The reporter's suggestion of async and parallel work inside each action, from Reporter Notes, is unverified. The measurements show the call-start time is almost all wasted repeated work: a hash lookup does the same check in about 20 ms. So fixing the work itself, not running it in parallel, is what removes most of the 45 s. Moving the remaining work off the UI thread is what lets a loading bar show.
