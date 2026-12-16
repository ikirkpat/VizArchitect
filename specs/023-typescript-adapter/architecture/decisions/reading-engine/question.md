# D2: How does the .NET app read TypeScript code?

## Decision (2026-12-16)

Decided: **Node helper process** ([node-helper-process.md](node-helper-process.md)).

## What this decision is solving

The app is .NET. TypeScript's only complete reader, the one that knows what each name points to
(the "type checker"), is the TypeScript compiler, which is written in JavaScript. Finding calls,
inheritance and which package a name comes from all need that checker, not only a parser.

| Today | Where |
|---|---|
| The C# adapter loads a project with Roslyn in the app's own process, plus MSBuild's build host as a separate `dotnet` process | `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs` |
| A single-file publish keeps that build host as real files beside the app | `src/Apps/Directory.Build.targets:4` |
| A read that can't load becomes a problem text for the user, never an exception | `src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs:22`, `:53-58` |

## Fixed no matter which option

- Node.js must be on the architect's machine, and the project's packages installed (request OQ7).
- `Read` returns `CodeReadResult.WithProblem(...)` for every failure, including "Node.js not found".
- It reports the same progress stages as the C# adapter.

## The question

> "What runs the TypeScript compiler for the adapter?"

## Why it matters

The [CodePort module doc](../../../../../docs/architecture/modules/VizArchitect.CodePort.md) says
an adapter only reads and never throws for unreadable code. The engine decides how correct calls
and links can be, how fast 330 files read, and what ships with the app.

## Options

| Option | File | Summary |
|---|---|---|
| Node helper process | [node-helper-process.md](node-helper-process.md) | The adapter starts `node` on a reader script that uses the TypeScript compiler and writes the result as JSON. |
| JavaScript engine inside .NET | [embedded-js-engine.md](embedded-js-engine.md) | Run the TypeScript compiler inside the app with an embedded V8 engine (ClearScript). |
| A .NET TypeScript parser | [dotnet-parser.md](dotnet-parser.md) | Parse TypeScript with a .NET library; no type checker. |

## Recommendation

**Node helper process.** Node is required anyway, it runs the real compiler at full speed, and it
works like Roslyn's build host: a separate process started from a file beside the app. The embedded
engine is only better if we later want to drop the Node.js requirement; the .NET parser can't find
what a call points to, so it can't meet the request's linking rules.
