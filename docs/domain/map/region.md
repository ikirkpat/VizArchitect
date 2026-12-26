# Region

A region is a named part of a [System](system.md)'s architecture, such as a layer, that an architect or
agent adds by hand to show how the parts of the system fit together. It holds nodes (components, build
units, code items, external systems, external packages and package groups) and other regions, and can be
connected to other regions. It's drawn with a dashed outline and its own color as a rectangle, circle,
oval, triangle, hexagon or octagon. It can be solid, or hollow: a band that surrounds another region and
then sizes and moves with it, as the layers of an onion do. It can also be a sub-region, fitted into a
portion of the region around it. Placing a node in a region never changes the component, namespace or
other parent it belongs to. A region lasts until someone removes it.

**Also known as:** "layer" for a region of an onion; "sub-region" for one fitted into the region around
it; `Region` in the code.

**Rules:**
- A region needs an ID that follows the usual ID rules and a name; both are unique among the system's
  regions, the name ignoring capital letters. The description is optional. With no color given, a pastel
  not used on the level is picked.
- Regions are only made by hand. Reading the code never adds or removes one.
- A node is in at most one region. Everything inside it is in the region too, and can't be placed in
  another: that's refused, saying which node to take out first. The open system can't be placed.
- A placement follows its node when the node is renamed or moved, and goes when the node is removed or a
  refresh finds it gone from the code. An external package is placed by name, so every version goes with
  it.
- A region is inside at most one other region, at any depth, and never inside itself. Whatever is inside
  one moves and turns with it.
- A hollow region's middle holds at most one region, on every level. That region isn't inside the hollow
  one: each stays a region of its own, so the two can be connected. They share an edge, so resizing
  either resizes the other. Moving the outer one takes the inner one along; moving the inner one away
  ends it. Regions can't surround each other in a circle, or surround one nested in them.
- A sub-region has no shape of its own. It's a smaller rectangle in a solid rectangle, a slice of any
  other solid shape, or a segment of a hollow region's band. It can't be hollow or turned by itself. It
  takes the space it needs unless it's given a share, and the region around it grows when it doesn't fit.
  Dragged out, it becomes an ordinary region. When one is removed or hidden, the next takes its place.
- Its position, rotation and size are saved for each map level, the same for everyone. A level where it
  hasn't been arranged places it automatically. A sub-region's place and share are saved the same way.
  The positions of the nodes inside aren't saved.
- It's drawn on each level that shows a node placed in it, a region nested in it, or another layer of its
  onion, with its nodes inside it instead of in their parent boxes. A window with its
  [Architectural Shape View](../workspace/architectural-shape-view.md) off draws none.
- Two regions can be linked by hand with "depends on", which can't make a loop, and "results in calls
  to", which can: at most one of each each way, and none if one is inside the other. Links to nodes in a
  collapsed region are drawn to the region as "depends on", but never saved as one.
- When a move would drop a placement, a connection or a surrounding, the desktop app asks first; the
  command-line app doesn't ask, and says what was dropped.
- Removing a region removes the regions nested in it and all their connections, after asking in the
  desktop app. Their nodes stay, in the region around it if there is one.
- Only the app holding the [Edit Lock](../storage/edit-lock.md) can change regions. It's unsaved work until
  File → Save in the desktop app; the command-line app saves straight away.
- A plan can add, change, arrange or remove one, and place nodes in it. While the plan is open it keeps
  its own background and dashed outline, and the outline takes the plan's color.

**Watch out:** a region isn't a [Component](component.md) or a [Package Group](package-group.md). It says
nothing about where code lives or what is deployed. And a region *inside* another is part of it, while one
in a hollow region's *middle* isn't.

**In code:**

- **Domain** — `Region` (`src/Core/VizArchitect.Core/Systems/Region.cs`), its arrangement on a level
  `RegionArrangement` (`src/Core/VizArchitect.Core/Systems/RegionArrangement.cs`), and its shapes and
  color `RegionShape` and `RegionColor` (`src/Core/VizArchitect.Domain.Common/`). Its rules are in
  `SoftwareSystem.Regions.cs` and the `SoftwareSystem.Region*.cs` files beside it
  (`src/Core/VizArchitect.Core/Systems/`). Plans record it with `RegionEntry` and `RegionPlacementEntry`
  (`src/Core/VizArchitect.Core/Planning/Entries/`). `CodeMapBuilder`
  (`src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.Regions.cs`) puts it on the map.
- **Data** — one `regions/<id>.json` file per region in the system folder (`RegionFileDocument`,
  `src/Core/VizArchitect.Core/Storage/RegionFileDocument.cs`), with its placements, arrangements and
  the connections that start at it.
- **UI** — a "«region»" area on the map (`src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Regions.cs`),
  laid out by `RegionLayout` (`src/Apps/VizArchitect.App.Desktop/Map/RegionLayout.cs`), with its menu
  items in `RegionMenu` (`src/Apps/VizArchitect.App.Desktop/ViewModels/RegionMenu.cs`).
- **API** — `RegionDto` (`src/Core/VizArchitect.Core.Api/RegionDto.cs`); the command-line app's `region`
  commands (`RegionCommands`, `src/Apps/VizArchitect.App.Cli/Commands/RegionCommands.cs`).

**Related:**

- **belongs to** [System](system.md)
- **is part of** [Actual State](actual-state.md) — when made outside a plan
- **is kept in** [System Folder](../storage/system-folder.md) — with the nodes placed in it and its
  connections
- **has many** Region — the ones nested in it
- **surrounds** Region — at most one, when it's hollow
- **holds** [Component](component.md), [Build Unit](build-unit.md), [External System](external-system.md),
  [External Package](external-package.md), [Package Group](package-group.md),
  [Namespace](code/namespace.md), [Code Folder](code/code-folder.md), [Code File](code/code-file.md),
  [Type](code/type.md) and [Member](code/member.md) — any number, each in at most one region
- **has many** [Source Integration Point](../integration/source-integration-point.md) — dependent region
  and calling region, automatically
- **has many** [Target Integration Point](../integration/target-integration-point.md) — needed region and
  called region, automatically
- **is the source of** [Integration](../integration/integration.md)
- **is the target of** [Integration](../integration/integration.md)
- **is shown by** [Architectural Shape View](../workspace/architectural-shape-view.md)
- **is shown in** [Map Tab](../workspace/map-tab.md) — when it's opened
- **is part of** [Plan](../planning/plan.md) — when added in a plan
- **is changed by** [Plan Change](../planning/plan-change.md)

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md),
[Request 033 architecture](../../../specs/033-architectural-shape-regions/architecture/),
`src/Core/VizArchitect.Core/Systems/`, `src/Core/VizArchitect.Core/CodeMaps/`,
`src/Core/VizArchitect.Core/Planning/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Domain.Common/`, `src/Core/VizArchitect.Core.Api/`,
`src/Apps/VizArchitect.App.Desktop/Map/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`,
`src/Apps/VizArchitect.App.Cli/Commands/RegionCommands.cs`
