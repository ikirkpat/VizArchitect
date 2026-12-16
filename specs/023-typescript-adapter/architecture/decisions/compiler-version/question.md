# D3: Which copy of the TypeScript compiler does the reader use?

## Decision (2026-12-16)

Decided: **Ship our own**, amended ([ship-our-own.md](ship-our-own.md)): pinned to the latest
TypeScript **6.x**, the last version with the classic compiler API. The reader sets
`ignoreDeprecations` and doesn't stop on diagnostics, so `tsconfig` settings 6.0 deprecates don't
stop a read.

This replaces "Use the project's", chosen earlier the same day. It was changed after checking
TypeScript 7 (from blogs and GitHub threads, not Microsoft's release notes):

- TypeScript 7.0, a stable release, is the compiler rewritten in Go. Its `typescript` package has
  no compiler API a Node program can load, so a reader that borrows the project's compiler can't
  read a 7.0 project.
- TypeScript 7.1 brings a new, different API; on 2026-12-16 it's a release candidate, so it isn't
  used (no prerelease versions).
- Shipping our own 6.x reads projects of any TypeScript version, 7.x included, since the project's
  compiler is never loaded. Syntax added after 6.0 may read with gaps; moving the reader to the 7.x
  API is a later change once that API has been stable for a while.

## What this decision is solving

Assuming the Node helper (D2), the reader needs the `typescript` npm package. We can ship our own
copy, or use the one the architect's project already installed in its `node_modules`.

| Today | Where |
|---|---|
| The C# adapter ships its own Roslyn, a fixed version from `Directory.Packages.props` | `Directory.Packages.props`, `src/Adapters/VizArchitect.CodePort.Net/VizArchitect.CodePort.Net.csproj` |
| It uses the machine's .NET SDK only to load the project (MSBuild) | `docs/architecture/modules/VizArchitect.CodePort.Net.md` |

## Fixed no matter which option

- The project's packages must be installed; that's how imported packages, React included, get read.
- Node.js comes from the machine's `PATH`.

## The question

> "Does the reader use a TypeScript compiler shipped with the app, or the one installed in the project?"

## Why it matters

It decides whether reads are the same on every machine, and what happens with a project that
has no `typescript` package (a plain JavaScript project, or one built with another tool).

## Options

| Option | File | Summary |
|---|---|---|
| Ship our own | [ship-our-own.md](ship-our-own.md) | Bundle a fixed `typescript` version into the reader. |
| Use the project's | [use-projects.md](use-projects.md) | Load `node_modules/typescript` from the project being read. |

## Recommendation

**Ship our own.** It matches how the C# adapter ships Roslyn: we know which compiler we test
against, and a project without its own `typescript` package still reads. Using the project's copy
is only better if we hit projects on much newer TypeScript syntax than we ship, which we can fix by
updating our copy.
