# Integration Pattern

An integration pattern describes how two parts of a system work together, such as one build unit
having another installed in it as a package. It lists the source integration point → target
integration point pairs it connects; one source point can pair with several target points. Every
[Integration](integration.md) follows one pattern, and the pattern's name is the label on the
link's line. Nine patterns come built in: "package reference", which pairs "package manager" →
"package" and "source reference" → "source code"; "calls out to", which pairs "system
dependency" → "system dependency target"; "calls", which pairs "reference" → "target" between
types and members; "inherits", which pairs "derived" → "base" between types; "implements",
which pairs "type" → "interface" between types; and "references", which pairs "referrer" →
"referenced" between code items, or a code item and a build unit, external package or
[package group](../map/package-group.md), and is seen
only when links roll up; and "references code in", which pairs the same "referrer" → "referenced"
between components and is also seen only when links roll up, on the System level and where
component boxes meet on code levels; and "depends on", which pairs "dependent region" → "needed
region", and "results in calls to", which pairs "calling region" → "called region", both made by hand
between [Regions](../map/region.md). Links whose end is inside a collapsed region roll up to "depends
on"; nothing rolls up to "results in calls to". Each pattern can name one other pattern its links roll up into when the
map hides their ends inside closed boxes; the built-in "calls", "inherits" and "implements" roll up
into "references", "references" rolls up into "package reference", "package reference" rolls up
into "references code in", and "references code in" and "calls out to" roll up into nothing.
"Package reference" lines can also end at a package group when they roll up. Each pattern's links are either explicit (made by hand or
found in code) or roll-up only (never made, only drawn when links roll up); "references" and
"references code in" are roll-up only. They aren't saved with a system and can't be changed; patterns users define themselves come later.

**Also known as:** "package reference" was "installs" in the first draft of request 005.

**Rules:**
- A pattern can be marked as blocking loops. If the pattern or a link's source point is marked, a
  link that would lead back to its source through that pattern's links is refused. A plan's move
  of a code item is refused the same way if the build units would then depend on each other in a
  loop, counting saved "package reference" links and the code links that cross build units. The
  reason names the build units in the loop. "Package
  reference" blocks loops. "Calls out to" doesn't, so two systems may call each other.
- A link may only join two points the pattern pairs.
- A pattern rolls up into at most one other pattern, or none. The named pattern may roll up again,
  but following the chain never leads back to where it started, and a pattern never rolls up into
  itself.
- A hidden link is drawn under the first pattern in its roll-up chain that can join the two shown
  boxes; if none can, it rolls up into a plain line with no pattern.
- A "references" line needs at least one code-level end. No one makes a "references" link and the
  code never finds one. It doesn't block loops.
- Built-in patterns' roll-ups are set by the product; a user-defined pattern's creator picks its
  roll-up when patterns users define arrive.
- Between the same two build units there's at most one link per pair, so two build units may have
  one "package manager → package" link and one "source reference → source code" link.
- The loop check follows only the links of the same pattern, through all of its pairs.
- Built-in patterns are part of the product: they're not kept in the system folder, and users
  can't see, change or remove them.
- "Calls" doesn't block loops, so code may call back into code that calls it. "Inherits" and
  "implements" block loops.
- Each pattern says how the arrowhead on its lines is drawn (`ArrowHeadStyle`): "inherits" and
  "implements" have a hollow triangle, as UML draws them, so a type built on another reads
  differently from a call; every other pattern has an open one.
- "Depends on" blocks loops of any length between saved links; rolled-up lines may loop. "Results in calls
  to" doesn't block them.

**Watch out:** the product notes describe user-defined patterns that decide which fields each
integration point records and are stored per system folder (Q27, Q33, Q34). This built-in pattern
has no fields, isn't stored, and pairs separate source and target points instead.

**In code:**

- **Domain** — `IntegrationPattern` and `IntegrationPair`
  (`src/Core/VizArchitect.Core/Systems/Integrations/IntegrationPattern.cs`,
  `IntegrationPair.cs`), the built-in one in `IntegrationCatalog.BuiltIn`
  (`src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs`, ID
  `package-reference`). Its rules are checked by `SoftwareSystem.AddIntegration` and
  `LinkTargetsFor` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs`).
- **Data** — not stored; a saved link records the pattern's ID as `pattern` in its source build
  unit's file (`IntegrationFileDocument`,
  `src/Core/VizArchitect.Core/Storage/IntegrationFileDocument.cs`).
- **UI** — the label on a link's line (`MapLineViewModel.Label`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLineViewModel.cs`) and the lines of the remove
  build unit question.
- **API** — `IntegrationDto.PatternName`, `LinkPairDto` (`src/Core/VizArchitect.Core.Api/`).

**Related:**

- **pairs** [Source Integration Point](source-integration-point.md) — with the target points it can
  link to
- **pairs with** [Target Integration Point](target-integration-point.md)
- **is followed by** [Integration](integration.md) — every link follows one pattern
- **rolls up into** Integration Pattern — the one its links are drawn under when their ends are
  hidden inside closed boxes, or none

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Request 008](../../../specs/008-pattern-roll-up-into/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/Integrations/`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs`,
`src/Core/VizArchitect.Core/Storage/IntegrationFileDocument.cs`, `src/Core/VizArchitect.Core.Api/`
