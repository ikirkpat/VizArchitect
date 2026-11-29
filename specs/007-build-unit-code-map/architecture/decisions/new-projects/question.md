# D1: Where does the code that reads C# live, and may we add projects for it?

## Decision (2026-11-28)

**Port + adapter projects.** Permission given to add `VizArchitect.CodePort` (`src/Core/`),
`VizArchitect.CodePort.Net` (`src/Adapters/`) and `VizArchitect.CodePort.Net.IntegrationTests`
(`tests/Adapters/`). See [port-and-adapter.md](port-and-adapter.md).

## What this decision is solving

Generating a build unit's code (request 1) needs something that reads C#. That means the Roslyn
compiler libraries (`Microsoft.CodeAnalysis.*`), which are large NuGet packages. The product notes
already plan a port module and a .NET adapter for this, but neither exists, and the conventions say
we must ask before adding a project.

| Current state | Where |
|---|---|
| No code is ever read; a build unit has nothing below it | `src/Core/VizArchitect.Core/Systems/BuildUnit.cs` |
| Core references only Core.Api, Domain.Common and DI Abstractions | `docs/architecture/modules/VizArchitect.Core.md` (intro) |
| Planned: `VizArchitect.CodePort` (ports only) in `src/Core/` and `VizArchitect.CodePort.Net` (the .NET adapter) in `src/Adapters/` | `docs/product/design-notes.md` (Source layout, D1, D2) |
| Planned: Core uses adapters only through CodePort; the app loads adapters and hands them to Core | `docs/product/design-notes.md` (D4, D4.1) |
| Projects may only be added with the user's permission | `docs/conventions/service-architecture.md` |

## What's fixed

- Core runs every generation: it picks the build units, calls the adapter, adds missing build
  units, and applies the result as one change (`docs/architecture/modules/VizArchitect.Core.md`,
  "Every change goes through `OpenSystem.Apply`").
- What the adapter hands back is language-neutral: nodes with a kind label, two parent keys
  (namespace and folder), links, project references and packages. No C# type crosses into Core.
- The app never talks to an adapter for real work; it only registers it at startup (design note
  D4.1).

## The question

> "Do we add the planned `VizArchitect.CodePort` and `VizArchitect.CodePort.Net` projects (plus a
> test project for the adapter), or keep the C# reader inside an existing project?"

## Why it matters

`docs/conventions/service-architecture.md` forbids adding a project without permission, so every
option that follows the product notes needs your OK. The option that adds no project puts Roslyn
and MSBuild inside Core, which the design notes rule out ("Core never depends on a specific
adapter", D4) and which would also break the "fits other languages later" requirement: every future
language would be wired into Core itself.

## Options

| Option | File | Summary | Convention it breaks |
|---|---|---|---|
| Port + adapter projects | [port-and-adapter.md](port-and-adapter.md) | Add `VizArchitect.CodePort` (interfaces and DTOs), `VizArchitect.CodePort.Net` (Roslyn reader) and `VizArchitect.CodePort.Net.IntegrationTests`. | None, with your permission |
| Adapter project only | [adapter-only.md](adapter-only.md) | Put the port interfaces in Core (`Generating/`); add only `VizArchitect.CodePort.Net` and its test project, which references Core. | None, with your permission; drifts from design note D1 |
| Reader inside Core | [inside-core.md](inside-core.md) | No new project. A `Generating/CSharp/` folder in Core reads C# with Roslyn. | Design notes D4 (Core depends on a specific adapter) |

## Recommendation

**Port + adapter projects.** It's what the product notes already planned, keeps Roslyn out of
Core, and gives a TypeScript adapter a clean place to plug in later. The cost is three projects in
one request. "Adapter project only" is the better choice if you want fewer projects now and are
happy for future adapters to depend on Core.
