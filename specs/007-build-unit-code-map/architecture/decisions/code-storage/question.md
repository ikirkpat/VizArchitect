# D3: Where in the system folder are a build unit's generated contents saved?

## Decision (2026-11-28)

**Own files.** `code/<component>.<build-unit>.json` per generated build unit and
`external-packages/<package-key>.json` per external package. See [own-files.md](own-files.md).

## What this decision is solving

Generated contents are part of the actual state and are saved in the system folder (request 1.8,
Q22), along with external packages (6.1). A build unit can hold thousands of nodes and links, and a
refresh replaces them all.

| Current state | Where |
|---|---|
| One JSON file per item: `system.json`, `components/<id>.json`, `build-units/<component>.<id>.json`, `external-systems/<id>.json` | `docs/architecture/modules/VizArchitect.Core.md` ("The system folder") |
| A build unit's file holds its details and the links that start at it | `src/Core/VizArchitect.Core/Storage/BuildUnitFileDocument.cs` |
| A save writes only the item files the pending changes name | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs` (`GatherFilesToWrite`) |
| Format version 4 | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:22` |

## What's fixed

- Contents are a flat list of nodes (key, kind, kind label, name, namespace parent, folder parent)
  plus the build unit's last-generated time and "code not found" reason; no machine-specific path
  is saved (paths are relative to the code location).
- Each external package (one per name and version) holds only the touched nodes.
- The format version goes to 5; versions 1 to 4 still open, with no generated contents.
- Domain types are never serialized directly; new `…FileDocument` records map them.

## The question

> "Are generated contents saved in their own files (one per build unit, one per external package),
> or inside the files that exist today?"

## Why it matters

It sets how big a save is, how a refresh shows up in git diffs, and how the store's file rules grow.
`docs/architecture/modules/VizArchitect.Core.md` says one JSON file per item, named after it; both
options can follow that.

## Options

| Option | File | Summary |
|---|---|---|
| Own files | [own-files.md](own-files.md) | `code/<component>.<build-unit>.json` per generated build unit and `external-packages/<package-key>.json` per package. |
| Inside today's files | [inside-existing.md](inside-existing.md) | A `code` section in each build unit's file; external packages listed in `system.json`. |

## Recommendation

**Own files.** A refresh then rewrites only code files, so a hand edit (a build unit's name) and a
refresh never touch the same file, and git diffs stay readable. The hand-made files stay small for
people to read. "Inside today's files" is the better choice if you'd rather keep the folder to the
four kinds of file it has now.
