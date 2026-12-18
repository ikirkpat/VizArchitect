# D3: Where is the "last refreshed" time kept for a system set to This machine only?

## Decision (2026-12-18)

Decided: A. File in the artifacts folder.

## What this decision is solving

The request moves the system's "last refreshed" time with the code artifacts. For **This
system's files** it stays in the system file, as today. For **This machine only** it needs a home
on the machine.

| Today | Where |
| --- | --- |
| The system file holds `lastRefreshedAt` | `src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs:14` |
| The store writes it with the system file | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:1191` |
| A Refresh All writes the system file to save it | `src/Core/VizArchitect.Core/Editing/Changes/GenerateCodeChange.cs:80` |

## Fixed whatever is picked

- A new `ItemRef.TheLastRefresh` names the time as its own item. `GenerateCodeChange` writes it
  instead of `ItemRef.TheSystem` after a Refresh All. For **This system's files**, the store writes
  it into the system file, as today.
- For **This machine only**, the system file leaves `lastRefreshedAt` out.

## The question

> "Should the time go in a small file inside the code artifacts folder, or in this machine's list
> entry for the system?"

## Why it matters

The request lets a user move a code artifacts folder by hand and then point the app at it
([request](../../../request.md), breakdown 2.3). Where the time lives decides whether it goes with
the data. The [Core conventions](../../../../../docs/architecture/modules/VizArchitect.Core.md#the-system-folder-one-json-file-per-item-with-its-own-file-shapes)
give each item its own file with its own document record.

## Options

| Option | File | Summary |
| --- | --- | --- |
| A. File in the artifacts folder | [artifacts-file.md](artifacts-file.md) | `<artifacts folder>/code-artifacts.json` holds `formatVersion`, `systemId` and `lastRefreshedAt`. |
| B. Machine list entry | [machine-list.md](machine-list.md) | `code-artifacts-folders.json` holds `lastRefreshedAt` beside each entry's folder. |

## Recommendation

**A. File in the artifacts folder.** The time travels with the data it describes, so a folder
moved by hand and pointed to again shows the right time. The file also gives the folder a marker:
the system ID it was saved for and its format version, which the "folder already has data" warning
can name. Pick **B** if you'd rather keep code artifacts folders to exactly today's layout.
