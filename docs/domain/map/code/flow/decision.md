# Decision

A decision is a spot in a method's code where it picks one of several paths: one whole
`if … else if … else` chain, a `switch` (statement or expression), a `?:`, a `?.`, a `??` or a
`??=`. It's a step of the [Method Flow](method-flow.md), labeled with its condition as written, with
a branch per condition plus the `else` or default, each holding the steps on that path. A call to
an interface or overridable member is also drawn as a decision, with a branch per member the call
could end up in. The [Language Adapter](../../../adapters/language-adapter.md) finds a decision in
the code; a planner can add one in a [Plan](../../../planning/plan.md).

**Also known as:** "Decision" in the desktop palette; `decision` in the command-line app; a
`FlowStep` of kind `FlowNodeKind.Decision` in the code. Drawn as a diamond.

**Rules:**
- A decision always has its condition ("A decision needs its condition.").
- A whole `if … else if … else` chain is one decision, not one per `if`. Its conditions are worked
  out before it, so the member uses in them come before the decision.
- `&&` and `||` aren't decisions, except inside TypeScript JSX, where `{a && <X />}` and
  `{a || <X />}` are: the right side shows only when `a` holds (for `&&`) or doesn't (for `||`).
- A `?.` runs the rest when the value isn't null; a `??` or `??=` runs the rest when it is null.
- A `switch` section's closing `break` only leaves the switch, so it isn't an [Exit](exit.md).
- Branches are labeled with their condition, or "else" (or the default) for the last one, and never
  join back up: steps written after the decision are its siblings, to its right.
- A call to an interface or overridable member is drawn as a decision with a branch per member it
  could end up in, each labeled with its type: the member itself first, if it has code, then each
  implementation the system knows of, through "implements" and "inherits" links. With none known,
  it's an ordinary [Member Use](member-use.md).
- A decision a plan adds starts with a branch for its condition and an "else" branch.

**Watch out:** a decision over implementations isn't written in the code as a decision. It's a
[Member Use](member-use.md) in the code and in the saved flow; it's only drawn as a decision when
the flow is shown, from the implementations the system knows of at that time.

**In code:**

- **Domain** — a `FlowStep` of kind `FlowNodeKind.Decision`, its condition in `Text` and a
  `FlowBranch` per branch (`src/Core/VizArchitect.Core/Systems/`); a decision over
  implementations is made by `MethodFlowBuilder` with `ImplementationFinder`
  (`src/Core/VizArchitect.Core/Flows/`). The C# adapter reads decisions in
  `StatementSteps.Decisions.cs`, with labels from `FlowLabels`
  (`src/Adapters/VizArchitect.CodePort.Net/`).
- **Data** — a step of kind `Decision` in its member's `flow`, in the build unit's
  `code/<component-id>.<build-unit-id>.json` (`FlowStepFileDocument`, `FlowBranchFileDocument`,
  `src/Core/VizArchitect.Core/Storage/`).
- **UI** — a diamond on the method flow level (`MapCanvas.Flows.cs`,
  `src/Apps/VizArchitect.App.Desktop/Map/`); "Decision" in the palette, its condition edited as
  "Condition or keyword" in the details panel (`MapText`,
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`).
- **API** — a `FlowNodeDto` with `FlowBranchDto`s (`src/Core/VizArchitect.Core.Api/`); `decision`
  in the command-line app.

**Related:**

- **is part of** [Method Flow](method-flow.md)
- **holds** [Member Use](member-use.md), [Decision](decision.md), [Loop](loop.md),
  [Try Block](try-block.md), [Exit](exit.md) and [Inner Function](inner-function.md) — on its
  branches
- **is found by** [Language Adapter](../../../adapters/language-adapter.md)

**Sources:** [Request 015](../../../../../specs/015-method-flow-diagram/request.md),
`src/Core/VizArchitect.Core/Systems/FlowStep.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Flows.cs`,
`src/Core/VizArchitect.Core/Flows/MethodFlowBuilder.cs`,
`src/Core/VizArchitect.Core/Flows/ImplementationFinder.cs`,
`src/Adapters/VizArchitect.CodePort.Net/StatementSteps.Decisions.cs`,
`src/Adapters/VizArchitect.CodePort.Net/FlowLabels.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`
