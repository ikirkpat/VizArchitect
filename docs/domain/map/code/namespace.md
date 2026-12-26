# Namespace

A namespace is a logical group of types that a [Build Unit](../build-unit.md)'s code declares, such
as `Orders.Domain`. Its [Language Adapter](../../adapters/language-adapter.md) finds it when the
build unit is generated, and it can hold other namespaces and [types](type.md). Namespaces are
shown when a map window is grouped by namespace, the natural grouping for C#, as boxes the user drills into or expands
to see what's inside. An [External Package](../external-package.md) also has namespaces: the ones
holding the types the system's code touches.

**Also known as:** "logical grouping" in the product notes (Q6), and part of the "Folder / Group"
level (Q10). Shown on the map with the «namespace» label.

**Rules:**
- A namespace comes only from the code; it can't be added, renamed or removed by hand
  outside a plan. A plan can add, change, rename or remove one, needing only a name, plus
  any extra details its language has, and move it in its build unit or to another build unit of
  the system (or, for a namespace, into or out of an external package), with everything inside it. It's modified in a plan whenever the plan changes anything inside it.
- Every one has the "referrer" source point and the "referenced" target point automatically, used
  only by "references" lines when links roll up.
- Only namespaces that hold a public or internal type, directly or through namespaces inside them, are shown.
- A namespace inside another one is shown inside it, one box per part of its name, unless the
  outer one is open and shows only that one, open, with no line ending at either; then they're
  drawn as one [Folded Box](folded-box.md), one line per part of the name.
- Namespaces are shown only in a map window grouped by namespace. Each window has its own
  grouping, which is never saved. Switching grouping changes only how the code is shown, not
  what's in the build unit.
- For a TypeScript build unit, grouping by namespace shows exactly what grouping by folder shows.
- It can be placed in a region, outside or in a plan. That never changes the parent it belongs to. Everything
  inside it is implicitly in the region too and can't be placed in another.

**Watch out:** a namespace and a [Code Folder](code-folder.md) are two ways of grouping the same
types. They often match, but don't have to: a type's namespace is what the code says, its folder
is where its file sits on disk. A namespace declared in TypeScript code is shown as a «namespace»
[Type](type.md) inside its [Module](module.md), not as this grouping.

**In code:**

- **Domain** — a `CodeNode` of kind `CodeNodeKind.Namespace`
  (`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
  `src/Core/VizArchitect.Domain.Common/CodeNodeKind.cs`), found by `SymbolReader.AddNamespaceChain`
  (`src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`). The grouping is `CodeGrouping`
  (`src/Core/VizArchitect.Domain.Common/CodeGrouping.cs`).
- **Data** — a node in the build unit's `code/<component-id>.<build-unit-id>.json`
  (`CodeNodeFileDocument`, `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`).
- **UI** — a box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`).

**Related:**

- **belongs to** [Build Unit](../build-unit.md) — or to an
  [External Package](../external-package.md); in a plan, it can move to another
- **has many** Namespace — the ones inside it
- **has many** [Type](type.md)
- **has many** [Source Integration Point](../../integration/source-integration-point.md) —
  referrer, automatically
- **has many** [Target Integration Point](../../integration/target-integration-point.md) —
  referenced, automatically
- **is found by** [Language Adapter](../../adapters/language-adapter.md)
- **is changed by** [Plan Change](../../planning/plan-change.md)
- **can be drawn in** [Folded Box](folded-box.md) — when it's open and part of a run of open boxes that each show only the next
- **can be placed in** [Region](../region.md) — at most one

**Sources:** [Request 033](../../../../specs/033-architectural-shape-regions/request.md), [Request 012](../../../../specs/012-plans-on-the-map/request.md), [Request 007](../../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
`src/Core/VizArchitect.Domain.Common/`, `src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`,
`src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`
