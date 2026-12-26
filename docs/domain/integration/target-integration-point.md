# Target Integration Point

A target integration point is where a link can end on an item, such as "package" on a build unit.
It stands on its own, with a name, an icon, the kinds of map item it can be on, and whether every
item of those kinds has it automatically. An [Integration Pattern](integration-pattern.md) pairs it
with the source points a link to it can come from. Today these come built in: "package" and "source
code", both with the package icon, both on every [Build Unit](../map/build-unit.md) automatically
("package" is on every [External Package](../map/external-package.md) too, so code links into a
package roll up into "package reference");
"system dependency target", with the arrow icon, on every system automatically; "target", with the
call icon, on every type and member automatically; "base", with the inherits icon, and
"interface", with the implements icon, on every type automatically; and "referenced", with the
arrow icon, on every namespace, code folder, code file, type, member, build unit, external
package and component automatically, the target point of "references" and "references code in";
and "needed region" and "called region", the target points of "depends on" and "results in calls to", on
every [Region](../map/region.md) automatically.
While the user draws a link, a build unit that can be the target shows the paired target point's
icon where the arrow lands.

**Also known as:** "target point" for short. "installed" in an earlier draft of request 005.

**Rules:**
- A target point can only be on the kinds of item it's set up for. "package" is for build units,
  external packages and package groups, and "source code" for build units only; "system dependency target" is for
  systems.
- A target point marked automatic is on every item of its kinds, and can't be removed from one.
- Its icon shows only while a link is being drawn, on an item that can be the target.
- Built-in target points are part of the product and can't be changed.
- "target" is for types and members only; "base" and "interface" are for types only.
- "referenced" is on every code item, build unit, external package, package group and component.
  "referenced" and "package" on a package group are used only when lines roll up.
- "needed region" and "called region" are for regions only.

**Watch out:** the product notes describe an integration point as one named place on an item that
others connect to (Q27, Contradiction A); here source and target points are separate concepts.

**In code:**

- **Domain** — `TargetIntegrationPoint`
  (`src/Core/VizArchitect.Core/Systems/Integrations/TargetIntegrationPoint.cs`); the built-in ones
  in `IntegrationCatalog.BuiltIn` (IDs `package`, `source-code`).
- **Data** — not stored; a saved link records its ID as `targetPoint`.
- **UI** — drawn where the arrow lands on a valid target while linking
  (`src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs`).
- **API** — `LinkPairDto.TargetPointId`, `TargetPointName`, `TargetPointIcon`
  (`src/Core/VizArchitect.Core.Api/LinkPairDto.cs`).

**Related:**

- **is on** [Build Unit](../map/build-unit.md) — every one, automatically
- **is on** [System](../map/system.md) — system dependency target, automatically
- **is on** [External System](../map/external-system.md) — system dependency target,
  automatically
- **is on** [Type](../map/code/type.md) — target, base and interface, automatically
- **is on** [Package Group](../map/package-group.md) — referenced and package, automatically
- **is on** [Member](../map/code/member.md) — target, automatically
- **is paired by** [Integration Pattern](integration-pattern.md)
- **is the end of** [Integration](integration.md)
- **is on** [Region](../map/region.md) — needed region and called region, automatically

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/Integrations/`,
`src/Apps/VizArchitect.App.Desktop/Map/`, `src/Core/VizArchitect.Core.Api/LinkPairDto.cs`
