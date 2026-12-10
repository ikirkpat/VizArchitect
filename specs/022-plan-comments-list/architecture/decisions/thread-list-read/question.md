# D1: Where do a row's names and "where it shows" come from?

## Decision (2026-12-10)

Decided: New list read ([new-list-read.md](new-list-read.md)).

Changed on 2026-12-10 from Enrich ThreadDto, to keep the map's per-level thread reads and the
command-line app free of naming work they don't use.

## What this decision is solving

Each row needs the names of the comment's nodes and connections (or of the scope it's inside), and
a click needs to know which map level the comment shows on. Today's thread reads give only refs
(IDs and code keys), never names, and nothing says which level a thread belongs to.

| What exists | Where |
|---|---|
| `Threads(filter)`: every shown thread of the plan, oldest first, refs only | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:639` |
| `ThreadsOn(view)`: the threads one level may show | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:647` |
| `ThreadDto` / `ThreadPlaceDto` / `NoteTargetRef`: refs, no names | `src/Core/VizArchitect.Core.Api/ThreadDto.cs`, `ThreadPlaceDto.cs`, `NoteTargetRef.cs` |
| Core names plan items | `src/Core/VizArchitect.Core/Planning/PlanItemNames.cs` |
| Core works out a change's level (the item's parent) | `src/Core/VizArchitect.Core/ApiAdapters/PlanMapper.cs:172` |
| Every desktop level names its view as a `ThreadViewRef` | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:310` |

## Fixed no matter which option

- Threads listed are the plan's shown threads, oldest first (what `Threads` already returns).
- "Where it shows" is a `ThreadViewRef`, the same thing each level already uses to read its threads.
- The rule for which view: the first found target's place (a node's parent; a line's two ends'
  nearest shared parent; a flow step's member), or the inside scope, or the world view.
- Reads run off the UI thread through `MapActivity.RunAside`, like the level's thread reads.

## The question

> "Should Core give the panel a new read made for the comments list, or should the existing thread
> DTO carry names and where it shows for every caller?"

## Why it matters

Naming items and deciding where a thread shows are product rules. The desktop conventions say
product logic goes in Core behind Core.Api, and view models never see Core types
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, Thematic Rules). So the
desktop can't work this out itself from refs. What's left is the shape of the Core.Api read.

## Options

| Option | File | Summary |
|---|---|---|
| New list read | [new-list-read.md](new-list-read.md) | `IOpenSystem.ThreadList()` returns `ListedThreadDto`: the thread, named targets, inside name and `ShowsIn`. |
| Enrich ThreadDto | [enrich-thread-dto.md](enrich-thread-dto.md) | Add names and `ShowsIn` to `ThreadDto`, so `Threads`, `ThreadsOn` and `Thread` all carry them. |

## Recommendation

**New list read.** It adds exactly what the list needs, in one place, and leaves the map's
per-level reads (`ThreadsOn`, run after every level reload) and the command-line app untouched.
Enriching `ThreadDto` would be better if other screens (such as the open thread's header) soon need
names too.
