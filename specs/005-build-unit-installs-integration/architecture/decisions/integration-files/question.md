# D2: How are links written to the system folder?

## Decision (2026-11-25)

**In the source build unit's file.** `build-units/<component>.<id>.json` gains an `integrations` list of the links that start there.

## What this decision is solving

Links are part of the actual state and must be saved at File → Save and come back on open
(request breakdown 10). A save writes only the files that pending changes name. Links have no ID
of their own.

| Current state | Where |
|---|---|
| One JSON file per item: `system.json`, `components/<id>.json`, `build-units/<component-id>.<id>.json` | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs` |
| Folder format version 2 | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:20` |
| A change names the files a save writes or deletes, with `ItemRef` | `src/Core/VizArchitect.Core/Storage/ItemRef.cs`, `Editing/ISystemChange.cs` |
| A build unit's file shape | `src/Core/VizArchitect.Core/Storage/BuildUnitFileDocument.cs` |
| Build units are loaded and attached to their component | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:139` |

## What's fixed

- Links are saved by the IDs of their build units, points and pattern. The built-in catalog
  isn't saved (request OQ8).
- The folder format goes to version 3. Version 1 and 2 folders still open (with no links).
- A loaded link goes through the same rules as a new one (`SoftwareSystem.Restore`). A link with a
  bad ID becomes a `SystemFolderException` naming the file. One that breaks a rule, or names a
  point or pattern the app doesn't know, fails through `Restore`'s existing wrapper ("The system in
  this folder can't be opened: …"), like any saved rule break.
- Files are written through `SafeFileWriter`. File shapes are separate records in `Storage/`.
- D1 decides the domain holder. This choice is only about files.

## The question

> "Do links go in the source build unit's file, in a file each, or in one file per component?"

## Why it matters

The folder is shared through git, and merge conflicts are the team's to solve (G9, Q19). The
module doc says "one JSON file per item, named after it" and "a save writes only the files those
changes touch". The layout decides which files a link change touches, how big a merge conflict can
be, and how a build unit's ID change ripples through files.

## Options

| Option | File | Summary |
|---|---|---|
| In the source build unit's file | [in-source-file.md](in-source-file.md) | `build-units/<component>.<id>.json` gains `integrations: [...]`: the links that start there. |
| A file per link | [file-per-link.md](file-per-link.md) | `integrations/<component>.<source>.<source-point>.<target>.<target-point>.json`, one per link. |
| A file per component | [file-per-component.md](file-per-component.md) | `integrations/<component>.json` lists every link inside that component. |

## Recommendation

**In the source build unit's file.** A link belongs to where it starts, the way a project file
lists its references. It needs no new folder or file-name scheme, and stays within "one file per
item". A file per link would be the better choice if teams often add links from the same build
unit on different branches, since each link would then be its own file and never conflict.
