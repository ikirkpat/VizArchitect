# Method Flow

A method flow is what happens when a method, a property with code behind it, an operator, or a
TypeScript module's exported function or constant holding a function runs.
The architect sees it by scoping into that [Member](../member.md): the member sits at the top, and
its steps fan out below it, left to right in the order the code is written. The steps are its
[Member Uses](member-use.md), [Decisions](decision.md), [Loops](loop.md),
[Try Blocks](try-block.md), [Exits](exit.md) and [Inner Functions](inner-function.md). Each used
member of the system expands into its own flow, with no depth limit, until it reaches a member in
an [External Package](../../external-package.md) (a leaf) or a member already further up the same
path (drawn as an arrow back to it). The [Language Adapter](../../../adapters/language-adapter.md)
reads it from the code when the [Build Unit](../../build-unit.md) is generated or refreshed, and a
[Plan](../../../planning/plan.md) can change it.

**Also known as:** "method flow level" in the desktop app; `flow` in the command-line app
(`flow show`, `flow add`, `flow edit`, `flow move`, `flow remove`, `flow revert`). `MethodFlow` in
the domain code, `CodeFlowInfo` from the adapter. The request's sketch calls it a "method flow
diagram".

**Rules:**
- Only a method, a property with code behind its getter or setter, an operator, or a module's
  exported function or constant holding a function has a method flow. Interface, abstract and external methods, constructors, plain properties, fields and events
  have none. Trying to scope into one says why instead ("This member has no method flow: only
  methods, properties with code and operators have one.").
- A member's method flow is read only when its build unit is generated or refreshed. A build unit
  last read before method flows were added, or saved before each flow was kept in its own file,
  must be refreshed first ("Refresh this build unit to see its method flows.").
- A method flow is kept in its own file and names the members it uses; it never holds a copy of
  their flows.
- A member a plan adds gets an empty method flow while that plan is open, and can be scoped into
  and built from empty.
- Steps are kept in the order the code is written. A decision, loop, try block or inner function
  holds the steps inside it, one list per branch; branches never join back up, so steps written
  after a decision are its siblings, to its right.
- Every member use is drawn, so a member used three times appears three times.
- A used member of the open system with a flow of its own expands into it, with no depth limit. A
  member already further up the same path is drawn as an arrow back to that earlier copy instead.
  A member in an external package is always a leaf.
- A use of an interface or overridable member is drawn as a decision with a branch per member it
  could end up in: the member itself first, if it has code, then each implementation the system
  knows of. With none known, it's an ordinary use.
- Uses of the platform's own libraries are hidden unless View → Show Platform Libraries is on.
- Each used member is drawn inside a class box for its [Type](../type.md), labeled
  "Build unit › Namespace.Type" (or the external package and version in place of the build unit).
  Uses of the same type one after another share a box; a use of another type between them splits
  it, but a decision, loop, try block or exit doesn't. Members of the scoped member's own type get
  no box.
- The flow starts with only the scoped member's own steps open, including the steps inside its
  decisions, loops, try blocks and inner functions; each member it uses starts collapsed. The
  architect can open and collapse any node's branches by hand; what's opened and collapsed is kept
  while the system is open.
- Double-clicking a class box of the system's own type scopes to that type's level, as on the
  other levels of the map. An external type's class box can't be scoped into; double-clicking it
  says why.
- Selecting any node highlights every copy of that same node drawn now (every use of a member, the
  arrow back to it and the top; the same step wherever its member is expanded; every class box of a
  type), and only those. Selecting a member doesn't highlight its type's class boxes.
- Every node can be opened in the [code editor](../../../tools/code-editor.md): a type or member at
  the line where it's declared, a step at the line where it's written.
- It can be changed only while a plan is open; with no plan open, it's read-only. A plan can add,
  change, move and remove steps. A step's place is its parent step, which branch of it, and the
  step it comes after. A step's kind can't change. A step can only move within its own member's
  flow, and never inside itself.
- A change to a method flow counts as a change to its member: the member is modified and its type
  is listed as modified. A removed step stays drawn, in red.
- In a plan, adding or removing a member use that changes whether the member uses another adds or
  removes the matching "calls" [Integration](../../../integration/integration.md).
- The command-line app reports any method flow the desktop app can show, and changes one in a plan
  the same way, saving straight away.

**Watch out:** a method flow isn't a level below the member on the map. The member is still the
lowest level of the map; the method flow is a separate view of what its code does. Its member uses
aren't "calls" links either: see [Member Use](member-use.md).

**In code:**

- **Domain** — `MethodFlow`, `FlowStep`, `FlowBranch` and `FlowStepPlace`
  (`src/Core/VizArchitect.Core/Systems/`), held on the member's `CodeNode.Flow`, and changed in a
  plan by `SoftwareSystem.Flows.cs`; `FlowNodeKind`
  (`src/Core/VizArchitect.Domain.Common/FlowNodeKind.cs`). It's worked out for drawing by
  `MethodFlowBuilder` into a `MethodFlowTree`, with `ImplementationFinder`, `ClassBoxRuns` and
  `FlowCopyKeys` (`src/Core/VizArchitect.Core/Flows/`). Whether a build unit was read since flows
  were is `BuildUnitCode.HasFlows` (`src/Core/VizArchitect.Core/Systems/BuildUnitCode.cs`). The C#
  adapter reads it with `FlowReader` and `StatementSteps` into `CodeFlowInfo`
  (`src/Adapters/VizArchitect.CodePort.Net/`, `src/Core/VizArchitect.CodePort/CodeFlowInfo.cs`).
  A plan's flow changes are `FlowStepEntry`
  (`src/Core/VizArchitect.Core/Planning/Entries/FlowStepEntry.cs`).
- **Data** — its own file, `flows/<component-id>.<build-unit-id>/<Type>.<Member>-<hash>.json`,
  named by `FlowFileNames` (`FlowFileDocument`, `FlowStepFileDocument`, `FlowBranchFileDocument`,
  `src/Core/VizArchitect.Core/Storage/`); the build unit's code file says it has flow files
  (`hasFlowFiles`).
- **UI** — the method flow level (`MethodFlowLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/MethodFlowLevelViewModel.cs`), laid out by
  `FlowTreeLayout` and drawn by `MapCanvas.Flows.cs` (`src/Apps/VizArchitect.App.Desktop/Map/`);
  under a plan, steps are dropped from the palette, moved, edited in the details panel and removed
  with Remove Step.
- **API** — `IOpenSystem.MethodFlowFor` returning `MethodFlowDto`, and `AddFlowStep`,
  `EditFlowStep`, `MoveFlowStep` and `RemoveFlowStep` (`src/Core/VizArchitect.Core.Api/`); the
  command-line app's `flow` group (`src/Apps/VizArchitect.App.Cli/Commands/FlowCommands.cs`,
  `src/Apps/VizArchitect.App.Cli/Output/FlowOutput.cs`).

