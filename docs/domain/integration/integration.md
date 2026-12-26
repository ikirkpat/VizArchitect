# Integration

An integration is a link the user makes by hand from a source integration point on one item (the
source) to a target integration point on another (the target), following a pattern that pairs the
two points: between two build units on a component's level, between two systems (the open
system or external systems) in the world view, or between two [Regions](../map/region.md). "A package reference from Web to Domain" means Web
uses Domain, the way an app has a library installed in it. A "calls out to" link means the source
system calls the target system. The user makes one on a component's level by dragging or clicking from a
[Source Integration Point](source-integration-point.md)'s icon beside a build unit to another build
unit, or to empty space, which adds a new build unit first. It's shown as a line with an arrowhead
from the source box to the target box, labeled with its pattern's name. Made outside a plan, it's
part of the system's [Actual State](../map/actual-state.md). Links can also be found in the code,
not made by hand: "calls", "inherits" and "implements" links between types and members, in the same
build unit, another build unit of the system, or an external package, and "source reference" links
between build units whose projects refer to each other. When a link found in code has its ends
hidden inside two shown boxes, it's drawn under the first pattern in its roll-up chain that can join
them, on the same line as any saved links of that pattern between them; with two such saved links,
it's counted on both. No link ever follows "references"; it's only a roll-up.

**Also known as:** "link" for short. "Installs" integration in the first draft of request 005.

**Rules:**
- Both ends are [Build Units](../map/build-unit.md) (in any
  [Component](../map/component.md)s; a hand-made one is drawn on a component's level between the
  build units shown there, and keeps its ends when one moves to another component), or both are
  systems in the world view, or both are [types](../map/code/type.md) or [members](../map/code/member.md), in
  any build units of the system or in [external packages](../map/external-package.md), or both are
  [regions](../map/region.md). The two ends
  are different items, except that a "calls" link may join a member to itself.
- The [Integration Pattern](integration-pattern.md) must pair the source point with the target
  point, and each point must be allowed on the kind of item at its end.
- Between the same two items there's at most one link per pair; two systems, or two regions, may have one each way, and
  two regions have none if one is inside the other.
- A link between regions is only made by hand, never found in the code or checked against it.
- A line whose end is inside a collapsed region is drawn to the region as "depends on", on the same line
  as a saved one, may be part of a loop, and never warns. Its other end can be a box that isn't a region;
  no saved link joins the two.
- If the source point or the pattern blocks loops, a link that would lead back to its source
  through that pattern's links is refused ("This would make a loop.").
- It has no name or other details of its own.
- No link follows a roll-up-only pattern ("references"): it can't be made by hand or found in code.
- A rolled-up "package reference" line between two build units that no saved "package reference"
  link joins carries a warning; one into an external package or a package group, and any
  "references" line, doesn't.
- A line whose end is inside a closed [package group](../map/package-group.md) is drawn to the
  group, following the normal roll-up rules; no saved link ends at a group.
- Removing a saved link that shares its line with rolled-up links leaves the line, now warned.
- A line's breakdown lists its saved link, if any, each pattern its links climbed through with a
  count, and the found patterns under each.
- Removing either build unit, or their component, removing either external system, or removing either region, removes
  the link. An ID change keeps it.
- Removing a link never asks first. Adding or removing one is unsaved work until File → Save in the desktop app; the command-line app saves it straight away.
- It's saved in its source build unit's file, or its source region's.
- Links found in the code come only from the code, can't be made or removed by hand outside a
  plan, and a refresh
  finds them again; hand-made links are left alone.
- A link found in the code whose far end can't be found in an already generated build unit is kept
  and shows a mismatch warning, with that build unit's last-generated time and a Refresh button.
- A plan can add or remove a link, including a "calls", "inherits" or "implements" link, and adding
  a method's first use of a member to its method flow, or removing its last, adds or removes the
  "calls" link between them; while the
  plan is open, a changed line is drawn green, yellow or red, and a rolled-up line is green only if
  every change in it is new, red only if every change is removed, and yellow otherwise.
