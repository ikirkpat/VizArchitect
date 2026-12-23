# D3: What is a region's saved position measured from?

## Decision (2026-12-23)

Decided: A. From the surrounding region.

## What this decision is solving

A region's position, rotation and size are saved for each level (request 8.1, 8.2). When an outer
region moves or rotates, the regions nested in it go with it (request 5.2). The saved numbers need
a fixed meaning, since they end up in the system's files, in plans and in the command-line app.

| Today | Where |
|---|---|
| No box position is saved; positions live on screen, per level | `src/Apps/VizArchitect.App.Desktop/Map/BoxPlacements.cs:15` |
| A top box's spot is in map units, from wherever the automatic layout started | `Map/BoxPlacements.cs:38`, `Map/GroupLayout.cs:13` |
| A box inside another keeps its spot as an offset inside it | `Map/NestedBoxLayout.cs:18` |

## What's fixed no matter which option

- The position is the region's **center**, in map units, since that's the point it rotates around.
  A region that grows to fit its contents then stays centered.
- Rotation is in degrees, clockwise. Size is the outline's width and height before it's turned.
- Each of the three is optional: a missing one is worked out by the automatic layout, is zero, or
  fits the contents.
- A region with nothing around it is measured from the map's origin.
- Dragging happens on screen only; one write is made when the pointer is let go.

## The question

> "Should a nested region's saved position be measured from the center of the region around it, or
> from the map's origin?"

## Why it matters

The [Core module doc](../../../../../docs/architecture/modules/VizArchitect.Core.md) says a save
writes only the files its changes touch, and a plan entry holds only what differs. The choice decides
how many regions one drag changes, and so what the change list says was modified.

## Options

| Option | File | Summary |
|---|---|---|
| A. From the surrounding region | [surrounding-center.md](surrounding-center.md) | Offset from the outer region's center, before the outer one's rotation. |
| B. From the map's origin | [map-origin.md](map-origin.md) | Every region has its final place on the level. |

## Recommendation

**A. From the surrounding region.** Moving or turning an onion's outer ring then changes one region,
so the plan lists one modified region and one file is saved. It's also how boxes inside boxes work
today. **B** would be better if agents mostly place regions by exact map spots and rarely nest them.
