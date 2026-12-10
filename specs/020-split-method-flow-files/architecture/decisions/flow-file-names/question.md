# D1: What is each member's flow file named?

## Decision (2026-12-09)

Decided: **Readable name plus hash** ([readable-plus-hash.md](readable-plus-hash.md)).

## What this decision is solving

Every member with a method flow gets its own file (request BC1). The file needs a name that's
stable across refreshes, unique within its build unit, and valid on Windows, macOS and Linux
(request NFR "Portability"). Member keys can't be used as they are.

| Current state | Where |
|---|---|
| Every item file is named after its ID (`<id>.json`, `<component-id>.<build-unit-id>.json`) | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:830` |
| A flow sits inline on its member's node, so it needs no name of its own | `src/Core/VizArchitect.Core/Storage/CodeFiles.cs:65` |
| Member keys are documentation IDs such as `M:Ns.Type.Method(System.String)`. In MiRead they run up to **933 characters**, and 1,682 of 4,872 are over 150. They hold `:` (not allowed on Windows) and `( ) , { } \` ~ [ ] @` | MiRead system folder, measured |

Linux and macOS allow at most 255 bytes per file name, and Windows paths are limited to 260
characters unless long paths are on. So "the key, escaped" can't work.

**Fixed no matter which option:** the flow file holds its member's key inside it (`member`), and
loading matches the flow to its member by that key, not by the file name. The name is only checked
to be the one the key gives, as other item files are (`a file named after another item is
refused`).

## The question

> "How should a member's flow file be named, given that member keys are too long and hold
> characters some systems don't allow?"

## Why it matters

`docs/architecture/modules/VizArchitect.Core.md` ("The system folder: one JSON file per item")
names every file after its item, so people can find a file by what it holds. The system folder's
domain rule says it must work on every team member's machine. The name also decides how big git
diffs are after a refresh: a name that shifts when unrelated members change turns one changed flow
into hundreds of renamed files.

## Options

| Option | File | Summary |
|---|---|---|
| Readable name plus hash | [readable-plus-hash.md](readable-plus-hash.md) | `<Type>.<Member>-<12 hex of the key's SHA-256>.json`, with the readable part cut to safe characters and 60 characters. |
| Hash only | [hash-only.md](hash-only.md) | `<16 hex of the key's SHA-256>.json`. |
| Number in build unit | [number-in-build-unit.md](number-in-build-unit.md) | `<n>.json`, the member's place in its build unit's node list. |

## Recommendation

**Readable name plus hash.** It stays close to "named after its item": a person browsing the
folder or a diff can see which member each file is for, and the hash keeps overloads apart and
the name short and stable. Pick **hash only** if nobody is expected to browse the folder by hand
and the simpler rule matters more.
