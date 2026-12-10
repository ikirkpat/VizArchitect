# Note

A note is one piece of feedback written in a [Plan](../plan.md): either the comment that starts a
thread or a reply to it. An architect writes one in the desktop app, or an agent writes one with
the command-line app. It holds its text, written in Markdown, who wrote it, when it was written and
when it was last edited. A note lasts until its own author deletes it, or until the comment that
started its thread is deleted.

**Also known as:** `Note` in the domain code, `NoteDto` in the API, `NoteFileDocument` in the plan
file; "comment" and "reply" for its two kinds.

**Rules:**
- A note's text can't be blank.
- Every note has an author: an email (or the computer login name when no email is found), and
  whether an agent or a person wrote it. Notes from the command-line app are always from an agent;
  notes from the desktop app are always from a person.
- Each app finds the author its own way: the git email of the repository holding the system's
  [Code Location](../../storage/code-location.md) if set, otherwise the person's general git email,
  otherwise the computer login name.
- When a note is written, its author and time are recorded.
- Only a note's own author, in the same kind of app (agent or person), can edit or delete it.
- Editing replaces the text; the old text isn't kept. The note then shows that it was edited, and
  when.
- Deleting a reply removes only that reply. Deleting a comment deletes its whole thread.
- Notes can only be written in a plan (an open plan in the desktop app, a named plan in the
  command-line app). Writing, editing and deleting notes never needs the
  [Edit Lock](../../storage/edit-lock.md), and they're saved straight away.
- A note isn't a [Plan Change](../plan-change.md): it never changes a plan status.

**Watch out:** "comment" can mean any note in everyday talk, but in this product a comment is only
the note that starts a thread; the notes after it are replies. A note's author is not a concept of
its own: it's part of the note.

**In code:**

- **Domain** — `Note` and `NoteAuthor` (`src/Core/VizArchitect.Core/Planning/Feedback/Note.cs`,
  `src/Core/VizArchitect.Core/Planning/Feedback/NoteAuthor.cs`), written, edited and deleted under
  the rules of `PlanThreads` (`src/Core/VizArchitect.Core/Planning/Feedback/PlanThreads.cs`), saved
  by `PlanNotes` (`src/Core/VizArchitect.Core/Editing/PlanNotes.cs`).
- **Data** — each note in a thread of the plan file's `threads`: `NoteFileDocument`
  (`src/Core/VizArchitect.Core/Storage/NoteFileDocument.cs`), mapped by `ThreadFiles`
  (`src/Core/VizArchitect.Core/Storage/ThreadFiles.cs`).
- **UI** — each note in an open thread, with its author, time, "edited" mark, and Edit and Delete
  on the user's own notes (`NoteViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/NoteViewModel.cs`; wording in
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`); the author is found by
  `GitNoteAuthorFinder` (`src/Apps/VizArchitect.App.Desktop/Launching/GitNoteAuthorFinder.cs`).
- **API** — `NoteDto` and `NoteAuthorDto`, `IOpenSystem.EditNote` and `RemoveNote`, and
  `INoteAuthorFinder` (`src/Core/VizArchitect.Core.Api/`); in the command-line app,
  `comment edit` and `comment remove` (`src/Apps/VizArchitect.App.Cli/Commands/CommentCommands.cs`),
  printed as `NoteOutput` (`src/Apps/VizArchitect.App.Cli/Output/NoteOutput.cs`), with the author
  found by `GitNoteAuthorFinder` (`src/Apps/VizArchitect.App.Cli/Running/GitNoteAuthorFinder.cs`).

**Related:**

- **is part of** [Thread](thread.md) — a thread is one comment and its replies
- **takes its author from** [Code Location](../../storage/code-location.md) — its repository's git
  email, when set

**Sources:** [Request 020](../../../../specs/020-plan-comments/request.md),
[Request 020 architecture](../../../../specs/020-plan-comments/architecture/),
`src/Core/VizArchitect.Core/Planning/Feedback/`, `src/Core/VizArchitect.Core/Editing/PlanNotes.cs`,
`src/Core/VizArchitect.Core/Storage/`, `src/Core/VizArchitect.Core.Api/`,
`src/Apps/VizArchitect.App.Desktop/`, `src/Apps/VizArchitect.App.Cli/`
