# Member Use

A member use is one spot in a method's code where it uses another [Member](../member.md): it calls
a method or operator, creates an object, or reads or writes a property, field or event. It's a step
of the using member's [Method Flow](method-flow.md), kept in the order it's written, with the line
it's on. The [Language Adapter](../../../adapters/language-adapter.md) finds it when the
[Build Unit](../../build-unit.md) is generated or refreshed, and a planner can add, change, move or
remove one in a [Plan](../../../planning/plan.md). In the flow it's drawn as a node for the used
member, inside a class box for that member's [Type](../type.md), and expands into the used member's
own flow.

**Also known as:** "code reference" in the request; "Member use" in the desktop palette;
`member-use` in the command-line app; a `FlowStep` of kind `FlowNodeKind.MemberUse` in the code.

**Rules:**
- A member use always names the member it uses ("A member use needs the member it uses.").
- Rendering a component in TypeScript JSX (`<StudentList />`) is a use of it.
- Only uses of public and internal members are noted as member uses, including members in other
  build units and external packages. A private or protected helper isn't a member use: its own steps are put in line
  where it's called, as if written there.
- Uses are kept in the order they're written; for a call, what it's called on comes first, then the
  member it calls, then its arguments. Lambdas passed to a call are placed under it, as
  [Inner Functions](inner-function.md).
- There may be many member uses between the same two members, and each is drawn.
- A use of a member in an [External Package](../../external-package.md) is a leaf: the package's
  code isn't read. A use of the platform's own libraries is hidden unless View → Show Platform
  Libraries is on.
- A use of a member already further up the same path is drawn as an arrow back to it.
- A use of an interface or overridable member is drawn as a [Decision](decision.md) over the
  members it could end up in.
- A use is opened in the code editor at the line where it's written. A planned use has no line
  until it's written.
- In a plan, the planner picks the member a use uses by searching the whole system. Adding a
  method's first use of a member adds a planned "calls"
  [Integration](../../../integration/integration.md) between them; removing its last use removes
  it.
- When a plan moves the member a member use uses, the member use follows it to its new place.
- Under a plan, a member use of a removed member is removed with it, and one of a member whose
  signature changes is marked modified; both follow the member's change.

**Watch out:** a member use isn't a "calls" [Integration](../../../integration/integration.md). A
"calls" link says one member uses another, once, however many times, and rolls up to higher levels
of the map. A member use is one spot in the code, in order, and there may be many between the same
two members. It also isn't the "reference" source point or the "references" roll-up pattern, even
though the request calls it a "code reference". The adapter counts the same uses for both, so they
agree.

**In code:**

- **Domain** — a `FlowStep` of kind `FlowNodeKind.MemberUse` whose `Uses` is the used member
  (`src/Core/VizArchitect.Core/Systems/FlowStep.cs`); counted by `FlowUses`
  (`src/Core/VizArchitect.Core/Flows/FlowUses.cs`) so `PlanEditor`
  (`src/Core/VizArchitect.Core/Planning/PlanEditor.cs`) can keep "calls" links in step. The C#
  adapter finds it with `UsedMembers` and `StatementSteps.Uses.cs`, putting hidden helpers in line
  with `HelperInliner` (`src/Adapters/VizArchitect.CodePort.Net/`).
- **Data** — a step of kind `MemberUse` in its member's `flow`, in the build unit's
  `code/<component-id>.<build-unit-id>.json` (`FlowStepFileDocument`,
  `src/Core/VizArchitect.Core/Storage/FlowStepFileDocument.cs`).
- **UI** — a member node on the method flow level (`MethodFlowLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/MethodFlowLevelViewModel.cs`); "Member use" in the
  palette, with the used member picked by `FlowUsesPicker`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/FlowUsesPicker.cs`).
- **API** — a `FlowNodeDto` (`src/Core/VizArchitect.Core.Api/FlowNodeDto.cs`); `member-use` with
  `--uses` in the command-line app (`src/Apps/VizArchitect.App.Cli/Commands/FlowCommands.cs`).

**Related:**

- **is part of** [Method Flow](method-flow.md)
- **is made by** [Member](../member.md) — the member whose code it's in
- **uses** [Member](../member.md) — one member
- **keeps in step** [Integration](../../../integration/integration.md) — in a plan, for "calls"
  links
- **is found by** [Language Adapter](../../../adapters/language-adapter.md)

**Sources:** [Request 015](../../../../../specs/015-method-flow-diagram/request.md),
`src/Core/VizArchitect.Core/Systems/FlowStep.cs`, `src/Core/VizArchitect.Core/Flows/FlowUses.cs`,
`src/Core/VizArchitect.Core/Flows/MethodFlowBuilder.cs`,
`src/Core/VizArchitect.Core/Planning/PlanEditor.cs`,
`src/Adapters/VizArchitect.CodePort.Net/UsedMembers.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.Uses.cs`,
`src/Adapters/VizArchitect.CodePort.Net/HelperInliner.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/FlowUsesPicker.cs`,
`src/Apps/VizArchitect.App.Cli/Commands/FlowCommands.cs`
