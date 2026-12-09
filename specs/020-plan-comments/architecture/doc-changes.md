# Architecture doc changes

No new service, shared module or test suite, so no init skill runs. These files change.

## `docs/architecture/services.md`

- **VizArchitect.App.Cli** row, Purpose: append "; reads, starts, replies to, edits and removes
  comments on a plan's nodes and lines with `comment list` (`--on`, `--waiting`), `show`, `add`
  (`--inside`), `reply`, `edit`, `remove`, which save straight away and never take the edit lock;
  finds a note's author with `git config user.email` and marks it as from an agent". Tech Stack:
  add "git (optional, started to read the author's email)".
- **VizArchitect.App.Desktop** row, Purpose: append "; comments on any node, line, selection or
  empty space under a plan (Comment in each right-click menu), shown as a marker per thread group
  (with a count) next to the first drawn item, inside comments in a corner of the map, each thread
  opening beside its marker with its notes as Markdown, a reply box, and Edit and Delete on the
  user's own notes; notes save straight away, also while read only; the other app's notes appear
  without a reload; finds a note's author with `git config user.email`". Tech Stack: add the
  Markdown control package (D5) and "git (optional)".
- **`VizArchitect.Core`** row, Purpose: append "; plan comments (`Planning/Feedback/`: threads,
  notes, their rules, resolving their targets against the planned view, the threads on a view),
  kept in the plan file's `threads` and written by `Editing/PlanNotes` outside `Apply` and the edit
  lock, through `Storage/JsonPlanNoteStore` and `PlanFileRetry`, which every plan file write uses
  to reread the threads on disk".
- **`VizArchitect.Core.Api`** row, Purpose: append "; the thread reads (`Threads`, `Thread`,
  `ThreadsOn`) and note writes (`StartThread`, `Reply`, `EditNote`, `RemoveNote`), `NotesChanged`,
  their DTOs (`ThreadDto`, `NoteDto`, `NoteAuthorDto`, `ThreadPlaceDto`, `NoteTargetRef`,
  `NoteLineRef`, `ThreadViewRef`, `ThreadFilter`), and `INoteAuthorFinder`, which each app
  implements".

## `docs/architecture/service-level-diagram.md`

- Node `SystemFolder` label: `plans/` → `plans/ (+ threads)`.
- New node: `Git[["git\n(optional; author's email)"]]`.
- Arrows: `DesktopApp -.->|"starts git config user.email"| Git` and
  `CliApp -.->|"starts git config user.email"| Git`.
- Arrow labels to `SystemFolder`: desktop "… write on Save while holding the edit lock; plan
  comments written right away without it"; CLI "… write after each change while holding the edit
  lock; `comment` writes right away without it".
- Caveats: add "Comments (threads in a plan file) are the one write that skips the edit lock. Either
  app writes them right away; every plan file write rereads the file's threads and writes only if
  the file didn't change meanwhile, retrying up to 5 times, so neither app's notes are lost." and
  "Both apps may start `git` to read the user's email for a note's author; without git they use the
  login name."
- Relationship Reference: rows `VizArchitect.App.Desktop | git | Process start | GitNoteAuthorFinder
  (Launching/), git -C <code location> config user.email, then --global; 2 s timeout` and the same
  for `VizArchitect.App.Cli` (`Running/GitNoteAuthorFinder`).

## `docs/architecture/external-dependencies.md`

- **System folder**: after the plan file's entries add "and its threads (`threads`: one per thread,
  with its ID, its place (the items it's on, each a plan item or a line between two items with a
  pattern, or the item it's inside, or the world view), and its notes in order, each with its ID,
  Markdown text, author name, whether an agent wrote it, and when it was written and last edited)".
  Add: "Threads are written by either app right away, without the edit lock, through
  `JsonPlanNoteStore`; every write of a plan file rereads its threads and writes only if the file
  didn't change since, retrying up to 5 times. A plan file with no `threads` reads as having none."
- New entry under outside systems: **git** — "The user's own git, if installed, started by each app
  (`git config user.email`, in the code location, then globally) to name a note's author. Read only,
  2-second timeout; missing git or no email falls back to the login name."

## `docs/architecture/modules/VizArchitect.Core.md`

- **Project layout**:
  - `ApiAdapters/`: add "`ThreadMapper` maps threads to their DTOs; `ReadSnapshot` also keeps the
    threads, so the thread reads are safe from any thread; `VizArchitectCoreOptions.NoteAuthorFinder`
    is the app's `INoteAuthorFinder`".
  - `Editing/`: add "`PlanNotes`, held by `OpenSystem`, writes the open plan's threads (start,
    reply, edit, remove) straight away through `IPlanNoteStore`, holds them in memory for a plan
    never saved until `Save` flushes them, carries them to a plan's new file after Save As or an ID
    rename, rereads them when the plan file is touched, and raises `NotesChanged`. `OpenSystem` skips
    the reload when only the open plan file's threads changed".
  - New bullet **`Planning/Feedback/`**: "plan comments. `PlanThreads` (immutable; its rules throw
    `DomainRuleException`: blank text, no such thread or note, not your note), `NoteThread`, `Note`,
    `NoteAuthor`, `ThreadPlace`, `NoteTarget`, `NoteLine`; `ThreadResolver` finds each target in a
    snapshot's planned view and `CodeIndex` (a line by its two ends and a link that rolls up to its
    pattern); `ThreadsOnView` and `ThreadFilters` pick threads for a view or a filter. Depends on
    `Planning/` and `CodeMaps/`'s `CodeIndex`."
  - `Storage/`: add "`IPlanNoteStore` / `JsonPlanNoteStore` read and update a plan file's threads;
    `PlanFileRetry` rereads a plan file and its stamp, applies a change, and writes only if the stamp
    didn't move, up to 5 tries (then an `IOException`); `WritePlan` writes through it, keeping the
    threads on disk. `ThreadFileDocument`, `NoteFileDocument`, `NoteTargetFileDocument` (mapped by
    `ThreadFiles`) are the thread shapes inside `PlanFileDocument.Threads`".
