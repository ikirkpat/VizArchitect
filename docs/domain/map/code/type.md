# Type

A type is a public or internal class, abstract class, struct, interface, record, enum or delegate in a
[Build Unit](../build-unit.md)'s code (in C#; in TypeScript, an exported module, class, abstract
class, interface, enum, type alias or namespace), or one the system's code touches in an
[External Package](../external-package.md). Its
[Language Adapter](../../adapters/language-adapter.md) finds it when the build unit is generated.
A type holds its public and internal [members](member.md) and any public or internal types
declared inside it. It sits in a
[Namespace](namespace.md) or, when the map is grouped by folder, in a [Code File](code-file.md).
A TypeScript type sits inside its file's [Module](module.md), except the module itself, which sits
in its code file.
Types are where the code's connections show: a type can call and be called, inherit from another
type and implement an interface, through "calls", "inherits" and "implements"
[Integrations](../../integration/integration.md) found in the code. Each type knows where it's
written, its file and the line where it's declared, whichever way the map is grouped, so the
architect can open it in their [code editor](../../tools/code-editor.md).

**Also known as:** shown on the map with its kind as a label, such as «class», «abstract class»,
«static class», «struct», «interface», «record», «record struct», «enum» or «delegate», and in
TypeScript «module», «type» (a type alias) and «namespace». "Type" is
also the name of the "implements" pattern's source point.

**Rules:**
- A type comes only from the code; it can't be added, changed or removed by hand
  outside a plan. A plan can add, change, rename or remove one, needing only a name, plus
  any extra details its language has, and move it in its build unit or package, to another build
  unit of the system, or into or out of an external package; its members, the types inside it,
  and every link to and from them follow it. In the other grouping it sits at the top of its new
  owner. It's modified in a plan whenever the plan changes anything inside it. A refresh makes
  it match the code.
- Only public and internal types are shown, and only when every type holding them is public or
  internal too. Internal types are shown just as public ones are, for now.
- A type split across several files is shown once, under the first of its files.
- In TypeScript, public means exported from its file. An object-shaped type alias holds its
  properties as members; any other type alias holds none.
- Every type has the "reference", "derived", "type" and "referrer" source points, and the
  "target", "base", "interface" and "referenced" target points, automatically, and they can't be
  removed.
- From an external package, only the types the system's code touches are kept.
- A type is written in one code file; a type split across several files counts as written in the
  first of them, the same one it's shown under.
- Open in Editor opens the type's file at the line where it's declared. If the build unit hasn't
  been refreshed since types started noting where they're written, it must be refreshed first.
- Where a type is written is noted only when its build unit is generated or refreshed.
- It can be placed in a region, outside or in a plan. That never changes the parent it belongs to. Everything
  inside it is implicitly in the region too and can't be placed in another.

**Watch out:** "Type" is both this concept and the name of the "type" source point that starts an
"implements" link. The point is on every type; it isn't a type itself. TypeScript's «namespace» type is a type,
not the [Namespace](namespace.md) grouping.

**In code:**

- **Domain** — a `CodeNode` of kind `CodeNodeKind.Type`
  (`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
  `src/Core/VizArchitect.Domain.Common/CodeNodeKind.cs`), with its item kind `ItemKind.Type`
  (`src/Core/VizArchitect.Domain.Common/ItemKind.cs`) for its integration points. The C# adapter
  finds it in `SymbolReader`, labels it with `CSharpKindLabels` and decides it's shown with
  `Visibility` (`src/Adapters/VizArchitect.CodePort.Net/`); its links are found by `CallFinder` and
  `InheritanceFinder`. Where it's written is `CodeNode.Spot`, a `CodeSpot`
  (`src/Core/VizArchitect.Core/Systems/CodeSpot.cs`), read by `SymbolReader` as `CodeSpotInfo`
  (`src/Core/VizArchitect.CodePort/CodeSpotInfo.cs`) and made a path inside the code location by
  `ReadMapping` with `CodeLocationPaths` (`src/Core/VizArchitect.Core/Generating/`).
- **Data** — a node in the build unit's `code/<component-id>.<build-unit-id>.json`, or in an
  external package's `external-packages/<name>@<version>.json` (`CodeNodeFileDocument`,
  `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`). In the build unit's file, its
  `file` and `line` say where it's written.
- **UI** — a box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`). A type's box says, under
  its name and whether it's open or closed, what it inherits from and implements, from its inherits and implements links,
  even when those types' packages are hidden. Its right-click menu offers Open in Editor (Ctrl+G).
- **API** — where its code is on this machine, as `CodeSpotDto` on its `CodeBoxDto`
  (`src/Core/VizArchitect.Core.Api/`), found by `CodeSpotFinder`
  (`src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs`).

**Related:**

- **belongs to** [Build Unit](../build-unit.md) — or to an
  [External Package](../external-package.md); in a plan, it can move to another, or to an
  external package
- **is part of** [Namespace](namespace.md) — when grouped by namespace
- **is part of** [Code File](code-file.md) — the one it's written in (the first, if split); shown
  under it when grouped by folder
- **has many** [Member](member.md)
- **is part of** [Module](module.md) — in TypeScript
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
- **is opened in** [Code Editor](../../tools/code-editor.md)
- **is changed by** [Plan Change](../../planning/plan-change.md)
- **is shown in** [Method Flow](flow/method-flow.md) — as a class box around its used members, which scopes to the type's level when double-clicked (the system's own types only)
- **has many** [Inner Function](flow/inner-function.md) — in method flows only
- **can be drawn in** [Folded Box](folded-box.md) — when it's open and part of a run of open boxes that each show only the next
- **can be placed in** [Region](../region.md) — at most one

**Sources:** [Request 033](../../../../specs/033-architectural-shape-regions/request.md), [Request 012](../../../../specs/012-plans-on-the-map/request.md), [Request 007](../../../../specs/007-build-unit-code-map/request.md),
[Request 011](../../../../specs/011-jump-to-code/request.md),
`src/Core/VizArchitect.Core/Systems/CodeNode.cs`, `src/Core/VizArchitect.Domain.Common/`,
`src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs`,
`src/Adapters/VizArchitect.CodePort.Net/`,
`src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`
