# Integration

An integration is a link the user makes by hand from a source integration point on one item (the
source) to a target integration point on another (the target), following a pattern that pairs the
two points: between two build units on a component's level, or between two systems (the open
system or external systems) in the world view. "A package reference from Web to Domain" means Web
uses Domain, the way an app has a library installed in it. A "calls out to" link means the source
system calls the target system. The user makes one on a component's level by dragging or clicking from a
[Source Integration Point](source-integration-point.md)'s icon beside a build unit to another build
unit, or to empty space, which adds a new build unit first. It's shown as a line with an arrowhead
from the source box to the target box, labeled with its pattern's name. Made outside a plan, it's
part of the system's [Actual State](../map/actual-state.md).

**Also known as:** "link" for short. "Installs" integration in the first draft of request 005.

**Rules:**
- Both ends are [Build Units](../map/build-unit.md) in the same [Component](../map/component.md),
  or both are systems in the world view, and they're different items.
- The [Integration Pattern](integration-pattern.md) must pair the source point with the target
  point, and each point must be allowed on the kind of item at its end.
- Between the same two items there's at most one link per pair; two systems may have one each way.
- If the source point or the pattern blocks loops, a link that would lead back to its source
  through that pattern's links is refused ("This would make a loop.").
- It has no name or other details of its own.
- Removing either build unit, or their component, or removing either external system, removes the
  link. An ID change keeps it.
- Removing a link never asks first. Adding or removing one is unsaved work until File → Save.
- It's saved in its source build unit's file.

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
- **follows** [Integration Pattern](integration-pattern.md)
- **is part of** [Actual State](../map/actual-state.md) — when made outside a plan

**Sources:** [Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 005 design](../../../specs/005-build-unit-installs-integration/architecture/system-architecture.md),
[Product discovery](../../product/discovery.md), `src/Core/VizArchitect.Core/Systems/`,
`src/Core/VizArchitect.Core/Editing/Changes/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`,
`src/Apps/VizArchitect.App.Desktop/Map/`
