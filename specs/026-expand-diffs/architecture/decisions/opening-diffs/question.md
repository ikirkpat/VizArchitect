## Decision (2026-12-15)

A. Core opens, desktop drops.

# D1: Who works out which boxes Expand Diffs and Expand Diffs From Here open?

## What this decision is solving

Both actions open diff boxes "at every depth", down to members, but only boxes that are shown and
have something shown inside (request 2.1, 2.1.3). Expand Diffs From Here also keeps only boxes
that hold something reached from the starting boxes, following links through any number of
boxes, hidden ones included (5.1, Q5, Q11, Q16).

Today the desktop can't see either part on its own:

| Today | Where |
|---|---|
| A code level asks Core for its boxes with the boxes it has open; Core returns what's inside those only | `src/Core/VizArchitect.Core.Api/CodeMapRequest.cs:28`, `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:122` |
| The component level and a build unit's code level each build that request and reload | `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs:206`, `CodeLevelViewModel.cs:233` |
| Opening a box adds it to the level's open list and reloads | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:2028` |
| Hiding (Hide's list by box key, Show Only Diffs by `DiffMarks`, Show Removed by plan status, each minus what was brought back) is worked out by the level on every reload | `MapLevelViewModel.cs:1280` (`ReplaceBoxes`), `:1691`, `:1701` |
| Hide's list keeps box keys, not references Core understands | `src/Apps/VizArchitect.App.Desktop/ViewModels/HiddenBoxViewModel.cs:9` |
| Lines come back rolled up between shown boxes; the links behind them are only in Core | `src/Core/VizArchitect.Core/CodeMaps/CodeIndex.cs:74`, `Systems/SoftwareSystem.Code.cs:34` |

## What's fixed no matter which option

- **Core traces connections.** Only Core has every link, and the trace must pass through hidden
  and closed boxes (Q11). A new pure class in Core's `CodeMaps/` follows code links node to node
  and build-unit links build unit to build unit (Q16), from the starting boxes and everything
  inside them (Q6).
- **The opened boxes are the level's own open boxes.** Whatever opens goes into the level's open
  list, exactly like opening by hand, so it's kept, copied to new windows, never saved, and
  closed one by one with Collapse (request 3, 6).
- **The map fits the level afterwards** through the existing `MapViewRequest.FitToView`.
- **Hide Everything Else is desktop only.** It adds boxes to Hide's list, which the level owns.
- No new project, service or data store.

## The question

> "Does Core open the diff boxes inside the map read and let the desktop drop the ones it hides, does Core decide everything from the desktop's hiding state, or does the desktop open level by level?"

## Why it matters

The desktop conventions say Core does the map's thinking and levels don't work out what Show Only
Diffs hides, while hiding itself (Hide's list, brought-back boxes) is the level's screen state
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md:498-524`). The Core.Api
doc lets a read carry screen-only flags that change what it returns
(`docs/architecture/modules/VizArchitect.Core.Api.md:94-100`). All three options follow those
rules; they differ in where the "is it shown?" half of the rule lives, and how many reads it takes.

## Options

| Option | File | Summary |
|---|---|---|
| A. Core opens, desktop drops | [core-opens.md](core-opens.md) | `CodeMapRequest.OpenDiffs` asks Core to open every reached diff box with contents, at every depth; Core says which it opened; the desktop keeps those that are shown and show something inside, then reads again if it dropped any. |
| B. Core decides from the desktop's hiding | [core-decides.md](core-decides.md) | A new read takes the level's request plus its whole hiding state (Hide's list as box references, the Diffs settings, brought-back boxes) and returns the boxes to open. |
| C. Desktop opens level by level | [desktop-loops.md](desktop-loops.md) | The desktop opens shown diff boxes, reloads, and repeats until nothing new opens; a new Core read gives the boxes holding something reached, for From Here. |

## Recommendation

**A. Core opens, desktop drops.** Core already builds the map with the same rules a hand-opened
box gets, and the desktop already decides what's hidden; A lets each do its own half, with one
read, plus a second only when the desktop drops something. B puts a second copy of the hiding
rules in Core and needs Hide's list re-keyed as references. C is the smallest Core change but
takes one read per depth (often 5–8) and redraws in between. B would be better if the command-line
app ever needs Expand Diffs too, since Core would then own the whole rule.