- When a plan moves a type or member, or a box holding one, every code link into or out of it
  follows it to its new place, even in another build unit or package, and is "moved".
- A move adds the "package reference" links between build units that its code now needs, and
  removes ones no code uses any more if the planner agrees.
- Under a plan, removing an item removes every link to or from it or anything inside it, of every
  kind, not only the links out of it; the links follow the removal, so they aren't listed or
  reverted on their own.
- Under a plan, changing a member's name, kind, parameters or return type marks every link ending
  at it modified, except one the plan removes; a new link stays new. The marks follow the member's
  change and go when it's reverted or changed back.

**Watch out:** the product notes plan "integration points" that other parts connect to (Q27,
Contradiction A) and say integration points are never found from the code (Q28). Request 005 makes
an integration a connection between a source point and a target point, and expects links like
these to be found from the code later; how hand-drawn links fit a refresh is still to be decided.

**In code:**

- **Domain** — `Integration` and `LinkEnd` (`src/Core/VizArchitect.Core/Systems/Integration.cs`,
  `LinkEnd.cs`), held in `SoftwareSystem.Integrations` with its rules in
  `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs` (`AddIntegration`,
  `RemoveIntegration`, `LinkTargetsFor`). Changes are `AddIntegrationChange` and
  `RemoveIntegrationChange` (`src/Core/VizArchitect.Core/Editing/Changes/`).
- **Data** — the `integrations` list in its source build unit's
  `build-units/<component-id>.<build-unit-id>.json`, shaped by `IntegrationFileDocument`
  (`src/Core/VizArchitect.Core/Storage/IntegrationFileDocument.cs`) and written by
  `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — a line on its component's level (`MapLineViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLineViewModel.cs`, drawn in
  `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs`); drawn by the user through
  `LinkingViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/LinkingViewModel.cs`) and
  `ComponentLevelViewModel`; removed from the line's menu or with Delete or Backspace.
- **API** — `IntegrationDto`, `IntegrationRef`, `IOpenSystem.AddIntegration`,
  `RemoveIntegration`, `LinkTargetsFor` (`src/Core/VizArchitect.Core.Api/`).

**Related:**

- **starts at** [Build Unit](../map/build-unit.md) — the source, through one of its source points
- **ends at** [Build Unit](../map/build-unit.md) — the target, through one of its target points
- **starts at** [System](../map/system.md)
- **ends at** [System](../map/system.md)
- **starts at** [External System](../map/external-system.md)
- **ends at** [External System](../map/external-system.md)
- **starts from** [Source Integration Point](source-integration-point.md)
- **ends at** [Target Integration Point](target-integration-point.md)
- **starts at** [Type](../map/code/type.md)
- **ends at** [Type](../map/code/type.md)
- **starts at** [Member](../map/code/member.md)
- **ends at** [Member](../map/code/member.md)
- **follows** [Integration Pattern](integration-pattern.md)
- **is part of** [Actual State](../map/actual-state.md) — when made outside a plan
- **is part of** [Plan](../planning/plan.md) — when made in a plan
- **is changed by** [Plan Change](../planning/plan-change.md)
- **is kept in step with** [Member Use](../map/code/flow/member-use.md) — in a plan, for "calls"
  links
- **keeps apart** a level of a [Folded Box](../map/code/folded-box.md) — the level its line starts or ends at
- **may have** [Comment](../planning/feedback/comment.md)s — on the line it's drawn as, rolled up
  or not
- **starts at** [Region](../map/region.md)
- **ends at** [Region](../map/region.md)

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 030](../../../specs/030-move-build-units-anywhere/request.md), [Request 015](../../../specs/015-method-flow-diagram/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md), [Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Request 005 design](../../../specs/005-build-unit-installs-integration/architecture/system-architecture.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/`,
`src/Core/VizArchitect.Core/Editing/Changes/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`,
`src/Apps/VizArchitect.App.Desktop/Map/`
