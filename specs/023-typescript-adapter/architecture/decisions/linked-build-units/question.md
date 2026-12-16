# D7: How is a linked TypeScript project matched to a build unit?

## Decision (2026-12-16)

Decided: **Port: adapter says which folder a path is** ([port-project-folder.md](port-project-folder.md)).

## What this decision is solving

When code uses another project (5.3), the adapter hands back that project's path, and Core reuses
the build unit with that exact code path, or adds a new one named after the file. A TypeScript
project can be pointed at three ways (OQ1): its folder, its `package.json` or its `tsconfig.json`.
So the same project can have three different paths.

| Today | Where |
|---|---|
| The port hands back "the full paths of the project files it references" | `src/Core/VizArchitect.CodePort/CodeReadResult.cs:10` |
| Core reuses a build unit only on an exact code path match | `src/Core/VizArchitect.Core/Generating/GenerationRun.cs:159-183` (`ExistingOrPlanned`) |
| A new build unit is named after the path's file name without extension | `GenerationRun.cs:186-199` (`Plan`) |
| C# always hands back a `.csproj` path, so one project has one path | C# adapter, `ProjectReader` |

## Fixed no matter which option

- The TypeScript adapter hands back each linked project as **its folder** (the folder holding its
  `tsconfig.json` or `package.json`). A new build unit is then named after the folder (such as
  `ui-kit`), not "tsconfig" or "package".
- For an import of a file outside the build unit's folder, the linked project is the nearest folder
  above that file holding a `package.json` or `tsconfig.json`.
- C# references are matched exactly as today.

## The question

> "When an existing build unit points at a project's `package.json` or `tsconfig.json`, and the
> adapter reports that project's folder, how do they get matched?"

## Why it matters

Without a match, Core adds a second build unit for a project the system already has. The
[CodePort module doc](../../../../../docs/architecture/modules/VizArchitect.CodePort.md) gives
matching to Core ("matching a referenced project to a build unit … is Core's"), and keeps Core
free of language knowledge.

## Options

| Option | File | Summary |
|---|---|---|
| Core: also match a project file in the folder | [core-folder-match.md](core-folder-match.md) | Exact match first; else a build unit whose code path is a file directly in the reported folder. |
| Port: adapter says which folder a path is | [port-project-folder.md](port-project-folder.md) | Add `ICodeAdapter.ProjectFolderOf(path)`; Core compares both sides' folders. |
| No match: point build units at folders | [folders-only.md](folders-only.md) | No change; the docs tell users to point TypeScript build units at the folder. |

## Recommendation

**Core: also match a project file in the folder.** It's a small, language-neutral rule ("a project
file is its folder's project"), it doesn't touch the port, and C# never reports a folder, so C#
matching can't change. The port method is more exact if one folder ever holds several projects of
different build units, which C# allows but TypeScript projects rarely do. "Folders only" leaves a
trap the request's OQ1 says should work.
