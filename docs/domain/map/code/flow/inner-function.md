# Inner Function

An inner function is a lambda, a local function or a query expression written inside a member's
code, or in TypeScript an arrow function or a function expression. A callback passed to an array
iterating method isn't one; its [Loop](loop.md) holds its steps. It's shown only in a [Method Flow](method-flow.md), as a member of the [Type](../type.md) it's
written in, named with its declaring [Member](../member.md) as a prefix, such as
"Place › lambda 1", "Place › Measure" or "Place › query 1". Its own steps are read like a method's
and fan out from it. The [Language Adapter](../../../adapters/language-adapter.md) finds it in the
code.

**Also known as:** `inner-function` in the command-line app; a `FlowStep` of kind
`FlowNodeKind.InnerFunction` in the code.

**Rules:**
- It's named after the member that declares it, past any lambdas or local functions holding it,
  then "lambda" or "query" with a number, or the local function's own name. Lambdas and queries are
  counted in the order they're written in that member, so the same code gives the same names.
- A lambda is placed under the call it's passed to. A local function is read where it's called,
  not where it's written.
- Its steps are held on one branch and read like a method's.
- In the flow it counts as a member of the type it's written in: it sits in that type's class box,
  or in none when that's the scoped member's own type.
- It isn't a member of the map: it isn't shown on code levels and has no "calls" links.
- One a plan adds starts with one empty branch.

**Watch out:** an inner function is drawn like a [Member](../member.md) inside a class box, but it
isn't one. It exists only in method flows.

**In code:**

- **Domain** — a `FlowStep` of kind `FlowNodeKind.InnerFunction`, its name in `Name` and its steps
  in one `FlowBranch` (`src/Core/VizArchitect.Core/Systems/`); placed in class boxes by
  `ClassBoxRuns` (`src/Core/VizArchitect.Core/Flows/ClassBoxRuns.cs`). The C# adapter reads it in
  `StatementSteps.Uses.cs` and names it with `InnerFunctions`
  (`src/Adapters/VizArchitect.CodePort.Net/`).
- **Data** — a step of kind `InnerFunction` in its declaring member's `flow`, in the build unit's
  `code/<component-id>.<build-unit-id>.json` (`FlowStepFileDocument`,
  `src/Core/VizArchitect.Core/Storage/FlowStepFileDocument.cs`).
- **UI** — a member-like node on the method flow level (`MapCanvas.Flows.cs`,
  `src/Apps/VizArchitect.App.Desktop/Map/`).
- **API** — a `FlowNodeDto` (`src/Core/VizArchitect.Core.Api/FlowNodeDto.cs`); `inner-function` in
  the command-line app (`src/Apps/VizArchitect.App.Cli/Output/FlowKindText.cs`).

**Related:**

- **is part of** [Method Flow](method-flow.md)
- **belongs to** [Type](../type.md) — the one it's written in, in method flows only
- **is declared by** [Member](../member.md)
- **holds** [Member Use](member-use.md), [Decision](decision.md), [Loop](loop.md),
  [Try Block](try-block.md), [Exit](exit.md) and Inner Function — its own steps
- **is found by** [Language Adapter](../../../adapters/language-adapter.md)

**Sources:** [Request 015](../../../../../specs/015-method-flow-diagram/request.md),
`src/Core/VizArchitect.Core/Systems/FlowStep.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Flows.cs`,
`src/Core/VizArchitect.Core/Flows/ClassBoxRuns.cs`,
`src/Adapters/VizArchitect.CodePort.Net/InnerFunctions.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.Uses.cs`,
`src/Apps/VizArchitect.App.Cli/Output/FlowKindText.cs`
