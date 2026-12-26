# Code File

A code file is one file of a [Build Unit](../build-unit.md)'s code, such as `Order.cs`. Its
[Language Adapter](../../adapters/language-adapter.md) finds it when the build unit is generated,
and it holds the [types](type.md) written in it. In TypeScript, a file that exports anything
holds one [Module](module.md), which holds its types. Code files are shown only when the map is grouped
by folder, inside their [Code Folder](code-folder.md), or at the top of the build unit when they
sit next to its project file.

**Also known as:** shown on the map with the «file» label.

**Rules:**
- A code file comes only from the code; it can't be added, renamed or removed by hand
  outside a plan. A plan can add, change, rename or remove one, needing only a name, plus
  any extra details its language has, and move it in its build unit or to another build unit of
  the system, with everything inside it. It's modified in a plan whenever the plan changes anything inside it.
- Every one has the "referrer" source point and the "referenced" target point automatically, used
  only by "references" lines when links roll up.
- Only files that hold a public or internal type are shown, or in TypeScript, any export.
- A type split across several files is shown once, under the first of its files.
- Code files are shown only in a map window grouped by folder.
- Open in Editor opens the file at the top in the architect's code editor.
- It can be placed in a region, outside or in a plan. That never changes the parent it belongs to. Everything
  inside it is implicitly in the region too and can't be placed in another.

**In code:**

- **Domain** — a `CodeNode` of kind `CodeNodeKind.File`
  (`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
  `src/Core/VizArchitect.Domain.Common/CodeNodeKind.cs`), found by `SymbolReader`
  (`src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`).
- **Data** — a node in the build unit's `code/<component-id>.<build-unit-id>.json`
  (`CodeNodeFileDocument`, `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`).
- **UI** — a box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`). Its right-click menu
  offers Open in Editor (Ctrl+G).
- **API** — where it is on this machine, as `CodeSpotDto` on its `CodeBoxDto`
  (`src/Core/VizArchitect.Core.Api/`), found by `CodeSpotFinder`
  (`src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs`).

**Related:**

- **belongs to** [Build Unit](../build-unit.md) — in a plan, it can move to another
- **is part of** [Code Folder](code-folder.md) — or at the top of the build unit
- **has many** [Type](type.md) — the ones written in it
- **holds** [Module](module.md) — in TypeScript, when it exports anything
- **has many** [Member](member.md) — the ones written in it
- **has many** [Source Integration Point](../../integration/source-integration-point.md) —
  referrer, automatically
- **has many** [Target Integration Point](../../integration/target-integration-point.md) —
  referenced, automatically
- **is found by** [Language Adapter](../../adapters/language-adapter.md)
- **is opened in** [Code Editor](../../tools/code-editor.md)
- **is changed by** [Plan Change](../../planning/plan-change.md)
- **can be drawn in** [Folded Box](folded-box.md) — when it's open and part of a run of open boxes that each show only the next
- **can be placed in** [Region](../region.md) — at most one

**Sources:** [Request 033](../../../../specs/033-architectural-shape-regions/request.md), [Request 012](../../../../specs/012-plans-on-the-map/request.md), [Request 007](../../../../specs/007-build-unit-code-map/request.md),
[Request 011](../../../../specs/011-jump-to-code/request.md),
`src/Core/VizArchitect.Core/Systems/CodeNode.cs`, `src/Core/VizArchitect.Domain.Common/`,
`src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`,
`src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`
