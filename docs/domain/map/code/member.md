# Member

A member is something public or internal inside a [Type](type.md): a method, property, field (including a
constant), constructor, event, indexer, operator or enum value, or a TypeScript
[Module](module.md)'s or namespace's exported function or constant. Its
[Language Adapter](../../adapters/language-adapter.md) finds it when the
[Build Unit](../build-unit.md) is generated, or keeps it from an
[External Package](../external-package.md) when the system's code touches it. A member can call
other types and members and be called by them, through "calls"
[Integrations](../../integration/integration.md) found in the code. It's the lowest level of the
map: nothing is below it, so it can't be expanded. A method, a property with code behind it, or an
operator can be scoped into to see its [Method Flow](flow/method-flow.md): the members it uses, in
order, with its decisions, loops, try blocks and exits. Each member knows where it's
written, its file and the line where it's declared, so the architect can open it in their
[code editor](../../tools/code-editor.md).

**Also known as:** shown on the map with its kind as a label, such as «method», «property»,
«field», «constant», «constructor», «event», «indexer», «operator», «enum value» or «function».

**Rules:**
- In TypeScript, members of classes and interfaces marked `private` or `protected` aren't shown,
  and a getter and setter of the same name are one property. A module's functions, and its
  constants holding a function, can be scoped into to see their method flow.
- A member comes only from the code; it can't be added, changed or removed by hand
  outside a plan. A plan can add, change, rename or remove one, or change its method flow,
  needing only a name, plus any extra details its language has, and move it to another type, in
  any build unit of the system or external package; its method flow, its links and every member
  use of it follow it. A member from the code has those details too (for C#, its parameters and
  return type, as the code has them), so editing it under a plan starts from them, and a detail
  the planner leaves alone stays as in the code. A member's changes are never listed on their own; its type is listed as
  modified. A planned method, constructor, indexer or operator is named with its parameter types,
  as it will be once written, so planned overloads can be told apart. A refresh
  makes it match the code.
- Only public and internal members of public or internal types are shown (internal ones just as
  public ones are, for now), and only ones written in the code: property and
  event accessors and members the compiler makes aren't.
- A call made through a hidden (private or protected) member is credited to the shown member that
  calls it.
- Every member has the "reference" and "referrer" source points and the "target" and "referenced"
  target points automatically, and
  they can't be removed.
- A "calls" link may join a member to itself.
- Nothing is below a member on the map. A method, property with code or operator can be scoped
  into to see its method flow, once its build unit has been generated or refreshed since method
  flows were added; a method a plan adds can be scoped into while that plan is open. Interface,
  abstract and external methods, constructors, plain properties, fields and events can't.
- A member's method flow is read only when its build unit is generated or refreshed.
- A member is written in one code file, which for a type split across several files may not be the
  file its type is shown under.
- Open in Editor opens the member's file at the line where it's declared. If the build unit hasn't
  been refreshed since members started noting where they're written, it must be refreshed first.
- Where a member is written is noted only when its build unit is generated or refreshed.
- A member's signature is its name, kind, parameters and return type. Changing it in a plan marks
  every link ending at the member, the caller at the start of each, and each use of it in the
  callers' method flows modified. Removing a member in a plan removes its links and every use of it
  in other method flows.
- It can be placed in a region, outside or in a plan. That never changes the parent it belongs to.

**In code:**

- **Domain** — a `CodeNode` of kind `CodeNodeKind.Member`
  (`src/Core/VizArchitect.Core/Systems/CodeNode.cs`,
  `src/Core/VizArchitect.Domain.Common/CodeNodeKind.cs`), with its item kind `ItemKind.Member`
  (`src/Core/VizArchitect.Domain.Common/ItemKind.cs`) for its integration points. The C# adapter
  finds it in `SymbolReader`, labels it with `CSharpKindLabels` and decides it's shown with
  `Visibility` (`src/Adapters/VizArchitect.CodePort.Net/`); its calls are found by `CallFinder`.
  Where it's written is `CodeNode.Spot`, a `CodeSpot`
  (`src/Core/VizArchitect.Core/Systems/CodeSpot.cs`), read by `SymbolReader` as `CodeSpotInfo`
  (`src/Core/VizArchitect.CodePort/CodeSpotInfo.cs`) and made a path inside the code location by
  `ReadMapping` with `CodeLocationPaths` (`src/Core/VizArchitect.Core/Generating/`).
- **Data** — a node in the build unit's `code/<component-id>.<build-unit-id>.json`, or in an
  external package's `external-packages/<name>@<version>.json` (`CodeNodeFileDocument`,
  `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`). In the build unit's file, its
  `file` and `line` say where it's written.
- **UI** — a box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`). Its right-click menu
  offers Open in Editor (Ctrl+G).
- **API** — where its code is on this machine, as `CodeSpotDto` on its `CodeBoxDto`
  (`src/Core/VizArchitect.Core.Api/`), found by `CodeSpotFinder`
  (`src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs`).

**Related:**

- **belongs to** [Type](type.md) — in a plan, it can move to another
- **has many** [Source Integration Point](../../integration/source-integration-point.md) —
  reference and referrer, automatically
- **has many** [Target Integration Point](../../integration/target-integration-point.md) — target
  and referenced, automatically
- **is the source of** [Integration](../../integration/integration.md) — what it calls
- **is the target of** [Integration](../../integration/integration.md) — what calls it
- **is found by** [Language Adapter](../../adapters/language-adapter.md)
- **is written in** [Code File](code-file.md)
- **is opened in** [Code Editor](../../tools/code-editor.md)
- **is changed by** [Plan Change](../../planning/plan-change.md)
- **has one** [Method Flow](flow/method-flow.md) — methods, properties with code and operators
- **makes many** [Member Use](flow/member-use.md) — the uses in its code
- **is used by** [Member Use](flow/member-use.md)
- **declares many** [Inner Function](flow/inner-function.md)
- **can be placed in** [Region](../region.md) — at most one

**Sources:** [Request 033](../../../../specs/033-architectural-shape-regions/request.md), [Request 015](../../../../specs/015-method-flow-diagram/request.md), [Request 012](../../../../specs/012-plans-on-the-map/request.md), [Request 007](../../../../specs/007-build-unit-code-map/request.md),
[Request 011](../../../../specs/011-jump-to-code/request.md),
`src/Core/VizArchitect.Core/Systems/CodeNode.cs`, `src/Core/VizArchitect.Domain.Common/`,
`src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs`,
`src/Adapters/VizArchitect.CodePort.Net/`,
`src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`
