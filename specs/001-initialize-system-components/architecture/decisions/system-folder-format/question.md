# D2: How is a system laid out in its folder on disk?

## Decision (2026-11-24)

**One file per item, amended.** In the user's words: a folder per level (all next to each other);
in each level folder, each item gets its own JSON file named after the item; ownership is tracked by
data in the JSON files, not by the folder structure; plans live under `plans/{plan-id}/...` and
mirror the actual system's layout with only the changes; any system information is kept in
`system.json` at the root.

How this is read for this request:

```text
<system folder>/
  system.json                    formatVersion, id, name, description, codeLocation, lastRefreshedAt
  components/
    <component-id>.json          id, name, description, systemId (owner)
  plans/                         (planning request)
    <plan-id>/
      components/<component-id>.json   only the changes
```

**Amended again (2026-11-24, after design):** System, Component and Plan each get a required ID,
typed by the user next to the name (request OQ12 to OQ14). It uses only `a-z`, `0-9` and `-`,
starting with a letter, and can be changed. Files are named after the **ID**, not the name:

- The ID format is safe on every OS and has no capital letters, so file names never clash and need
  no escaping.
- Changing a name doesn't touch file names. Changing a component's ID renames its file. Changing
  the system's ID rewrites every component file, because each records its owner's ID.
- Only the files a save's pending changes touch are written, renamed or deleted (D3).
- The "temp file, then move" rule from **What's fixed** still applies to each file.

Not in this request: levels below Component may not have a typed ID (OQ12), so how their files are
named is left to the build units request.

## What this decision is solving

Saving writes the system's details and its components to the system folder, and opening reads them
back. The folder needs a file layout.

| Current state | Where |
|---|---|
| A system is a folder of files with a root index file | `docs/product/discovery/general.md:164-169` |
| The folder holds the actual state and, later, plans as diffs | `docs/product/discovery/general.md:176-179` |
| Files should be readable, but speed wins | `docs/product/discovery/general.md:180-181` |
| Nothing machine-specific goes in the folder | `docs/product/discovery/general.md:172` |
| No code exists yet | — |

## What's fixed

- JSON, written with .NET's built-in JSON support, indented so it's readable.
- The index file holds a format version, the system's ID, name and description.
- Every file is written to a temporary file first, then moved into place, so a failed save never
  leaves a half-written file.
- The code location is never in the folder (D4 decides where it goes).

## The question

> "What files make up a system folder, and what goes in each?"

## Why it matters

This format is shared through git by every team (Q13), so changing it later means migrating every
team's folders. The actual state will grow to thousands of types once code is read, and plans are
added next to it (Q18), so the layout has to leave room for both. Merge conflicts in this folder are
the team's problem (G9), so a layout that keeps unrelated changes in different files helps them.

## Options

| Option | File | Summary |
|---|---|---|
| Index file plus state file | [index-plus-state-files.md](index-plus-state-files.md) | `system.json` for details; `actual-state.json` for components and the last refresh. Plans get their own files later. |
| Single file | [single-file.md](single-file.md) | Everything in `system.json`. |
| One file per item | [file-per-item.md](file-per-item.md) | `system.json`, plus one file per component under `components/`. |

## Recommendation

**Index file plus state file.** It mirrors the product's own split between the system's details,
its actual state and its plans (Q18), so plans can be added later as their own files without
touching the others. A refresh rewrites only the state file, and a plan edit only its plan file,
which keeps merge conflicts apart. One file per item would be better if teams often edit the same
system on several branches at once, but it gets slow once the actual state holds thousands of types.
