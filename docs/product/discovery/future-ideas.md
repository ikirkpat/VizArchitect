# VizArchitect — Future Ideas

Ideas for after v1, kept in one place so they don't get lost inside past decisions. Nothing here is
decided or scheduled. When an idea is picked up, it becomes a request under `specs/` and its row
here points to it.

Decisions these ideas come from live in [general.md](general.md) (Q-numbers) and
[design-notes.md](../design-notes.md) (D-numbers).

_Started 2026-12-04._

## New ideas

Ideas that came up after discovery. Some expand on an earlier decision; the last column says which.

| Idea | Why it matters | Where it came from |
|---|---|---|
| **Agent plan hook.** A Claude Code plugin or hook that, when the agent finishes planning, builds the plan in VizArchitect through the CLI and waits for the human to review it. | Today the agent has to be told to use the CLI. A hook makes review happen every time, without anyone remembering to ask. | Comparison with [Plannotator](https://plannotator.ai/), 2026-12-04. Plannotator hooks into the plan step of about ten agents. |
| **Send plan changes back to the agent.** When the human changes a plan in the desktop app, the app produces (or sends) the "I changed the plan" message, with what changed. | Step 5 of the README process is manual today: the human has to tell the agent and the agent has to go looking. | Comparison with Plannotator, 2026-12-04. Its "Send Feedback" exports structured feedback straight to the agent. |
| **Comments on a plan.** *Built.* Leave a comment on any node, on a group of selected nodes, or on a connection between nodes. | Reviewers can point at exactly what they mean on the map, instead of describing it somewhere else. The agent can read the comments through the CLI. | User request, 2026-12-04. Expands Q15, which left review comments out of v1. Built in [020](../../../specs/020-plan-comments/request.md) and [022](../../../specs/022-plan-comments-list/request.md). |
| **Export a plan as low-level tasks.** Turn a plan into an ordered list of small steps for the AI to follow while implementing (add this property, then add that method, then remove that one). | The agent builds exactly what was approved, one step at a time, and the human can check the list. | User request, 2026-12-04. Builds on the build spec export (Q2, Q39), which is in v1 scope but not built yet. Step 7 of the README process describes this. |
| **VS Code extension.** Ship VizArchitect as a VS Code extension, next to the desktop app. | Developers see the map and plans without leaving their editor, next to the code and the agent. | User request, 2026-12-04. Discovery already expected IDE extensions after v1 (Q44); this picks VS Code first. |
| **Measure where reading code takes time.** Time project load, compilation, and our own analysis on `sample_systems`. | Needed before any speed work, so we fix the slow part rather than guess. | Roslyn vs. Tree-sitter discussion, 2026-12-04. |
| **Faster code reading, keeping Roslyn.** Depending on what the measurements show: cache the loaded project, reuse one MSBuild workspace, or build the compilation without MSBuild. | MSBuild loading is likely the slowest part of a read (a guess, not yet measured). | Roslyn vs. Tree-sitter discussion, 2026-12-04. Tree-sitter was ruled out as a replacement: it can't tell which method a call goes to, and the adapter relies on that. |
| **Quick rough preview.** Optionally show types and members straight away from a fast syntax-only parse (for example Tree-sitter) while the full Roslyn read runs. | Makes opening a large codebase feel instant. | Roslyn vs. Tree-sitter discussion, 2026-12-04. Only worth it if the measurements show a real wait. |

## Deferred from discovery

Features discovery left for later. The linked decision has the full reasoning.

| Idea | Why it was left out of v1 | Source |
|---|---|---|
| **Logic dimension: planning inside a method.** *Built.* | Logic as flow or state diagrams came after v1. Method flows can now be viewed and planned, in the desktop app and with the CLI's `flow` commands. | Q37, Q38. Built in [015](../../../specs/015-method-flow-diagram/request.md). |
| **AI help with planning.** | v1 planning is click-and-drag only. | Q16 |
| **Systems spread across several repos** (more than one code location). | In v1, a system points to one code location. | Q7 |
| **Adapters for other languages** (for example TypeScript or Python). *TypeScript built; others not.* | .NET proves the idea first. Testing the zoom levels against a second language on paper would catch .NET ideas leaking into the product. | Q8, Q40, Risks. TypeScript built in [023](../../../specs/023-typescript-adapter/request.md). |
| **F# and VB support.** | C# only for now, in this adapter or as separate ones. | D2.2 |
| **Set up a whole system from a `.sln`.** | A component's entry point is a `.csproj` only. A system-level helper could use the `.sln`. | D2.3 |
| **Loading outside adapters** (plug-ins). | v1 ships with the .NET adapter built in. | D3.2 |
| **Saving box positions** after the user drags boxes around. | Needs storage in the system folder, survival through refreshes, and a rule for hand-placed vs. automatic positions. | D5.8 |
