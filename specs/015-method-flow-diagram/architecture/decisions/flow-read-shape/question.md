# D2: How do the desktop and command-line apps ask Core for a method flow?

## Decision (2026-12-03)

Decided: A. Its own read.

## What this decision is solving

Scoping into a method needs Core to work out the whole tree: expand every used method, stop at
arrows back, turn interface calls into decisions over implementations, hide platform libraries,
group uses into class boxes, give every node a copy key for highlighting, and apply an open plan.
Both apps must get the same answer.

| Today | Where |
|---|---|
| A code level is asked for with `CodeMapFor(CodeMapRequest)` and comes back as flat boxes and lines | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:83`, `CodeMapRequest.cs`, `CodeMapDto` |
| A scope is a component, the system, or a box | `src/Core/VizArchitect.Core.Api/CodeScopeRef.cs` |
| Core works out what a level shows; levels don't | `docs/architecture/components/vizarchitect-app-desktop/conventions.md` ("Levels don't work out roll-ups or which nodes show; Core does") |

## Fixed whatever is picked

- Core does all the working out, in a new `Flows/` folder (`MethodFlowBuilder`), from the
  `ReadSnapshot`, so it's safe from any thread like `CodeMapFor`.
- The app sends what's collapsed (by node path) and the platform-libraries choice.
- The desktop lays the tree out and draws it; the command-line app prints it.

## The question

> "Is a method flow its own read with a tree-shaped answer, or another scope of `CodeMapFor`?"

## Why it matters

[VizArchitect.Core.Api](../../../../../docs/architecture/modules/VizArchitect.Core.Api.md) wants one
method per user action and DTOs that carry only what screens need. Code Style asks to reuse what's
there (DRY). A flow is a tree with copies, branches with labels, class boxes that wrap runs of
siblings and arrows back. A code map is a flat set of boxes with nested children and rolled-up
lines. Picking the shape decides how much of `CodeMapDto` and the code level would bend.

## Options

| Option | File | Summary |
|---|---|---|
| A. Its own read | [own-read.md](own-read.md) | `MethodFlowFor(MethodFlowRequest)` returns `MethodFlowDto`, a tree of `FlowNodeDto` with branches, class boxes and copy keys. |
| B. A scope of `CodeMapFor` | [code-map-scope.md](code-map-scope.md) | `CodeScopeRef.ForFlow(member)`; `CodeMapDto` gains flow box kinds, copy keys, branch labels and arrows back as lines. |

## Recommendation

**A.** The flow's shape (branches, runs of siblings in one class box, copies, arrows back) doesn't
fit boxes and rolled-up lines without changing what every code level gets back. Its own read keeps
`CodeMapDto` as it is, and gives the command-line app a tree it can print as-is. B is better only
if the desktop should reuse `CodeLevelViewModel` almost untouched. It can't, since layout and
editing differ anyway.
