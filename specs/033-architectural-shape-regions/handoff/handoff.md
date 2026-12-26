# Handoff: 033, regions (written 2026-12-25)

Work stopped because the user asked for a stopping point. **Next task: T327** in [tasks.md](../tasks.md).
Delete this folder when 033 is finished.

## Where things stand

- `/mich-implement specs/033-architectural-shape-regions` is under way in planned mode. T001–T326 are done.
  41 tasks are open.
- The code is committed on `worktree-033-architecture` (27ae590), **not pushed**. Later work isn't committed
  until the user asks.
- After the last code change these passed: Core 1423, Core integration 199, Desktop 1274, UI 381, Cli 292.
- Not run this session: the desktop integration, CodePort and performance tests.
- Nobody has looked at regions in the real app. Tests cover their behavior only. That's T366, but an
  earlier look would be cheaper.

What works: on the desktop, regions are drawn, dragged, resized, turned, nested, put in a hollow middle,
divided, shared equally, connected, closed, opened as a level, edited and removed. The `region` command
does the same work. With a plan open, every region change goes into the plan. The desktop lists it, jumps to
it, colors it and reverts it, and the palette has a Region entry.

What doesn't yet:

- **Plans on the command line** (T327–T330, the rest of A13): no `region revert`, no `node-in-region:<box>`
  item, no text for regions in the plan's change tree, no plan status in `RegionOutput`.
- **Reset Layout** leaves regions alone (A14, T331–T337).
- **A placed node that's renamed, moved or removed** leaves its placement behind (A15, T338–T346).
- **Find, hide and comments** don't know regions (A16, T347–T361).
- Docs, leftovers, the look by hand, and the full and performance suites (T362–T367).

## How to pick up

1. The user runs, or asks for, `/mich-implement specs/033-architectural-shape-regions`. Its tracker state
   belongs to a session, so a new session starts its own. The old one is paused, waiting for the user.
2. For T327–T330, `RegionDto.PlanStatus` and `PlanItemRef.ForRegionPlacement(CodeBoxRef)` are already there,
   and Core's `RevertPlanItem` already takes both regions and placements.

## What the user asked for

- Work in this folder on `worktree-033-architecture`. No worktree.
- The look, after two rounds (Q39–Q42 in [request.md](../request.md)): solid rectangles are divided left to
  right, with a new line after every three. Other solid shapes are sliced from the center. Hollow bands use
  segments. Solid regions pack tightly until turned. Share Equally grows the region so the parts are truly
  equal. Fills are only a hint of the color (about 12%).
- Reordering sub-regions isn't a difference in a plan (D7).
- Make slow commands finish sooner, but still run every check: run separate suites at the same time.

## Things that aren't obvious from the code

Plans:

- **How a write gets into a plan**: `ApplyToRegions` in `OpenSystemApi.Regions.cs` makes the change on a copy
  of the planned system, and `RegionPlanEdits` compares the two. A new region write only has to go through
  it. `ResetRegions` (T336) should too.
- **Entries name regions, nodes and levels as the real system does**, not as the plan renames them.
  `PlanEntry.WithItemsNamed` translates. A15's renames should be checked with a plan open as well.
- **Some fields aren't a change**: `PlanFields.NotChangePrefixes` lists them (a sub-region's place, and
  `home`). An entry with only those is saved but not listed or colored.
- **Reverting one region of a middle** puts both regions back (`PlanEditor.Regions.cs`).
- **A placed node doesn't say what kind of code item it is**, so `PlanItemRef.PlacedItem` calls it a type.

Maps and menus:

- **A region has its own menu path** in `MapLevelViewModel.BoxMenuItems`. It doesn't go through
  `commentMenu` yet, so A16's comment item must be added there.
- **`MapMenuItems` is one kept list.** Return a new list each time and the open menu is rebuilt, which
  broke UI tests.
- **`RegionLevelViewModel` extends `CodeLevelViewModel`**, not `MapLevelViewModel` as the design says.
  `OnionLayout.ShownSizes` wasn't needed. Fix both in the doc changes (T362), and see T353, which names it.
- In UI tests, two clicks on a region close together count as a double-click, which opens it.

Storage: the save format is version 12. `SavedRegionException` is a kind of `DomainRuleException`, so tests
need `Assert.ThrowsAny`.

## Known limits and gaps

- On a region's own level, its sub-regions are plain rectangles, and dragging them isn't saved.
- If a plan gives an opened region a new ID, its tab moves up a level. Core doesn't report ID changes made
  by a plan, for any kind of item.
- Build units and external systems can't be linked by hand on a region's level.
- No test yet for: a line that ends at a whole component or a closed package group on a region's level
  (`HolderOf`), a closed region on the World level, a code item's name and kind in the plan's list when it's
  placed in a region, or picking a package that was taken out of its region (I expect the last one to go to
  the System level and select nothing).
- `docs/architecture/modules/VizArchitect.Core.md` and `docs/domain/map/package-group.md` still say
  `GroupHome`. It's `MapLevelKey` now. Fix them in Polish.

## Tools kept here

- [quick.sh](quick.sh) builds, then runs only the suites you name, at once: `quick.sh core coreit desk ui cli`
  takes about 20 seconds. It doesn't say why a test failed; for that, run
  `dotnet test <project> --no-build --filter 'FullyQualifiedName~Name'`.
- [suite.sh](suite.sh) builds, then runs every test project but the performance one at once, in about a
  minute. It prints failures and where the logs are.
- [look/](look/) draws the sample region shapes to pictures, for checking the look by eye. To use it, copy
  both files to a temp folder, drop `.txt`, and fix the paths in them.
