# System architecture: comments list in the Plan changes panel

Only the desktop app changes what users see. It reads threads through a new Core.Api read made for
the list; the plan file isn't touched (the list only reads). The command-line app and the map's
per-level thread reads don't change.

```mermaid
flowchart LR
  User([Architect]) --> Desktop["VizArchitect.App.Desktop<br/>[CHANGED] comments list, reveal thread"]
  Desktop -->|"ThreadList [NEW], ThreadsOn<br/>NotesChanged, Changed"| Api["VizArchitect.Core.Api<br/>[CHANGED] ThreadList, ListedThreadDto, NamedTargetDto"]
  Cli["VizArchitect.App.Cli<br/>(unchanged)"] --> Api
  Api --> Core["VizArchitect.Core<br/>[CHANGED] names targets, ThreadShownPlace"]
  Core -->|read only| Plan[(Plan file .vap)]
```

Nuances:

- Notes don't raise `Changed`, so the list reloads on `NotesChanged` as well as `Changed` and plan
  open, off the UI thread (`MapActivity.RunAside`), like each level's thread read.
- Where a thread shows (`ListedThreadDto.ShowsIn`) is a product rule, so Core works it out; the desktop
  only maps that view to one of its levels.
- **Within 3 seconds** (request NFR): the list's only slow step is `ThreadList`, which runs off the
  UI thread and doesn't make the map busy, so the map stays usable while it loads. Its cost grows
  with the number of threads and their targets (one name and one parent walk each), not with the
  whole system. A performance test holds a cold `ThreadList` on the MiRead copy to 3 seconds,
  leaving room for building the rows, which is small.
- `ThreadList` uses the same resolved threads as `Threads`, so out-of-date threads are left out
  and the order is oldest first.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where do a row's names and "where it shows" come from? | [thread-list-read](decisions/thread-list-read/question.md) | Decided: New list read |
| D2 | Where does the comments list's screen code live? | [comments-list-screen](decisions/comments-list-screen/question.md) | Decided: Own view model |
| D3 | How does "open only the clicked thread" get remembered? | [open-one-thread](decisions/open-one-thread/question.md) | Decided: Open thread set |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** a line-only thread couldn't be centered, because `CenterOnSelectedBox`
only centers on boxes. The canvas change now centers on selected lines too. No endpoints exist (the app has no API), so C3 passes with no API contract.
The unchanged "add a thread" action got a flow for C1.
