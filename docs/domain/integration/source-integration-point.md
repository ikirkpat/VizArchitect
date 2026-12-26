# Source Integration Point

A source integration point is where a link can start on an item, such as "package manager" on a
build unit. It stands on its own, with a name, an icon, the kinds of map item it can be on, and
whether every item of those kinds has it automatically. An [Integration Pattern](integration-pattern.md)
pairs it with the target points a link from it can reach. Today these come built in: "package
manager" and "source reference", both with the package icon, both on every
[Build Unit](../map/build-unit.md) automatically; "system dependency", with the arrow icon, on
every system (the open system and every external system) automatically; "reference", with the
call icon, on every type and member automatically; "derived", with the inherits icon, and
"type", with the implements icon, on every type automatically; and "referrer", with the arrow
icon, on every namespace, code folder, code file, type, member, build unit,
[External Package](../map/external-package.md) and component automatically, the source point of
"references" and "references code in"; and "dependent region" and "calling region", the source points
of "depends on" and "results in calls to", on every [Region](../map/region.md) automatically.
The user starts a link by hovering over a build
unit and pressing one of its source points' icons, which appear beside the box; hovering an icon
shows its name.

**Also known as:** "source point" for short. The hover icon in request 005.

**Rules:**
- A source point can only be on the kinds of item it's set up for. "package manager" and
  "source reference" are for build units only; "system dependency" is for systems.
- A source point marked automatic is on every item of its kinds, and can't be removed from one.
- A source point can be marked as blocking loops; if it or the link's pattern is marked, a link
  from it that would lead back to its source is refused. "Package manager" and "source
  reference" block loops; "system dependency" doesn't.
- Built-in source points are part of the product and can't be changed.
- "reference" is for types and members only; "derived" and "type" are for types only.
- "reference" doesn't block loops; "derived" and "type" do.
- "referrer" is on every code item, build unit, external package, package group and component; it
  doesn't block loops. It's used only when lines roll up.
- A point is offered for drawing a link by hand only if a pattern whose links are made uses it, so
  "referrer" is never offered: only the roll-up-only "references" uses it.
- "dependent region" and "calling region" are for regions only. "dependent region" blocks loops; "calling
  region" doesn't.

**Watch out:** the product notes describe an integration point as one named place on an item that
others connect to, with fields set by its pattern (Q27, Q34, Contradiction A). Here a point is
defined on its own and comes in two kinds, source and target; "package manager" and "source
reference" look the same and differ only by name.

**In code:**

- **Domain** — `SourceIntegrationPoint`
  (`src/Core/VizArchitect.Core/Systems/Integrations/SourceIntegrationPoint.cs`); the built-in ones
  in `IntegrationCatalog.BuiltIn` (IDs `package-manager`, `source-reference`). Which item kinds:
  `ItemKind` (`src/Core/VizArchitect.Domain.Common/ItemKind.cs`); its icon: `IntegrationIcon`
  (`src/Core/VizArchitect.Domain.Common/IntegrationIcon.cs`).
- **Data** — not stored; a saved link records its ID as `sourcePoint`.
- **UI** — the icons beside a hovered build unit (`MapCanvas.ShownIcons`,
  `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs`, drawn by `IntegrationIcons`), and
  the start of a link (`LinkingViewModel.SourcePoint`).
- **API** — `IOpenSystem.SourcePointsOn`, `SourcePointDto` (`src/Core/VizArchitect.Core.Api/`).

**Related:**

- **is on** [Build Unit](../map/build-unit.md) — every one, automatically
- **is on** [System](../map/system.md) — system dependency, automatically
- **is on** [External System](../map/external-system.md) — system dependency, automatically
- **is on** [Type](../map/code/type.md) — reference, derived and type, automatically
- **is on** [Member](../map/code/member.md) — reference, automatically
- **is on** [Package Group](../map/package-group.md) — referrer, automatically
- **is paired by** [Integration Pattern](integration-pattern.md)
- **is the start of** [Integration](integration.md)
- **is on** [Region](../map/region.md) — dependent region and calling region, automatically

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/Integrations/`,
`src/Core/VizArchitect.Domain.Common/`, `src/Apps/VizArchitect.App.Desktop/Map/`,
`src/Core/VizArchitect.Core.Api/`
