# Code Folder

A code folder is a folder of a [Build Unit](../build-unit.md)'s code on disk, inside the folder that
holds its project file. Its [Language Adapter](../../adapters/language-adapter.md) finds it when the
build unit is generated, from where the build unit's [code files](code-file.md) sit. It can hold
other code folders and code files. Code folders are shown when the user groups the map by folder
(View → Group Code by Folder), as boxes the user drills into or expands.

**Also known as:** "file folder" in the product notes (Q6), and part of the "Folder / Group" level
(Q10). Shown on the map with the «folder» label.

**Rules:**
- A code folder comes only from the code; it can't be added, renamed or removed by hand
  outside a plan. A plan can add, change, rename or remove one, needing only a name, plus
  any extra details its language has, and move it in its build unit or to another build unit of
  the system, with everything inside it. It's modified in a plan whenever the plan changes anything inside it.
- Every one has the "referrer" source point and the "referenced" target point automatically, used
  only by "references" lines when links roll up.
- Only folders that hold a file with a public or internal type, directly or through folders inside them, are
  shown.
- Code folders are shown only in a map window grouped by folder (View → Group Code by Folder, a
  toggle each window keeps for itself and never saves). Switching grouping changes only how the
  code is shown, not what's in the build unit.
- It can be placed in a region, outside or in a plan. That never changes the parent it belongs to. Everything
  inside it is implicitly in the region too and can't be placed in another.

**Watch out:** "folder" means two things. A code folder is a folder of the user's code; the
[System Folder](../../storage/system-folder.md) is VizArchitect's own folder that holds a system.
A code folder is also a different way of grouping the same types as a [Namespace](namespace.md).

**In code:**

- **Domain** — a `CodeNode` of kind `CodeNodeKind.Folder`
  (`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
  `src/Core/VizArchitect.Domain.Common/CodeNodeKind.cs`), found by `SymbolReader`
  (`src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`).
- **Data** — a node in the build unit's `code/<component-id>.<build-unit-id>.json`
  (`CodeNodeFileDocument`, `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`).
- **UI** — a box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`); the grouping is switched
  with View → Group Code by Folder (`WindowText`,
  `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`).

**Related:**

- **belongs to** [Build Unit](../build-unit.md) — in a plan, it can move to another
- **has many** Code Folder — the ones inside it
- **has many** [Code File](code-file.md)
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
`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`
