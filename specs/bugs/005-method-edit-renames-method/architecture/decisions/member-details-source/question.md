# D1: Where do a member's parameters and return type from the code come from?

## Decision (2026-12-16)

A. Read them from the code and save them.

## What this decision is solving

A member read from the code has to offer its parameters and return type for editing (request 1.1,
OQ1), and keep them when the planner leaves them alone (1.2). Today it has none: its parameter
types live only in its shown name and key.

| Today | Where |
|---|---|
| The C# reader builds a member with a name, key and spot, no details | `src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs:88-94` |
| The port's read node has no details | `src/Core/VizArchitect.CodePort/CodeNodeInfo.cs` |
| Core builds a read member without details | `src/Core/VizArchitect.Core/Generating/ReadMapping.cs:55-59` |
| A saved code node has no details | `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs:11-19`, `CodeFiles.cs:160-166` |
| The C# planning help builds names and keys only from the `parameters` and `returnType` details | `src/Adapters/VizArchitect.CodePort.Net/CSharpPlanningHelp.cs:69-101` |

## Fixed no matter which option

- The details use the planning help's own fields and format: `parameters` (one `type name` line per
  parameter, with `ref`/`out`/`in`/`params` and a default if written) and `returnType`.
- Map boxes carry each item's description and details to the apps (`CodeMapBox` → `CodeBoxDto`),
  so both apps start an edit from them. No app code changes.
- `OpenSystemApi.EditCodeNode` rebuilds a member's name and key only when the edit changes its name,
  kind or a detail.

## The question

> "Do members from the code get their parameters and return type by reading them from the code and
> saving them with it, or by working them out from the member's key when asked?"

## Why it matters

The plan compares an edit with the actual state field by field (`PlanEditor.FoldEdit`), so what the
actual member holds decides whether an edit back to the code drops the change (bug 006). Where the
details come from also decides what the planner sees: the key holds only parameter types, never
their names or the return type. `docs/conventions/service-architecture.md` and the Core module doc
keep reading code in the language adapter and saving what was read in the code files; both options
stay inside that.

## Options

| Option | File | Summary |
|---|---|---|
| A. Read and save | [read-from-code.md](read-from-code.md) | The C# reader writes each member's parameters and return type as details; Core saves them in the code file. |
| B. From the key | [from-key.md](from-key.md) | The planning help works out parameter types from a member's key whenever it's shown or edited; nothing new is saved. |

## Recommendation

**A.** Only the reader knows parameter names, defaults and return types, so only A can show the
member as written and let an edit typed back to the code match the code exactly, which also fixes
bug 006. B is better only if adding to the saved code files must be avoided; it shows types
without names and no return type.
