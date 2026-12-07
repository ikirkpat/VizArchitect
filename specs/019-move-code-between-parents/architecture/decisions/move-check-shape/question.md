# D3: When, and for which targets, does the move check run off the UI thread?

## Decision (2026-12-07)

Decided: A. All targets on Cut.

## What this decision is solving

The planner wants as much checking as possible on background threads. The desktop needs a move's
verdict in three places: to gray out Paste when a box menu opens, to explain Ctrl+V, and to ask
about unused links before pasting. Each verdict checks kind, same name, inside itself and the
build-unit loop, and works out the links the move adds and leaves unused.

| Today | Where |
|---|---|
| Reads that do the map's thinking (`CodeMapFor`, `LinkTargetsFor`, `Find`, `MethodFlowFor`) read a `ReadSnapshot`, taken on each `Changed`, and are safe from any thread | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:46`, `ReadSnapshot.cs:49` |
| The snapshot holds the plan's shown system, which never changes once built | `src/Core/VizArchitect.Core/ApiAdapters/ReadSnapshot.cs:51-52` |
| `LinkTargetsFor` gives a verdict for every possible target at once, when linking starts; the desktop runs it in the background and keeps the verdicts in a `LinkingViewModel` | `OpenSystemApi.cs:188`, `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:1574`, `LinkingViewModel.cs:10` |
| `MapActivity.RunInBackground` runs a read off the UI thread with the map busy | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapActivity.cs:69` |

## Fixed whatever is picked

- The check runs on a copy of the snapshot's shown system (`Copy`), applying the move with the same
  `SoftwareSystem.MovePlannedCodeNode` the plan merge uses. So it's safe from any thread, and the
  rules exist once.
- The write (`MoveCodeNode`) is still the final word: if something changed since the snapshot, its
  own merge refuses the move with Core's reason.
- The command line has no UI thread to free; it calls the same reads in its one run.

## The question

> "Does the desktop ask for one target's verdict each time it needs one (a box menu opening,
> Ctrl+V), or every target's verdict at once when an item is cut, like linking does?"

## Why it matters

The Core.Api module doc lets map-thinking reads run on any thread from the snapshot, and the
desktop conventions keep verdicts a level shows in its view model (as `LinkingViewModel` does).
Both options follow them. They differ in when the work happens and how the menu behaves while it
does.

## Options

| Option | File | Summary |
|---|---|---|
| A. All targets on Cut | [all-targets-on-cut.md](all-targets-on-cut.md) | `CodeMoveTargetsFor(node)` gives a verdict for every code box and owner top, in one background run when the item is cut; the menu and Ctrl+V read them at once. `CodeMoveCheckFor(node, target)` gives the chosen target's links, in the background, on Paste. |
| B. One target on demand | [one-target-on-demand.md](one-target-on-demand.md) | Only `CodeMoveCheckFor(node, target)`, run in the background each time a box menu opens or Ctrl+V is pressed; Paste shows as checking until it answers. |

## Recommendation

**A.** It does the checking once, in the background, as soon as the planner cuts, so opening a
menu or pressing Ctrl+V never waits; it's the same pattern linking uses. It works out the
build-unit dependencies once and tests each owner against them, so it doesn't cost one merge per
target. B would be better if systems were so big that checking every target up front took too
long, or if a cut item were usually pasted on a level that isn't open yet.
