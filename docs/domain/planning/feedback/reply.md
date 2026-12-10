# Reply

A reply is a [Note](note.md) added to the end of a thread, answering the notes before it. An
architect writes one in the reply box under an open thread in the desktop app; an agent writes one
with `comment reply`. It lasts until its own author deletes it, or until the thread's
[Comment](comment.md) is deleted, which takes every reply with it.

**Also known as:** `Replies` of `NoteThread` in the domain code.

**Rules:**
- A reply can only be written in a plan: an open plan in the desktop app, a named plan in the
  command-line app.
- A reply is always added at the end of its thread, after the last note; threads never branch.
- Its text can't be blank.
- When a reply is added, it becomes the thread's last note, and its author the last one to reply.
- Deleting a reply removes only that reply; the rest of the thread stays.
- Writing, editing and deleting a reply never needs the [Edit Lock](../../storage/edit-lock.md).

**In code:**

- **Domain** — the `Replies` of a `NoteThread`
  (`src/Core/VizArchitect.Core/Planning/Feedback/NoteThread.cs`), added by `PlanThreads.Reply`
  (`src/Core/VizArchitect.Core/Planning/Feedback/PlanThreads.cs`).
- **Data** — the notes after the first in a thread of the plan file's `threads`
  (`ThreadFileDocument`, `NoteFileDocument`, `src/Core/VizArchitect.Core/Storage/`).
- **UI** — the reply box and Reply button under an open thread (`CommentThreadViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CommentThreadViewModel.cs`; wording "Reply" and
  "Reply… (Markdown)" in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`).
- **API** — `IOpenSystem.Reply` (`src/Core/VizArchitect.Core.Api/IOpenSystem.cs`); in the
  command-line app, `comment reply`
  (`src/Apps/VizArchitect.App.Cli/Commands/CommentCommands.cs`).

**Related:**

- **is a** [Note](note.md)
- **belongs to** [Thread](thread.md) — after its comment, in the order written
- **answers** [Comment](comment.md) — and the replies before it

**Sources:** [Request 020](../../../../specs/020-plan-comments/request.md),
[Request 020 architecture](../../../../specs/020-plan-comments/architecture/),
`src/Core/VizArchitect.Core/Planning/Feedback/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core.Api/IOpenSystem.cs`, `src/Apps/VizArchitect.App.Desktop/`,
`src/Apps/VizArchitect.App.Cli/Commands/CommentCommands.cs`