**Related:**

- **belongs to** [Member](../member.md) — a method, property with code or operator has one
- **has many** [Member Use](member-use.md)
- **has many** [Decision](decision.md)
- **has many** [Loop](loop.md)
- **has many** [Try Block](try-block.md)
- **has many** [Exit](exit.md)
- **has many** [Inner Function](inner-function.md)
- **shows** [Type](../type.md) — as a class box around its used members
- **shows** [External Package](../../external-package.md) — its members are leaves
- **is changed by** [Plan Change](../../../planning/plan-change.md)
- **is opened in** [Code Editor](../../../tools/code-editor.md) — each node, at its line

**Sources:** [Request 015](../../../../../specs/015-method-flow-diagram/request.md),
[Request 020](../../../../../specs/020-split-method-flow-files/request.md),
`src/Core/VizArchitect.Core/Storage/FlowFileNames.cs`,
`src/Core/VizArchitect.Core/Systems/MethodFlow.cs`, `src/Core/VizArchitect.Core/Systems/FlowStep.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Flows.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs`,
`src/Core/VizArchitect.Core/Flows/`, `src/Core/VizArchitect.Core/Planning/PlanEditor.cs`,
`src/Core/VizArchitect.Core/Planning/Entries/FlowStepEntry.cs`,
`src/Core/VizArchitect.Domain.Common/FlowNodeKind.cs`, `src/Adapters/VizArchitect.CodePort.Net/`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MethodFlowLevelViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`,
`src/Apps/VizArchitect.App.Cli/Commands/FlowCommands.cs`
