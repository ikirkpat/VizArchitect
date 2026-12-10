# Architecture doc changes

No new service, module or test suite. No change to `services.md`, `service-level-diagram.md` or
`external-dependencies.md`: the same projects talk the same way.

## `components/vizarchitect-app-desktop/conventions.md`

**Interface Design → The screen**, the "While a plan is open, the window docks three more parts"
bullet: after the change list's description, add:

> Under the change list, the comments list shows the open plan's threads, oldest first: up to
> three of the comment's boxes and lines ("+N more" after that), or "Inside X" / "World view" for an
> inside comment, the author, the reply count and who replied last; "No comments yet" with none.
> It collapses with the change list. Clicking a row goes to the level the thread shows on (Core's
> `ListedThreadDto.ShowsIn`), brings back hidden target boxes, selects the targets drawn there and opens
> that thread alone at its marker.

**Interface Design → The screen**, the "Plans can be commented on" bullet: after "Clicking a marker
opens its threads beside it", add:

> (a marker opened from the comments list shows only that thread; clicking a marker that's open,
> fully or partly, closes it)

**Design Patterns → View models**, the "Notes don't raise `Changed`" bullet: add:

> The comments list (`PlanCommentsViewModel`) does the same with `ThreadList`, on plan open,
> `Changed` and `NotesChanged`.

## `components/vizarchitect-app-desktop/components.md`

- View model table, add rows:
  - `PlanCommentsViewModel` — the comments list: `Rows`, `Count`, `IsEmpty`; re-read from
    `ThreadList` in the background on plan open, `Changed` and `NotesChanged`; held by
    `PlanChangesViewModel.Comments`.
  - `PlanCommentRowViewModel` — one row: `Where`, `Author`, `IsAgent`, `ReplyCountText`,
    `LastReplier`, and `ShowCommand`, which calls `SystemMapViewModel.ShowThread`.
- `PlanChangesViewModel` row: add "`Comments` (the comments list), hidden with the tree while
  collapsed".
- `CommentThreadsViewModel` row: add "`OpenThreadIds` (threads opened alone, from the comments
  list), `OpenAlone`, `Reveal` and `ThreadRevealed`; `Toggle` takes the marker's thread IDs and
  closes a partly open marker".
- `MapLevelViewModel` row: add "`Reveal(thread)`: shows hidden target boxes, then selects the
  drawn targets and centers on them once the thread is matched".
- Views table: add `PlanCommentsList` (the comments list, inside `PlanChangesPanel`).

## `components/vizarchitect-app-desktop/component-diagram.md`

- `PlanVms` node: add `PlanCommentsViewModel, PlanCommentRowViewModel`.
- Add an arrow `PlanVms -->|"ThreadList, NotesChanged"| ApiPorts`.

## `modules/VizArchitect.Core.Api.md`

In the plan comments paragraph (around "`Threads`, `Thread` and `ThreadsOn` are reads"), add:

> `ThreadList` is the read behind the desktop's comments list: the same threads as `Threads` with no
> filter (empty with no plan open), each as a `ListedThreadDto` that also names its found targets
> (`NamedTargetDto`: the node's name, or a line's two ends), names the scope of an inside comment
> (`InsideName`), and says which view it shows in (`ShowsIn`, a `ThreadViewRef`): its first found
> target's parent (a line's ends' nearest shared parent, a flow step's member), the inside scope,
> or the world view. Safe from any thread.

## `modules/VizArchitect.Core.md`

In the feedback paragraph (around "`ThreadsOnView` and `ThreadFilters` pick threads"), add:

> `ThreadShownPlace` works out the view a thread shows in, for `ListedThreadDto.ShowsIn`;
> `ThreadMapper.ListedOf` names targets with `PlanItemNames`.

In the tests list (around `ThreadsOnViewTests`), add `ThreadShownPlaceTests`.
