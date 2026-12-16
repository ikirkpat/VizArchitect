# Module

A module is one file of TypeScript code that exports anything, shown on the map as a
[Type](type.md) named after its file. It holds what the file exports: its exported functions and
constants as [members](member.md), and its exported classes, interfaces, enums, type aliases and
namespaces as types inside it, the way a type holds the types declared in it. The TypeScript
[Language Adapter](../../adapters/language-adapter.md) finds it when the
[Build Unit](../build-unit.md) is generated, and it sits in its [Code File](code-file.md). It
exists because TypeScript code doesn't have to live in a class: a file can export functions and
constants on their own, and they still need a box to sit in.

**Also known as:** shown on the map with the «module» label. A module from an
[External Package](../external-package.md) is named by its import path (such as `clsx`), or
`globalThis` for what a library declares globally.

**Rules:**
- Every TypeScript file that exports anything has exactly one module, named after the file
  without its extensions (`StudentList.tsx` is `StudentList`).
- A module holds only what its file exports itself; what the file re-exports from another file
  stays in that other file's module.
- A default export is named after what it declares, or after the file when it has no name.
- A module's exported functions, and its constants holding a function, can be scoped into to see
  their [Method Flow](flow/method-flow.md).
- From an external package, only the modules holding something the system's code touches are
  kept.
- A module comes only from the code, as every type does.

**Watch out:** a «module» isn't a C# idea, and it isn't the [Namespace](namespace.md) grouping.
For a TypeScript build unit, grouping by namespace shows the same folders and files as grouping
by folder, with each module inside its file either way. A `namespace` declared in TypeScript code
is a separate «namespace» type inside its module.

**In code:**

- **Domain** — a `CodeNode` of kind `CodeNodeKind.Type` labeled «module»
  (`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
  `TypeScriptKindLabels.Module` in
  `src/Adapters/VizArchitect.CodePort.TypeScript/TypeScriptKindLabels.cs`), keyed
  `module:<file path>` (`TypeScriptCodeKeys.Module`). The reader finds it in
  `src/Adapters/VizArchitect.CodePort.TypeScript/reader/src/symbolReader.ts`, and finds a
  package's modules in `externalNodes.ts`.
- **Data** — a node in the build unit's `code/<component-id>.<build-unit-id>.json`, or in an
  external package's `external-packages/<name>@<version>.json` (`CodeNodeFileDocument`,
  `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`).
- **UI** — a box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`), like any type.
- **Other** — offered as a kind of type when planning TypeScript code (`TypeScriptPlanningHelp`,
  `src/Adapters/VizArchitect.CodePort.TypeScript/TypeScriptPlanningHelp.cs`).

**Related:**

- **is a** [Type](type.md)
- **is part of** [Code File](code-file.md) — the file it stands for
- **has many** [Member](member.md) — the file's exported functions and constants
- **has many** [Type](type.md) — the file's exported classes, interfaces, enums, type aliases and
  namespaces
- **belongs to** [Build Unit](../build-unit.md) — or to an
  [External Package](../external-package.md)
- **is found by** [Language Adapter](../../adapters/language-adapter.md) — the TypeScript one

**Sources:** [Request 023](../../../../specs/023-typescript-adapter/request.md),
[VizArchitect.CodePort.TypeScript](../../../architecture/modules/VizArchitect.CodePort.TypeScript.md),
`src/Adapters/VizArchitect.CodePort.TypeScript/`,
`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
`src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`
