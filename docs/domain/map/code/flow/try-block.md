# Try Block

A try block is a `try … catch … finally` in a method's code. It's a step of the
[Method Flow](method-flow.md), drawn as its own kind of node (not a [Decision](decision.md)), with a
branch for the normal path, one for each `catch`, and one for the `finally`, each holding the steps
written there. The [Language Adapter](../../../adapters/language-adapter.md) finds a try block in
the code; a planner can add one in a [Plan](../../../planning/plan.md).

**Also known as:** "Try block" in the desktop palette; `try-block` in the command-line app; a
`FlowStep` of kind `FlowNodeKind.TryBlock` in the code.

**Rules:**
- A try block's branches are its normal path (labeled "try"), each catch (labeled with what it
  catches) and the finally, in that order, each with the steps written in it.
- A try block a plan adds starts with only its "try" branch.

**Watch out:** a try block has branches like a [Decision](decision.md), but it isn't one: the
normal path always runs, a catch runs only when something goes wrong, and the finally always runs
last.

**In code:**

- **Domain** — a `FlowStep` of kind `FlowNodeKind.TryBlock`, with a `FlowBranch` per path
  (`src/Core/VizArchitect.Core/Systems/`). The C# adapter reads try blocks in
  `StatementSteps.Blocks.cs`, with labels from `FlowLabels`
  (`src/Adapters/VizArchitect.CodePort.Net/`).
- **Data** — a step of kind `TryBlock` in its member's `flow`, in the build unit's
  `code/<component-id>.<build-unit-id>.json` (`FlowStepFileDocument`, `FlowBranchFileDocument`,
  `src/Core/VizArchitect.Core/Storage/`).
- **UI** — a try node on the method flow level (`MapCanvas.Flows.cs`,
  `src/Apps/VizArchitect.App.Desktop/Map/`); "Try block" in the palette (`MapText`,
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`).
- **API** — a `FlowNodeDto` with `FlowBranchDto`s (`src/Core/VizArchitect.Core.Api/`); `try-block`
  in the command-line app.

**Related:**

- **is part of** [Method Flow](method-flow.md)
- **holds** [Member Use](member-use.md), [Decision](decision.md), [Loop](loop.md), Try Block,
  [Exit](exit.md) and [Inner Function](inner-function.md) — on its branches
- **is found by** [Language Adapter](../../../adapters/language-adapter.md)

**Sources:** [Request 015](../../../../../specs/015-method-flow-diagram/request.md),
`src/Core/VizArchitect.Core/Systems/FlowStep.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Flows.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.Blocks.cs`,
`src/Adapters/VizArchitect.CodePort.Net/FlowLabels.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`
