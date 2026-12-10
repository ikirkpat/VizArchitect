# Thread

A thread is a conversation kept in a [Plan](../plan.md): one [Comment](comment.md) and its
[Reply](reply.md)s, in the order they were written. Reviewers and agents use threads to leave
feedback on a plan's nodes and connections, or on what's inside a node or the world view. A thread
starts when someone writes its comment, is kept in the plan's [Plan File](../../storage/plan-file.md),
and lasts until its comment is deleted. It's shown only while at least one of its comment's nodes or
connections can still be found in the plan.

**Also known as:** `NoteThread` in the domain code (with every thread of a plan as `PlanThreads`),
`ThreadDto` in the API, `ThreadFileDocument` in the plan file.

**Rules:**
- A plan has any number of threads, kept in the order they were started. A thread has exactly one
  comment and any number of replies; replies are always added at the end, so a thread never
  branches.
- Threads exist only in a plan: the desktop shows them only while a plan is open, and every
  `comment` command runs under a plan named with `--plan`.
- A thread isn't a [Plan Change](../plan-change.md): it never changes a plan status, isn't listed
  among the changes in the change list, isn't checked or flagged, and reverting or emptying the plan leaves it alone.
- Starting a thread, replying, and editing or deleting a note save straight away and never need
  the [Edit Lock](../../storage/edit-lock.md). Only a note's own author, in the same kind of app
  (agent or person), can edit or delete it. Deleting a thread's comment deletes the whole thread.
- Each time the plan is opened or read, the thread's nodes and connections are looked up in the
  plan as it stands now. It shows only on the ones found. When none is found (or, for an inside
  comment, its node isn't found), the thread is out of date: it's hidden in both apps (the desktop's comments list included), left out of
  `comment list`, refused by `comment show` as not found, but kept in the plan file for good. A
  thread inside the world view is always shown.
- On the map, a thread is drawn as a comment marker next to the first drawn node or line it's on, or
  in the map's corner for an inside comment. Several threads in one place share one marker with a
  count. Clicking the marker opens its threads; clicking again closes them.
- In the desktop app, the Plan changes panel lists every shown thread of the open plan in its
  comments list, below the change list, in the order they were started. Each row names up to
  three of the comment's nodes and connections that can still be found (then "+N more"), or, for an
  inside comment, where it's inside; its author; how many replies it has; and who replied last.
  With no threads, it says "No comments yet". It collapses on its own, apart from the change list.
- Clicking a row shows the map where its comment marker is drawn, selects the comment's nodes and
  connections there (bringing back a hidden one, as the change list does), and opens only that
  thread.
- A plan never saved keeps its threads until its first save. Save As and renaming a plan carry its
  threads to the new file; a copied plan file carries every thread.
- When another app adds, edits or deletes a note, the desktop shows the change, even while it has
  unsaved plan changes, without losing them.
- `comment list` can be narrowed to the threads on one node or connection (`--on`), or to those
  waiting for an agent (`--waiting`: their last note isn't an agent's). It never shows note text;
  `comment show` does.

**Watch out:** "thread" here is a conversation in a plan, not a thread of the running program. Code
comments about being "safe from any thread" (such as in `ReadSnapshot`) mean the second.

**In code:**

- **Domain** — `NoteThread` and `PlanThreads`
  (`src/Core/VizArchitect.Core/Planning/Feedback/NoteThread.cs`,
  `src/Core/VizArchitect.Core/Planning/Feedback/PlanThreads.cs`), looked up by `ThreadResolver`,
  picked for a view by `ThreadsOnView` and for a list by `ThreadFilters`, placed on the view
  whose marker draws it by `ThreadShownPlace`
  (`src/Core/VizArchitect.Core/Planning/Feedback/`); saved by `PlanNotes`
  (`src/Core/VizArchitect.Core/Editing/PlanNotes.cs`).
- **Data** — the plan file's `threads` (`ThreadFileDocument`,
  `src/Core/VizArchitect.Core/Storage/ThreadFileDocument.cs`), mapped by `ThreadFiles` and read and
  written by `JsonPlanNoteStore` behind `IPlanNoteStore` (`src/Core/VizArchitect.Core/Storage/`).
- **UI** — the open threads beside a marker (`CommentThreadsViewModel`, `CommentThreadViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/`), the Plan changes panel's comments list
  (`PlanCommentsViewModel`, `PlanCommentRowViewModel`,
  `src/Apps/VizArchitect.App.Desktop/Views/PlanCommentsList.axaml`), the markers
  (`src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Comments.cs`), and the "Delete comment"
  question (`src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`).
- **API** — `ThreadDto`, `ListedThreadDto`, `NamedTargetDto`, `ThreadFilter`, `ThreadViewRef`,
  `IOpenSystem.Threads`, `ThreadList`, `Thread`,
  `ThreadsOn` and `NotesChanged` (`src/Core/VizArchitect.Core.Api/`); in the command-line app,
  `comment list` and `comment show`
  (`src/Apps/VizArchitect.App.Cli/Commands/CommentCommands.cs`), printed as `ThreadListOutput`,
  `ThreadSummaryOutput` and `SingleThreadOutput` (`src/Apps/VizArchitect.App.Cli/Output/`).

**Related:**

- **belongs to** [Plan](../plan.md) — a plan has any number of threads
- **is kept in** [Plan File](../../storage/plan-file.md) — with its plan
- **has one** [Comment](comment.md) — the note that starts it
- **has many** [Reply](reply.md) — in the order written
- **has many** [Note](note.md) — its comment and replies
- **doesn't need** [Edit Lock](../../storage/edit-lock.md) — notes are written without it

**Sources:** [Request 020](../../../../specs/020-plan-comments/request.md),
[Request 020 architecture](../../../../specs/020-plan-comments/architecture/),
[Request 022](../../../../specs/022-plan-comments-list/request.md),
`src/Core/VizArchitect.Core/Planning/Feedback/`, `src/Core/VizArchitect.Core/Editing/PlanNotes.cs`,
`src/Core/VizArchitect.Core/Storage/`, `src/Core/VizArchitect.Core.Api/`,
`src/Apps/VizArchitect.App.Desktop/`, `src/Apps/VizArchitect.App.Cli/`
