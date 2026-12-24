# Handoff: 033, regions (written 2026-12-23)

Work stopped because the computer was turned off for the night. **Next task: T088** in
[tasks.md](../tasks.md). Delete this folder when 033 is finished.

## Where things stand

- `/mich-implement specs/033-architectural-shape-regions` is under way in planned mode. T001–T087 are
  done (with T039a–h and T080a). 281 tasks are open.
- Everything so far is committed and pushed on `worktree-033-architecture`. Later work isn't committed until
  the user asks.
- The full suite passed after the last code change: Core 1290, Core integration 196, Desktop 1174,
  Desktop integration 2, UI 348, Cli 257, CodePort.Net 55, TypeScript 50. The performance tests weren't
  run. The release tests don't run in a normal suite run.

What works: Core adds, saves and loads regions, and suggests an unused pastel. On the desktop, right-click
empty space, **Add Region…**, and the region is stored at that spot.

What doesn't yet:

- **The map doesn't draw regions.** Adding one only shows a toast until A3 (T094–T125).
- There's no `region` command (T088–T093).
- `AddRegion` refuses while a plan is open, until A13.
- `surroundedById` is accepted and ignored, until A8 (T219, T220).
- Add Region inside a drawn region is T117a.
- Nobody has looked at the new region dialog on screen. Tests cover its behavior only.

## How to pick up

1. The user runs, or asks for, `/mich-implement specs/033-architectural-shape-regions`. Its tracker state
   belongs to a session, so a new session starts its own. The old one is paused, waiting for the user.
2. Before the command line work, read `docs/architecture/components/vizarchitect-app-cli/` and the
   command line's files in [architecture/](../architecture/system-architecture.md). They weren't read yet.

## What the user asked for

- Work in this folder on `worktree-033-architecture`. No worktree.
- The look, after two rounds (Q39–Q42 in [request.md](../request.md)): solid rectangles are divided left to
  right, with a new line after every three. Other solid shapes are sliced from the center. Hollow bands use
  segments. Solid regions pack tightly until turned. Share Equally grows the region so the parts are truly
  equal. Fills are only a hint of the color (the sample used 12%).
- Reordering sub-regions isn't a difference in a plan (D7).
- Make slow commands finish sooner, but still run every check: run separate suites at the same time.

## Things that aren't obvious from the code

- **Color on a level**: `RegionColorFor` counts regions whose home is the level or that are arranged on it.
  A3's `RegionPlacer.ShownOn` may be a better answer.
- **Sub-region order** in `RegionPlacementOnLevelDto` is always null for now. `RegionMapper` should fill it
  from `RegionDivision.OrderOn` (T102).
- **`MapMenuItems` is one kept list.** Return a new list each time and the open menu is rebuilt, which
  broke three UI tests. A new menu command must also be told when the map stops being busy: see where
  `AddRegionCommand` is notified in `MapLevelViewModel.cs`.
- **`SavedRegionException` is a kind of `DomainRuleException`**, so tests need `Assert.ThrowsAny`.
- **The save format is now version 12.**
- **Still to come**: region connections are saved in T139, and `RePointRegions` is T345.
- **Old name in docs**: `GroupHome` is now `MapLevelKey`, but `docs/architecture/modules/VizArchitect.Core.md`
  and `docs/domain/map/package-group.md` still use the old name. Fix them in Polish.

## Tools kept here

- [suite.sh](suite.sh) builds, then runs every test project at once, in about a minute. It prints failures
  and where the logs are.
- [look/](look/) draws the sample region shapes to pictures, for checking the look by eye. To use it, copy
  both files to a temp folder, drop `.txt`, and fix the paths in them.
