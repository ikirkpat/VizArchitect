# D5: How does the desktop tell Core which nodes of a method flow are open?

## Decision (2026-12-04)

Decided: A. Opened and collapsed lists.

## What this decision is solving

A flow now starts with only the scoped method's own steps open (request 3.9). Each used method,
property with code or operator starts collapsed. Its own steps stay hidden until the architect
opens it. The architect can still collapse any branch by hand. Today the desktop sends only the
paths it has collapsed, and everything else is open.

| Today | Where |
|---|---|
| The request carries `Collapsed` paths only; anything not listed is open | `src/Core/VizArchitect.Core.Api/MethodFlowRequest.cs:12` |
| The builder expands every used member's whole flow, then cuts off collapsed children afterwards | `src/Core/VizArchitect.Core/Flows/MethodFlowBuilder.cs:135`, `:215` |
| The flow level keeps one `collapsed` set and flips a path in it | `src/Apps/VizArchitect.App.Desktop/ViewModels/MethodFlowLevelViewModel.cs:30`, `:133` |
| The command-line app and the code level's "why no flow" check ask with no collapsed paths | `src/Apps/VizArchitect.App.Cli/Commands/FlowCommands.cs:69`, `:219`; `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs:286` |

## Fixed whatever is picked

- Core decides what starts open, since levels don't work out which nodes show
  (`docs/architecture/components/vizarchitect-app-desktop/conventions.md`).
- A used member below the top starts with **its own flow** hidden. Inner functions passed to it
  are written in the scoped method, so they still show under it. Decisions, loops and try blocks
  in the scoped method start open.
- The builder stops building under a closed node, instead of building everything and cutting it
  off afterwards. This keeps a large method's first read small.
- `flow show` in the command-line app still prints the whole flow.
- Open and closed paths are screen state. They're kept per flow level while the system is open
  (OQ31) and never saved.

## The question

> "Does the flow request list the opened and the collapsed paths separately, or one set of paths
> flipped from where they start?"

## Why it matters

The [Core.Api module doc](../../../../../docs/architecture/modules/VizArchitect.Core.Api.md) wants
DTOs that carry only what screens need. Code Style asks for plain, explicit code over clever
constructs ("Don't get fancy"). Both apps and the "why no flow" check build this request.

## Options

| Option | File | Summary |
|---|---|---|
| A. Opened and collapsed lists | [opened-and-collapsed.md](opened-and-collapsed.md) | The request gets `Opened` next to `Collapsed`, plus `OpensUsedMembers` for the command-line app's whole flow. |
| B. One flipped list | [flipped.md](flipped.md) | `Collapsed` becomes `Flipped`: each path listed is the opposite of how it starts. Plus `OpensUsedMembers`. |

## Recommendation

**A.** Each list says one plain thing, so the builder's rule reads directly: a path in `Collapsed`
is closed, and a used member is open only when it's in `Opened`. The flow level's toggle is easy
to follow too. B is a little smaller, but "flipped from its start" is a hidden rule that every
caller has to know. B is better only if more kinds of node gain their own starting state later.
