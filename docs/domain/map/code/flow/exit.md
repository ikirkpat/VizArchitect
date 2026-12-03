# Exit

An exit is a spot where a method's code leaves early, through `return`, `throw` or `break`. It's a
step of the [Method Flow](method-flow.md), drawn as an end node labeled with its keyword, and has
nothing below it. The [Language Adapter](../../../adapters/language-adapter.md) finds an exit in the
code; a planner can add one in a [Plan](../../../planning/plan.md).

**Also known as:** "Exit" in the desktop palette; `exit` in the command-line app; a `FlowStep` of
kind `FlowNodeKind.Exit` in the code.

**Rules:**
- An exit is a `return`, a `throw` (statement or expression) or a `break`, labeled with that
  keyword.
- An exit holds no steps. What's handed back or thrown is worked out before the member leaves, so
  any member uses in it come before the exit.
- The `break` that ends a `switch` section isn't an exit: it only leaves the switch.

**In code:**

- **Domain** — a `FlowStep` of kind `FlowNodeKind.Exit`, its keyword in `Text`
  (`src/Core/VizArchitect.Core/Systems/FlowStep.cs`, `FlowStep.ForExit`). The C# adapter reads exits
  in `StatementSteps.Blocks.cs`, with keywords from `FlowLabels`
  (`src/Adapters/VizArchitect.CodePort.Net/`).
- **Data** — a step of kind `Exit` in its member's `flow`, in the build unit's
  `code/<component-id>.<build-unit-id>.json` (`FlowStepFileDocument`,
  `src/Core/VizArchitect.Core/Storage/FlowStepFileDocument.cs`).
- **UI** — an end node on the method flow level (`MapCanvas.Flows.cs`,
  `src/Apps/VizArchitect.App.Desktop/Map/`); "Exit" in the palette, its keyword edited as
  "Condition or keyword" in the details panel (`MapText`,
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`).
- **API** — a `FlowNodeDto` (`src/Core/VizArchitect.Core.Api/FlowNodeDto.cs`); `exit` in the
  command-line app.

**Related:**

- **is part of** [Method Flow](method-flow.md)
- **is found by** [Language Adapter](../../../adapters/language-adapter.md)

**Sources:** [Request 015](../../../../../specs/015-method-flow-diagram/request.md),
`src/Core/VizArchitect.Core/Systems/FlowStep.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.Blocks.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.Decisions.cs`,
`src/Adapters/VizArchitect.CodePort.Net/FlowLabels.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`
