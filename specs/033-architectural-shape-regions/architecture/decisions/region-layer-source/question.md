# D1: How does a map level get its regions?

## Decision (2026-12-23)

Decided: A. In the code map.

Asked first what "merge the two" means in option B: the app would move boxes into regions and
re-point lines itself. Picked A after that.

## What this decision is solving

A region shows on every level that shows a node placed in it, from the world view down to code, and
its nodes are drawn inside it instead of in their parent box (request 2.1, 2.2). Someone has to work
out, for each level, which regions show, which boxes move into them, and where lines end when a
region is collapsed. The command-line app's `map show` needs the same answer (request 15.1).

| Today | Where |
|---|---|
| Core works out a level's boxes and lines for a scope: the system, a component, or a box | `src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs:16`, `CodeMaps/CodeScope.cs:9` |
| Core already wraps packages in package group boxes and ends lines at closed ones | `CodeMaps/CodeMapBuilder.cs:382`, `:475` |
| The System level takes only lines and plan marks from the code map; its boxes come from `Current.Components` | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemLevelViewModel.cs:122` |
| The world level has no code map at all; its boxes and lines come from `Current` | `ViewModels/WorldLevelViewModel.cs:139`, `:301` |
| `map show` prints what `CodeMapFor` returns | `src/Apps/VizArchitect.App.Cli/Commands/MapCommands.cs:92` |

## What's fixed no matter which option

- Core does the work, not the apps. The desktop conventions say levels don't work out roll-ups or
  which nodes show, and both apps need the same answer.
- Regions are ordinary map boxes with a dashed look, so selecting, hiding and commenting reuse
  what's there.
- An opened region is a new level class, `RegionLevelViewModel` ("a new level is a new class").
- With the Architectural Shape View off, every level's answer is exactly today's.

## The question

> "Should regions be part of the code map Core already builds for a level, or a separate read that
> each level lays over its boxes?"

## Why it matters

[Core.Api](../../../../../docs/architecture/modules/VizArchitect.Core.Api.md) says `CodeMapFor` "does
the map's thinking: the app passes what's shown and expanded, and draws what comes back". Both
options keep the thinking in Core. They differ in whether moving a node into its region, and
re-ending its lines, happens once in the builder or again in each level.

## Options

| Option | File | Summary |
|---|---|---|
| A. In the code map | [in-code-map.md](in-code-map.md) | `CodeMapFor` gets `ShowsRegions` and two more scopes, the world and a region. The builder nests boxes in regions and ends lines at closed ones. |
| B. Separate region map | [separate-region-map.md](separate-region-map.md) | New read `RegionMapFor` gives the regions and the keys of the boxes in each. Every level merges it with its own boxes and lines. |

## Recommendation

**A. In the code map.** The builder already does this job for package groups, so one place moves
boxes and re-ends lines, and `map show` gets regions with little extra work. The cost is that the
world level has to start drawing from a code map. **B** would be better if regions were only
decoration around boxes and never changed where a line ends.
