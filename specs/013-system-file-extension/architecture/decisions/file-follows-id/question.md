# D2: When the system's ID changes, what renames its file at the next save?

## Decision (2026-12-01)

**A. The store clears the old file.**

## What this decision is solving

The system file is named after the system's ID, `<id>.vas` (request 1). When the ID changes, the
file is renamed at the next save (straight away in the command-line app) (request 3, OQ5). A system
file may also have any other `.vas` name someone gave it by hand (OQ3), and a folder must never end
up with two `.vas` files, or it can't be opened (5.3).

| Today | Where |
|---|---|
| `ItemRef.TheSystem` names the system's file; it carries no ID | `src/Core/VizArchitect.Core/Storage/ItemRef.cs:29` |
| The store maps it to the fixed name `system.json` | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:525` |
| Six changes write `ItemRef.TheSystem` | `CreateSystemChange`, `SetCodeGroupingChange`, `SetSharedCodeLocationChange`, `GenerateCodeChange`, `EditSystemDetailsChange`, `LinkFiles` |
| `EditSystemDetailsChange` works out its files in `ApplyTo`, and knows `PreviousId` | `src/Core/VizArchitect.Core/Editing/Changes/EditSystemDetailsChange.cs:45` |
| A component's new ID deletes its old build unit files and writes new ones (the "item follows its ID" pattern) | `docs/architecture/modules/VizArchitect.Core.md` ("Every change goes through `OpenSystem.Apply`") |
| A save deletes first, then writes | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:151` |

## What's fixed no matter which option

- `ItemRef.TheSystem` stays the way every change asks for the system's file to be written; the six
  changes above don't change.
- The store names that file `<system ID>.vas` (from the `SoftwareSystem` it's saving), through
  `SafeFileWriter` like every other file.
- `EditSystemDetailsChange` still writes the system's file whenever it's applied.

## The question

> "When a save writes the system's file under a new name, should the store clear away the folder's
> old `.vas` file, or should the ID change list the old file to delete?"

## Why it matters

[VizArchitect.Core](../../../../../docs/architecture/modules/VizArchitect.Core.md) says each change
names the files a save writes or deletes, and that a save writes only those. Option A adds one
cleanup the store does on its own; option B follows that pattern to the letter. But the old file's
name isn't always `<old id>.vas` (OQ3 lets people name it), and a save deletes before it writes, so
the two options differ in what's left on disk when a save stops part-way or when the file was named
by hand.

## Options

| Option | File | Summary |
|---|---|---|
| A. The store clears the old file | [store-clears-old-file.md](store-clears-old-file.md) | Writing the system's file writes `<id>.vas`, then deletes every other `.vas` file at the folder's top. |
| B. The change lists the old file | [change-deletes-old-file.md](change-deletes-old-file.md) | `EditSystemDetailsChange` with a new ID adds `ItemRef.ForSystemFile(previousId)` to its deletes, like a component's new ID deletes its old build unit files. |

## Recommendation

**A.** It's the only option that renames a hand-named file (`my-system.vas` → `orders-api.vas`),
and it writes the new file before deleting the old, so a save that stops part-way leaves two files
(refused with a clear message) rather than none (the system lost). B is the better pick only if a
save must never touch a file no change listed; then hand-named files would need a rule of their own.
