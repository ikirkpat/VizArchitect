# D1: How should the store read and write code artifacts kept outside the system folder?

## Decision (2026-12-18)

Decided: A. Second folder on the store.

## What this decision is solving

Today one store reads and writes everything in one folder. Code artifacts (code files, flow
folders, external packages, package groups, the last refreshed time) must now go either to the
system folder or to a code artifacts folder on this machine, chosen per system.

| Today | Where |
| --- | --- |
| One port reads and writes the whole system folder | `src/Core/VizArchitect.Core/Storage/ISystemFolderStore.cs:9` |
| `Load` reads every kind folder under one `folderPath`, including `code/`, `flows/`, `external-packages/`, `package-groups/` | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:231` |
| `Save` writes and deletes item files under one `folderPath` | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:274` |
| `FilePathOf` routes each `ItemRef` to its file under that folder | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:984` |
| `StampOf` stamps one folder (plus outside plan files) so the other app's saves are noticed | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:212` |
| The system file holds `lastRefreshedAt` | `src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs:14` |

## Fixed whatever is picked

- Code artifacts keep today's file layout (`code/`, `flows/`, `external-packages/`,
  `package-groups/`) and compact JSON, wherever they're saved.
- `OpenSystem` works out where a system's code artifacts go (`CodeArtifactsPlaces`) before
  loading, saving or stamping, from the system file's choice and this machine's list.
- Every write still goes through `SafeFileWriter`; bad files still become `SystemFolderException`
  naming the file.
- No new project is created.

## The question

> "Should `ISystemFolderStore` take a second folder for code artifacts, or should code artifacts
> get a port of their own?"

## Why it matters

The [Core conventions](../../../../../docs/architecture/modules/VizArchitect.Core.md#ports-with-one-json-implementation-each-registered-by-addvizarchitectcore)
put anything that touches disk behind a port with one JSON implementation. Both options do that.
The choice decides whether loading stays one call that sees the whole system (so cross-file checks
like "a code file whose build unit isn't in the system" keep working unchanged) or splits into two
stores that `OpenSystem` stitches together.

## Options

| Option | File | Summary |
| --- | --- | --- |
| A. Second folder on the store | [second-folder.md](second-folder.md) | `Load`, `Save` and `StampOf` take a `SystemPlaces` (system folder + code artifacts folder); `FilePathOf` routes artifact items to the second folder. |
| B. Own port | [own-port.md](own-port.md) | New `ICodeArtifactsStore` / `JsonCodeArtifactsStore` reads and writes artifacts; `ISystemFolderStore` stops touching them; `OpenSystem` merges both. |

## Recommendation

**A. Second folder on the store.** The store already routes each item kind to its own folder in
one place (`FilePathOf`), so a second root is a small, local change, and every load-time check
that spans build units and code files stays in one reader. Pick **B** if code artifacts are
expected to move to a very different kind of storage later (for example a database), where a
separate port would pay off.
