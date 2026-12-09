# System architecture: Comments on a plan

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DMenu["Comment in box, line, selection and empty-space menus NEW"]
    DMarks["markers: one per thread group, count per item, inside threads in a corner NEW"]
    DThread["thread panel next to its marker: notes as Markdown, reply, edit, delete NEW (D5)"]
    DAuthor["Launching: GitNoteAuthorFinder, person NEW (D4)"]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    CCmd["comment list / show / add / reply / edit / remove NEW"]
    CRun["SystemFolderRunner.ChangeNotes: no save, no lock NEW"]
    CAuthor["Running: GitNoteAuthorFinder, agent NEW (D4)"]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    AReads["Threads, Thread, ThreadsOn(view) NEW (D3), any thread"]
    AWrites["StartThread, Reply, EditNote, RemoveNote NEW, Task, no edit lock"]
    AEvent["NotesChanged event NEW"]
    APort["INoteAuthorFinder NEW: implemented by each app (D4)"]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Fb["Planning/Feedback: threads, notes, rules, resolving targets, threads on a view NEW"]
    Notes["Editing: PlanNotes, its own write path beside Apply NEW (D1)"]
    Store["Storage: JsonPlanNoteStore, PlanFileRetry NEW (D2); WritePlan keeps threads CHANGED"]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Desktop -. AuthorFor .-> Git[[git]]
  Cli -. AuthorFor .-> Git
  Core --> Files[(plan file .vap: + threads)]
```

No new services, projects or data stores. The plan file gains a `threads` list. Both apps start
`git` for the first time, only to read the author's email.

**Nuances**

- **Notes have their own write path (D1).** `OpenSystem` holds a `PlanNotes`. Its writes never go
  through `Apply`, never take the edit lock, never join the unsaved work, and never raise `Changed`.
  They raise `NotesChanged` instead. So adding a note works while another app holds the lock (the
  desktop's read-only mode included), never puts `*` in the window title, and never reloads the map.
- **Every plan file write rereads the threads on disk (D2).** A note write and a plan save both go
  through `PlanFileRetry`: read the file and its stamp, make the change (a plan save keeps the
  threads it just read, never ones from memory), check the stamp again just before the move, and
  start over if it moved, up to 5 times. After that it fails as a disk error ("… is being written by
  another app; try again."). There's a tiny window between the last check and the move; D2 took it
  on knowingly.
- **A plan never saved holds its notes (Q26).** While the open plan has no file yet, `PlanNotes`
  keeps its threads in memory, and `OpenSystem.Save` writes them right after the plan's first save.
  Closing or discarding the plan drops them with it.
- **Threads follow the plan's file (Q5).** `plan copy` copies the file as it is, so threads come
  along. Save As and a plan ID change that renames the file write the plan at a new place:
  `OpenSystem` then calls `PlanNotes.CarryOver(oldFile, newFile)`, so the threads move too.
- **The other app's notes arrive without a reload.** When the open plan's file is touched,
  `OpenSystem` first lets `PlanNotes` reread its threads (raising `NotesChanged` if they differ),
  then checks whether anything but the threads changed. If only threads changed, it takes the new
  stamp and skips the reload, so the map isn't reloaded and the "reloaded" toast doesn't show. This
  happens whether or not there's unsaved work.
- **Targets are named as the plan shows them.** A comment's nodes are `PlanItemRef`s (the same
  shape the desktop already sends for removing a selection) and its lines are `NoteLineRef`s (two
  `PlanItemRef` ends and a pattern ID, so a rolled-up line is the line between those two boxes,
  Q8). Core normalizes the two ways of naming one item (a build unit as `ForBuildUnit` or as a code
  box for its owner). Each read resolves every target against the planned view of the last
  `Changed`; a thread with no target found is left out but kept in the file for good (Q9).
- **A member use in a flow is a copy of its member.** Commenting on a member-use step comments on
  the member it uses; its marker shows on the first copy drawn (Q1). Other steps (decisions, loops,
  try blocks, exits) are commented on as steps.
- **Core picks the threads, the level places the markers (D3).** `ThreadsOn(view)` gives a view's
  on-node threads (never the scope's own) and its inside threads. The level keeps only targets it
  draws (not hidden, not inside a closed box, not left out by Diffs Only, Q16) and the map puts one
  marker per thread group on its top-left drawn item (Q13), counting threads per item (Q14).
- **Each app finds its own author (D4).** Core.Api defines `INoteAuthorFinder`; each app passes its
  own to `AddVizArchitectCore`. Both run `git config user.email` in the code location in use, then
  without it, then use the login name. The desktop's says "person", the command line's says
  "agent". Core keeps the answer for the open system's life.
- **Own notes only (Q24).** A note is the caller's when its author name and agent flag both match
  the app's author. Core checks it on edit and delete, and marks `NoteDto.IsMine` for the desktop.
- **Markdown is drawn by a package control (D5).** Only the thread panel formats notes; the text is
  stored and printed raw. The package must support Avalonia 12.2; pick it at implementation.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How do notes get written, given they skip the edit lock and save straight away? | [notes-write-path](decisions/notes-write-path/question.md) | Decided: A. Own write path |
| D2 | How do two apps write the same plan file without losing each other's notes? | [shared-plan-file](decisions/shared-plan-file/question.md) | Decided: B. Check and retry |
| D3 | How does a map level learn which threads to show, and on what? | [level-threads-read](decisions/level-threads-read/question.md) | Decided: A. One read per view |
| D4 | Where and how is a note's author found? | [author-lookup](decisions/author-lookup/question.md) | Decided: C. Each app finds it |
| D5 | How does the desktop show a note's Markdown? | [markdown-display](decisions/markdown-display/question.md) | Decided: A. Ready-made Avalonia control |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: added the "only threads changed" check to the save-and-share flow, so the
desktop doesn't reload on every note (C1, from request action "Save and share notes"); added
`PlanItemRef`, the plan's `Plan` and `PlanFile` and the code index to the Core class diagram (C2);
added `NotesChanged` and `INoteAuthorFinder` to the Core.Api contract, since flows use them (C3);
added the external dependencies change for git and the desktop's external packages change for the
Markdown package (C4); recorded the second `Apply` exception and the apps implementing a Core.Api
port as decided departures (D1, D4) rather than silent ones (C5).
