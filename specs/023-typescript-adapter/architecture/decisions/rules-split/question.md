# D5: Which side applies the reading rules, Node or .NET?

## Decision (2026-12-16)

Decided: **Node writes the port's records** ([node-writes-records.md](node-writes-records.md)).
Asked whether raw facts would read faster: no, a bit slower, since both options make the same
type-checker calls and raw facts adds a large JSON round trip on top.

## What this decision is solving

The request has many reading rules: what's public, modules, re-exports, JSX as calls, array
methods as loops, helpers in line, keys, labels, and so on. With a Node reader (D2), those rules can
live in the Node code, or Node can hand raw facts to .NET and the rules live in C#.

| Today | Where |
|---|---|
| The C# adapter applies every rule next to the compiler that knows the code | `src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`, `CallFinder.cs`, `FlowReader.cs` |
| The port's records are language-neutral and positional | `src/Core/VizArchitect.CodePort/CodeReadResult.cs:14` |
| Keys are the adapter's own; only it reads them | `docs/architecture/modules/VizArchitect.CodePort.md` ("Results are language-neutral records") |

## Fixed no matter which option

- Core sees only `CodeReadResult`; Core decides everything about the system.
- The .NET side owns path checks, starting Node, problem texts, progress and `TypeScriptPlanningHelp`.

## The question

> "Does the Node reader write the port's records directly (nodes, links, flows), or raw facts that
> C# turns into them?"

## Why it matters

The [CodePort.Net module doc](../../../../../docs/architecture/modules/VizArchitect.CodePort.Net.md)
keeps each rule in a small class next to the compiler. A rule needs the type checker to answer
"what does this call point to?", and the checker only lives in Node. Splitting the rules means
shipping a lot of raw data across the process line.

## Options

| Option | File | Summary |
|---|---|---|
| Node writes the port's records | [node-writes-records.md](node-writes-records.md) | Node applies every rule and writes JSON matching `CodeReadResult`; .NET only deserializes. |
| Node writes raw facts | [node-writes-facts.md](node-writes-facts.md) | Node writes declarations and resolved references; C# applies the rules. |

## Recommendation

**Node writes the port's records.** Every rule needs the type checker, and keeping each rule beside
it mirrors the C# adapter. The .NET side stays thin and easy to test. Raw facts would be the better
choice only if we wanted the rules unit-tested in C# with the existing test tools, at the cost of a
much bigger, harder protocol.
