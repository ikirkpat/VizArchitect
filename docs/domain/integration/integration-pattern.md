# Integration Pattern

An integration pattern describes how two parts of a system work together, such as one build unit
having another installed in it as a package. It lists the source integration point → target
integration point pairs it connects; one source point can pair with several target points. Every
[Integration](integration.md) follows one pattern, and the pattern's name is the label on the
link's line. Five patterns come built in: "package reference", which pairs "package manager" →
"package" and "source reference" → "source code"; "calls out to", which pairs "system
dependency" → "system dependency target"; "calls", which pairs "reference" → "target" between
types and members; "inherits", which pairs "derived" → "base" between types; and "implements",
which pairs "type" → "interface" between types. They aren't saved with a system and can't be changed; patterns users define themselves come later.

**Also known as:** "package reference" was "installs" in the first draft of request 005.

**Rules:**
- A pattern can be marked as blocking loops. If the pattern or a link's source point is marked, a
  link that would lead back to its source through that pattern's links is refused. "Package
  reference" blocks loops. "Calls out to" doesn't, so two systems may call each other.
- A link may only join two points the pattern pairs.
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

**Sources:** [Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../product/discovery.md), `src/Core/VizArchitect.Core/Systems/Integrations/`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs`,
`src/Core/VizArchitect.Core/Storage/IntegrationFileDocument.cs`, `src/Core/VizArchitect.Core.Api/`
