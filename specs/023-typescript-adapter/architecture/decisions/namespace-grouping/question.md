# D6: How does grouping by namespace show folders for a TypeScript build unit?

## Decision (2026-12-16)

Decided: **Adapter: mirror folders as namespaces** ([adapter-mirrors-folders.md](adapter-mirrors-folders.md)). No Core change. `TypeScriptPlanningHelp` offers no namespace-kind kinds, so the mirrored «folder» and «file» copies are never offered for planning; planned TypeScript items are placed by folder (the natural grouping) only.

## What this decision is solving

The request says grouping by namespace must show a TypeScript build unit exactly as grouping by
folder does (OQ4). Today, grouping by namespace hides folder and file nodes, so a build unit with
only folders and files would show its modules with no folders above them.

| Today | Where |
|---|---|
| Folders and files show only when grouping by folder; namespaces only when grouping by namespace | `src/Core/VizArchitect.Core/CodeMaps/CodeIndex.cs:257-267` (`BelongsTo`) |
| One per-owner override already exists: a package is always grouped by namespace | `CodeIndex.cs:214-222` (`GroupingFor`) |
| Each language says how its code is normally grouped (`NaturalGrouping`); Core looks it up per build unit | `src/Core/VizArchitect.Core/Systems/NaturalGroupings.cs:28` |
| A C# project with all its code in the global namespace has no namespace nodes | C# adapter, `SymbolReader` |

## Fixed no matter which option

- The TypeScript adapter's `NaturalGrouping` is `Folder`.
- Every TypeScript node has a folder parent: folder, file, module, type, member.
- A package's code stays grouped by namespace. Its touched modules sit at the top of the package
  (no namespace parent), so that already works for Node packages.
- C# build units show exactly as today.

## The question

> "Where does the rule 'a TypeScript build unit is always shown by folder' live?"

## Why it matters

The [CodePort module doc](../../../../../docs/architecture/modules/VizArchitect.CodePort.md) says
"the ports only read and describe; Core decides". So Core should decide how a grouping shows, and
the adapter should only say what the language is like. The request also requires C# to read and
show exactly as it does today.

## Options

| Option | File | Summary |
|---|---|---|
| Core: natural grouping by folder means always by folder | [core-natural-folder.md](core-natural-folder.md) | `CodeIndex.GroupingFor` shows a build unit by folder in both groupings when its language's natural grouping is by folder. No port change. |
| Port: a "has namespaces" flag | [port-has-namespaces.md](port-has-namespaces.md) | Add `ICodeAdapter.HasNamespaces`; Core shows a build unit by folder when its language has none. |
| Adapter: mirror folders as namespaces | [adapter-mirrors-folders.md](adapter-mirrors-folders.md) | The adapter also writes a namespace-kind copy of each folder and file. No Core change. |

## Recommendation

**Core: natural grouping by folder means always by folder.** It reuses the existing per-owner hook
and the existing per-language grouping, and C# is untouched because its natural grouping is by
namespace. The port flag is clearer if a future language is grouped by folder but still has real
namespaces (none is planned). Mirroring folders breaks the rule that a node's kind says what it is
and would duplicate every folder in plans.
