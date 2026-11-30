# Type

A type is a public class, abstract class, struct, interface, record, enum or delegate in a
[Build Unit](../build-unit.md)'s code, or one the system's code touches in an
[External Package](../external-package.md). Its
[Language Adapter](../../adapters/language-adapter.md) finds it when the build unit is generated.
A type holds its public [members](member.md) and any public types declared inside it. It sits in a
[Namespace](namespace.md) or, when the map is grouped by folder, in a [Code File](code-file.md).
Types are where the code's connections show: a type can call and be called, inherit from another
type and implement an interface, through "calls", "inherits" and "implements"
[Integrations](../../integration/integration.md) found in the code.

**Also known as:** shown on the map with its kind as a label, such as «class», «abstract class»,
«static class», «struct», «interface», «record», «record struct», «enum» or «delegate». "Type" is
also the name of the "implements" pattern's source point.

**Rules:**
- A type comes only from the code; it can't be added, changed or removed by hand. A refresh makes
  it match the code.
- Only public types are shown, and only when every type holding them is public too.
- A type split across several files is shown once, under the first of its files.
- Every type has the "reference", "derived", "type" and "referrer" source points, and the
  "target", "base", "interface" and "referenced" target points, automatically, and they can't be
  removed.
- From an external package, only the types the system's code touches are kept.

**Watch out:** "Type" is both this concept and the name of the "type" source point that starts an
"implements" link. The point is on every type; it isn't a type itself.

**In code:**

- **Domain** — a `CodeNode` of kind `CodeNodeKind.Type`
  (`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
  `src/Core/VizArchitect.Domain.Common/CodeNodeKind.cs`), with its item kind `ItemKind.Type`
  (`src/Core/VizArchitect.Domain.Common/ItemKind.cs`) for its integration points. The C# adapter
  finds it in `SymbolReader`, labels it with `CSharpKindLabels` and decides it's shown with
  `Visibility` (`src/Adapters/VizArchitect.CodePort.Net/`); its links are found by `CallFinder` and
  `InheritanceFinder`.
- **Data** — a node in the build unit's `code/<component-id>.<build-unit-id>.json`, or in an
  external package's `external-packages/<name>@<version>.json` (`CodeNodeFileDocument`,
  `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`).
- **UI** — a box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`). A type's box says, under
  its name and whether it's open or closed, what it inherits from and implements, from its inherits and implements links,
  even when those types' packages are hidden.

**Related:**

- **belongs to** [Build Unit](../build-unit.md) — or to an
  [External Package](../external-package.md)
- **is part of** [Namespace](namespace.md) — when grouped by namespace
- **is part of** [Code File](code-file.md) — when grouped by folder
- **has many** [Member](member.md)
- **has many** Type — the types declared inside it
- **has many** [Source Integration Point](../../integration/source-integration-point.md) —
  reference, derived, type and referrer, automatically
- **has many** [Target Integration Point](../../integration/target-integration-point.md) — target,
  base, interface and referenced, automatically
- **is the source of** [Integration](../../integration/integration.md) — what it calls, inherits
  from and implements
- **is the target of** [Integration](../../integration/integration.md) — what calls it, inherits
  from it or implements it
- **is found by** [Language Adapter](../../adapters/language-adapter.md)

**Sources:** [Request 007](../../../../specs/007-build-unit-code-map/request.md),
`src/Core/VizArchitect.Core/Systems/CodeNode.cs`, `src/Core/VizArchitect.Domain.Common/`,
`src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs`,
`src/Adapters/VizArchitect.CodePort.Net/`,
`src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`