- **Every change goes through `OpenSystem.Apply`**: after the machine code location exception add
  "The second exception is plan comments: `PlanNotes` writes the open plan file's threads right
  away, never through `Apply`, never as unsaved work and never under the edit lock, and raises
  `NotesChanged`, not `Changed` ([decision D1](../../../specs/020-plan-comments/architecture/decisions/notes-write-path/question.md))."
- **Only the edit lock's holder writes**: add "Except threads: either app writes them, and every
  plan file write (threads or plan) goes through `PlanFileRetry`
  ([decision D2](../../../specs/020-plan-comments/architecture/decisions/shared-plan-file/question.md))."
- **Write methods return nothing**: add `PlanNotes`' writes and `NotesChanged`.
- **Ports**: add `IPlanNoteStore` (`Storage/`) and that `INoteAuthorFinder` comes from the app
  through `VizArchitectCoreOptions`, the one port Core doesn't implement
  ([decision D4](../../../specs/020-plan-comments/architecture/decisions/author-lookup/question.md));
  `AddVizArchitectCore` throws `ArgumentException` if it isn't set.
- **The system folder**: a plan file also holds `threads`; a file without it has none.
- **Testing**: `Planning/Feedback/` unit tested in `tests/Core/VizArchitect.Core.Tests/Planning/Feedback/`
  (`PlanThreadsTests`, `ThreadResolverTests`, `ThreadsOnViewTests`, `ThreadFiltersTests`),
  `PlanNotes` in `Editing/PlanNotesTests` with `FakePlanNoteStore` and `FakeNoteAuthorFinder`,
  `JsonPlanNoteStore` and `PlanFileRetry` integration tested in `Storage/` against real files
  (including a change landing between read and write).

## `docs/architecture/modules/VizArchitect.Core.Api.md`

- **Project layout**: add the new DTOs and `INoteAuthorFinder`.
- **One method per user action**: add "`Threads`, `Thread` and `ThreadsOn` are reads, safe from
  any thread. `StartThread`, `Reply`, `EditNote` and `RemoveNote` are writes returning `Task` that
  never take the edit lock and never throw `EditLockedException`; they raise `NotesChanged`, not
  `Changed`. Threads name their items with `PlanItemRef` (as the plan shows them) and lines with
  `NoteLineRef`."
- New paragraph: "`INoteAuthorFinder` is the one interface here that apps implement and Core calls:
  each app passes its own to `AddVizArchitectCore`."
- **The change event**: add "`NotesChanged` is raised after a note write and when another app's
  notes are read; screens re-read the threads."
- **Testing**: `FakeOpenSystem` keeps threads in memory, records note writes (`NoteWrites`), and
  `RaiseNotesChanged(threads)` acts out the other app's note.

## `docs/architecture/components/vizarchitect-app-desktop/`

- `conventions.md`, **The screen**: new bullet "**Plans can be commented on.**" with the behavior in
  the services row above (menus, markers, corner marker, thread panel, own-note Edit and Delete,
  works while read only, other app's notes appear without a reload, only while a plan is open).
  **Layers → Launching**: add `GitNoteAuthorFinder` / `IGitConfig` / `ProcessGitConfig`, the app's
  `INoteAuthorFinder`. **View models**: add "Notes don't raise `Changed`: a level re-reads
  `ThreadsOn` on `NotesChanged`, after each reload and when a plan opens; comment commands don't
  check `CanEdit()`."
- `components.md`: Views (`CommentThreadView`, `CommentDialog`, new `MapText` entries), Map
  (`MapCanvas.Comments.cs`, `CommentMarkerLayout`, `CommentMarker`, `CommentLayer`), View Models
  table (`CommentMenu`, `CommentThreadsViewModel`, `ThreadMatch`, `CommentThreadViewModel`,
  `NoteViewModel`, `CommentDialogViewModel`; `MapLevelViewModel` gains `Comments`, `ThreadView`,
  `TargetOf`; `PlanItemRefs` gains `NoteTargetOf`, `NoteLineOf`), Dialog service (`AskComment`,
  `ConfirmDeleteThread`), Launching (`GitNoteAuthorFinder`), Startup (sets
  `NoteAuthorFinder`), External packages (the Markdown control package).
- `component-diagram.md`: add the comment view models under View Models, `CommentLayer` under Map,
  `GitNoteAuthorFinder` under Launching with an arrow to git.

## `docs/architecture/components/vizarchitect-app-cli/`

- `conventions.md`, **Interface Design**: add `comment` to the groups; "`comment` writes save
  straight away and take no edit lock or `--session`, so they never fail as `locked`" to the
  Exceptions paragraph; the line target form `line:<pattern-id>:<from>-><to>` to "Scopes, boxes and
  link ends are written as text"; `--message` beside `--step-text` as a text option named so because
  `--text` asks for readable output.
- `components.md`: `CommentCommands` row in the command groups table; `OptionNames.Message`, `On`,
  `Waiting`, `Inside`; `CommandFailures.Notes`; `SystemFolderRunner.ChangeNotes`; `ScopeText` line
  targets; `GitNoteAuthorFinder` / `IGitConfig` / `ProcessGitConfig` in Running; the thread output
  records in Output; Startup sets `NoteAuthorFinder`.
- `component-diagram.md`: add `CommentCommands` and `GitNoteAuthorFinder` (arrow to git).
