# D1: Where are the method flows a refresh reads saved in the system folder?

## Decision (2026-12-03)

Decided: A. On each member node.

## What this decision is solving

A refresh now reads each method's flow: its member uses in order, decisions, loops, try blocks,
exits and inner functions. That has to be saved with the system, like every other generated
content, so a method flow can be shown without reading the code again.

| Today | Where |
|---|---|
| A build unit's generated nodes and links are saved in one file, `code/<component-id>.<build-unit-id>.json` | `src/Core/VizArchitect.Core/Storage/BuildUnitCodeFileDocument.cs` |
| Each node in that file is a `CodeNodeFileDocument` (key, kind, label, name, parents, file, line) | `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs:10` |
| The whole folder is read on open, and reads work from an in-memory snapshot | `src/Core/VizArchitect.Core/ApiAdapters/ReadSnapshot.cs` |
| Format version is 6 (request 014 plans 7) | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:27` |

## Fixed whatever is picked

- Flows come only from `GenerateCodeChange`, like all generated contents, and are written when
  their build unit's code is written.
- A build unit read before flows existed is marked as having no flows (`hasFlows` false), so
  scoping in isn't offered until it's refreshed.
- The format version goes up by one (8 if request 014 lands first, at 7).
- The domain model holds a flow on its member's `CodeNode`.

## The question

> "Where in the system folder does a member's method flow live?"

## Why it matters

[VizArchitect.Core](../../../../../docs/architecture/modules/VizArchitect.Core.md) keeps "one JSON
file per item" and saves only the files a change touches. Flows are the biggest thing a build unit
will hold, often larger than its nodes, so where they live decides how big the code files get,
how much an open reads, and whether reads still work from the one snapshot. The 1-second limit
covers scoping in, not opening; opening a system isn't in this request's limits.

## Options

| Option | File | Summary |
|---|---|---|
| A. On each member node | [on-node.md](on-node.md) | A `flow` field on the member's `CodeNodeFileDocument`, in the build unit's code file. |
| B. Own file per build unit, read on open | [flows-file.md](flows-file.md) | `flows/<component-id>.<build-unit-id>.json`, read with the rest of the folder. |
| C. Own file per build unit, read on first scope-in | [lazy-file.md](lazy-file.md) | Same file as B, read only when a flow is first needed. |

## Recommendation

**A.** A flow is part of what a refresh reads for one member, so keeping it on that node keeps
one file per build unit's code. It needs no new folder, store method or `ItemRef`, and reads stay
on the snapshot. B is better if code files get too slow to open on large systems. C breaks the
"reads work from the snapshot" rule and adds disk reads to a call that must finish in under
1 second, so it's only worth it if opening becomes a real problem.
