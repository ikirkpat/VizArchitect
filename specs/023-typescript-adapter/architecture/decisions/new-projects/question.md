# D1: Where does the TypeScript adapter's code live?

## Decision (2026-12-16)

Decided: **New adapter and test projects** ([new-adapter-project.md](new-adapter-project.md)). This is the permission Service Architecture asks for, for `VizArchitect.CodePort.TypeScript` and `VizArchitect.CodePort.TypeScript.IntegrationTests`.

## What this decision is solving

The TypeScript adapter needs a home. Today each language adapter is its own .NET project, and
[Service Architecture](../../../../../docs/conventions/service-architecture.md) says we must ask
before adding or removing any project.

| Today | Where |
|---|---|
| The C# adapter is its own project, `VizArchitect.CodePort.Net` | `src/Adapters/VizArchitect.CodePort.Net/` |
| Its tests are their own project | `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/` |
| Each app registers it at startup | `src/Apps/VizArchitect.App.Desktop/App.axaml.cs:45`, `src/Apps/VizArchitect.App.Cli/Startup.cs:22` |
| Core never names an adapter; it takes every registered `ICodeAdapter` | `src/Core/VizArchitect.Core/Systems/NaturalGroupings.cs:19`, `Generating/GenerationRun.cs:80` |

## Fixed no matter which option

- The adapter implements `ICodeAdapter` and `ICodePlanningHelp`, ID `typescript`, name "TypeScript".
- Both apps register it next to the C# adapter, so the desktop picker and `--adapter` list it
  with no other app change.
- Core keeps reaching adapters only through the port.

## The question

> "Do we add a new .NET project for the TypeScript adapter (and one for its tests), or put it in an
> existing project?"

## Why it matters

[Service Architecture](../../../../../docs/conventions/service-architecture.md) needs your OK for a
new project. The module docs ([CodePort](../../../../../docs/architecture/modules/VizArchitect.CodePort.md),
[CodePort.Net](../../../../../docs/architecture/modules/VizArchitect.CodePort.Net.md)) say each
adapter is a separate module, and "nothing in CodePort knows about any language". Putting TypeScript
into the C# project would mix two languages in one module.

## Options

| Option | File | Summary |
|---|---|---|
| New adapter and test projects | [new-adapter-project.md](new-adapter-project.md) | Add `VizArchitect.CodePort.TypeScript` and `VizArchitect.CodePort.TypeScript.IntegrationTests`, mirroring the C# pair. |
| Inside the C# adapter project | [inside-csharp-project.md](inside-csharp-project.md) | Put the TypeScript reader in `VizArchitect.CodePort.Net`, no new projects. |

## Recommendation

**New adapter and test projects.** It copies how the C# adapter is built, keeps each language in its
own module, and keeps Roslyn out of the TypeScript reader and the other way round. Putting it inside
the C# project only wins if you really don't want any new projects.
