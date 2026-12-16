# Loop

A loop is a part of a method's code that repeats: a `for`, `foreach`, `while` or `do` loop, or in
TypeScript a `for … of`, a `for … in`, or a call to an array's iterating method (such as `map` or
`forEach`) with a callback, which holds the callback's steps. It's a
step of the [Method Flow](method-flow.md), labeled with its condition (or, for a `foreach`, what it
goes through), holding the steps inside it on one branch that fans out from it. The
[Language Adapter](../../../adapters/language-adapter.md) finds a loop in the code; a planner can
add one in a [Plan](../../../planning/plan.md).

**Also known as:** "Loop" in the desktop palette; `loop` in the command-line app; a `FlowStep` of
kind `FlowNodeKind.Loop` in the code.

**Rules:**
- A loop has one branch, holding the steps that repeat.
- A `for` loop's set-up runs once, before the loop; its condition, body and step run each time
  round, so they're inside it. A `for` with no condition is labeled as such.
- A `foreach` is labeled with its header as written, such as "string sku in skus"; so are
  TypeScript's `for … of` and `for … in`, such as "const item of items".
- A call to an array iterating method with a callback is labeled with the callback's parameters
  and the array, such as "item of items", and holds the callback's steps.
- A loop a plan adds starts with one empty branch.

**In code:**

- **Domain** — a `FlowStep` of kind `FlowNodeKind.Loop`, its condition in `Text` and its body as
  one `FlowBranch` (`src/Core/VizArchitect.Core/Systems/`). The C# adapter reads loops in
  `StatementSteps.Blocks.cs`, with labels from `FlowLabels`
  (`src/Adapters/VizArchitect.CodePort.Net/`).
- **Data** — a step of kind `Loop` in its member's `flow`, in the build unit's
  `code/<component-id>.<build-unit-id>.json` (`FlowStepFileDocument`,
  `src/Core/VizArchitect.Core/Storage/FlowStepFileDocument.cs`).
- **UI** — a loop node on the method flow level (`MapCanvas.Flows.cs`,
  `src/Apps/VizArchitect.App.Desktop/Map/`); "Loop" in the palette (`MapText`,
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`).
- **API** — a `FlowNodeDto` (`src/Core/VizArchitect.Core.Api/FlowNodeDto.cs`); `loop` in the
  command-line app.

**Related:**

- **is part of** [Method Flow](method-flow.md)
- **holds** [Member Use](member-use.md), [Decision](decision.md), Loop,
  [Try Block](try-block.md), [Exit](exit.md) and [Inner Function](inner-function.md) — the steps
  that repeat
- **is found by** [Language Adapter](../../../adapters/language-adapter.md)

**Sources:** [Request 015](../../../../../specs/015-method-flow-diagram/request.md),
`src/Core/VizArchitect.Core/Systems/FlowStep.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Flows.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.Blocks.cs`,
`src/Adapters/VizArchitect.CodePort.Net/FlowLabels.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`
