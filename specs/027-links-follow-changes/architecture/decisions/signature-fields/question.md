# D2: How does Core know which member fields are its signature?

## Decision (2026-12-15)

Decided: **B. The adapter says** ([adapter-flag.md](adapter-flag.md)). The help reaches the open
plan's `PlannedSystem` through `OpenSystemPorts.PlanningHelp`, as that write-up's changes table
now says.

## What this decision is solving

Only a change to a member's name, kind, parameters or return type marks its links, callers and
flow steps (request Q3). Core has to tell those fields apart from the rest of a member's change.

| What | Where |
|---|---|
| A member's plan fields: `id`, `name`, `description`, `kindLabel`, `parent`, owner fields, and `detail.<name>` per detail | `src/Core/VizArchitect.Core/Planning/PlanFields.cs`, `Planning/Entries/CodeNodeEntry.cs:30` |
| Detail fields are defined by the language adapter, not Core | `src/Core/VizArchitect.CodePort/CodeDetailField.cs`, `CodeKindHelp.cs` |
| C#'s member details are exactly `parameters` and `returnType` | `src/Adapters/VizArchitect.CodePort.Net/CSharpPlanningHelp.cs:22` |
| A member's key (`id`) is worked out from its name, parameters and return type | `CSharpPlanningHelp.KeyFor` |

## Fixed no matter which option

- `name`, `id` and `kindLabel` count. `description`, `parent` and the owner fields (a move) don't.
- Whatever counts is used by `ChangeFollowers` (D1) the same way.

## The question

> "Does Core treat every member detail field as part of the signature, or does the language
> adapter say which detail fields are?"

## Why it matters

Core is language-neutral; the adapter owns what details a member has
([CodePort module doc](../../../../../docs/architecture/modules/VizArchitect.CodePort.md)). Today the
only adapter's member details are all signature parts, so both options give the same result now.
They differ only for a future adapter that adds a member detail that isn't signature. Both follow
the conventions.

## Options

| Option | File | Summary |
|---|---|---|
| A. Every member detail counts | [core-rule.md](core-rule.md) | `PlanFields.IsSignatureField`: `id`, `name`, `kindLabel`, or any `detail.` field. No port change. |
| B. The adapter says | [adapter-flag.md](adapter-flag.md) | `CodeDetailField` gains `IsSignature`; `ChangeFollowers` asks the build unit's `ICodePlanningHelp` (through `PlanningHelpFinder`). |

## Recommendation

**A.** It's one line of Core, needs no port change, and gives the right answer for every adapter
that exists. Switch to B the day an adapter adds a member detail that isn't part of the signature
(for example, attributes or doc tags).
