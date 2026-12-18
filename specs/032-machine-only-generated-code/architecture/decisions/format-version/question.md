# D4: Should every system saved by this version be closed to older versions of the app?

## Decision (2026-12-18)

Decided: A. Always version 11.

## What this decision is solving

The system file gains a `codeArtifacts` field (`machine` or `systemFiles`). An older app ignores a
field it doesn't know. If it opens a **This machine only** system, it sees nothing generated, and
its next save rewrites the system file without the field, quietly switching the system back to
**This system's files** and putting code artifacts into the repository.

| Today | Where |
| --- | --- |
| The format version written to every system file (now 10) | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:30` |
| `Load` refuses a folder written with a newer version, asking the user to update | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:235` |

## Fixed whatever is picked

- The new app reads version 10 and older folders as **This system's files**, unchanged.
- A missing `codeArtifacts` field means **This system's files**.
- A **This machine only** system is always written as version 11, so older apps refuse it.

## The question

> "Should a **This system's files** system also be written as version 11, or keep version 10 so
> older apps can still open it?"

## Why it matters

The [Core conventions](../../../../../docs/architecture/modules/VizArchitect.Core.md#the-system-folder-one-json-file-per-item-with-its-own-file-shapes)
keep one `FormatVersion` constant, raised with each change to the folder's shape. Writing a
lower version for some systems is allowed but new. It decides whether teammates must all update
the app once anyone saves a system with the new version.

## Options

| Option | File | Summary |
| --- | --- | --- |
| A. Always version 11 | [always-11.md](always-11.md) | Every save writes version 11, as every format change has before. |
| B. Version 11 only for This machine only | [11-when-machine.md](11-when-machine.md) | This system's files systems keep writing version 10. |

## Recommendation

**A. Always version 11.** It's one rule, matches how every earlier format change was handled, and
a single team updates together anyway. Pick **B** if some teammates can't update the app soon and
still need to open shared systems.
