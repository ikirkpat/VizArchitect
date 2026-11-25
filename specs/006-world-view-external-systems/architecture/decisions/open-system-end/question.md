# D1: How does a link name the open system?

## Decision (2026-11-25)

**By its ID.** A link names the open system with `LinkEnd.ForSystem(systemId)`, and files store
the ID. An ID change re-points the links in `EditDetails`. Each external system's file records its
owner system's ID (as component files do), so an ID change already rewrites every external system
file, links included.

## What this decision is solving

A "calls out to" link can start or end at the open system (request 6.2). An external system's file
holds the links that start at it, so a link from an external system to the open system must name
the open system in that file. The open system's ID can change through Edit system (request 1.4),
and its ID can't match any external system's (OQ2).

| Current state | Where |
|---|---|
| The system's ID changes with `EditDetails`; components follow | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs` (`EditDetails`, `MoveComponentsTo`) |
| A system ID change rewrites every component's file, since each records its owner's ID | `src/Core/VizArchitect.Core/Editing/Changes/EditSystemDetailsChange.cs` (`FilesWritten`) |
| The store names the system's own file with a marker, not its ID | `src/Core/VizArchitect.Core/Storage/ItemRef.cs` (`ItemRef.TheSystem`) |
| A build unit link's file names its target by IDs | `src/Core/VizArchitect.Core/Storage/IntegrationFileDocument.cs` |

## What's fixed

- Links between systems share `Integration` and its list with build unit links; each end is a `LinkEnd` naming a build unit or a system.
- A link between systems is saved in its source's file: `system.json` for links from the open
  system, the external system's file for links from it.
- The app's world view keys each box by the system's ID, as other levels key boxes by item ID.

## The question

> "Does a link name the open system by its ID, or by a fixed 'the open system' marker?"

## Why it matters

It decides what an open system ID change has to touch, and what the files say. The Core module doc
names every item file by ID and lets a change rewrite other files whose links point at what changed
(`docs/architecture/modules/VizArchitect.Core.md`, "Every change goes through
`OpenSystem.Apply`"), and it also uses `ItemRef.TheSystem` as a marker for the system's own file.
Both follow the conventions.

## Options

| Option | File | Summary |
|---|---|---|
| By its ID | [by-id.md](by-id.md) | The open system is named by its ID, like every other end. An ID change re-points its links and rewrites the external system files that link to it. |
| A fixed marker | [marker.md](marker.md) | A link names "the open system" without an ID (`LinkEnd.ForTheSystem`), saved as `"targetIsTheSystem": true`. An ID change touches no link. |

## Recommendation

**By its ID.** Every link end is then named the same way, the files read plainly
(`"targetSystem": "orders-api"`), and the rule that no external system shares the open system's
ID (OQ2) keeps the name unambiguous. The cost is a few extra files written when the open system's
ID changes, which already rewrites every component file. A fixed marker would be the better choice
if open system IDs were expected to change often in large systems with many external links.
