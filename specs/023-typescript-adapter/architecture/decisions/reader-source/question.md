# D4: What is the Node reader written in, and how is it built?

## Decision (2026-12-16)

Decided: **TypeScript, bundled by MSBuild** ([typescript-bundled.md](typescript-bundled.md)). Per D3, esbuild bundles the pinned `typescript` 6.x into `reader.js`.

## What this decision is solving

The Node reader is the first non-.NET code in the repo. We need to pick its language, how it's
built into what ships, and which code style rules cover it.

| Today | Where |
|---|---|
| Everything is C#, built with `dotnet build` | `VizArchitect.sln` |
| Code Style is language-neutral and names TypeScript as a language that gets its own doc on top | `docs/conventions/code-style.md:5` |
| Only C# has its own style doc | `docs/conventions/csharp-code-style.md` |
| Release builds publish single-file apps | `builders/assets/build-linux-x64-binaries.sh`, `src/Apps/Directory.Build.targets` |

## Fixed no matter which option

- The reader lives in the TypeScript adapter project's folder (D1), under `reader/`.
- It's shipped as a JavaScript file beside the app, kept on disk in a single-file publish.
- [Code Style](../../../../../docs/conventions/code-style.md) applies (2-space indents, no
  `console.log` left in, guard clauses, and so on).

## The question

> "Is the reader written in TypeScript and bundled at build time, or written in plain JavaScript
> with no build step?"

## Why it matters

[Code Style](../../../../../docs/conventions/code-style.md) expects a language doc on top of it for
each language. Either way we need a short style doc for the new language. The build step decides
whether `dotnet build` needs Node.js and npm on the build machine.

## Options

| Option | File | Summary |
|---|---|---|
| TypeScript, bundled by MSBuild | [typescript-bundled.md](typescript-bundled.md) | Written in TypeScript; an MSBuild step runs `npm ci` and `esbuild` to make one `reader.js`. Adds `typescript-code-style.md`. |
| Plain JavaScript, no build | [plain-javascript.md](plain-javascript.md) | Written in JavaScript with JSDoc types; the compiler package is committed under `reader/vendor/`. Adds `javascript-code-style.md`. |

## Recommendation

**TypeScript, bundled by MSBuild.** The reader is mostly calls into the TypeScript compiler's API,
which is far easier to get right with types, and a VizArchitect for TypeScript dogfooding TypeScript
fits. The cost is Node.js and npm on the build machine, which dev machines already need to run the
adapter's tests. Plain JavaScript is better only if the build must work without Node.js.
