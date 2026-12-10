# Comment

A comment is the [Note](note.md) that starts a thread in a [Plan](../plan.md). An architect or
agent makes one on one or more nodes and connections of the plan's map (an on-node comment), or
on empty map space, where it's about everything inside the node or world view being viewed (an
inside comment). An architect makes one with Comment in the right-click menu of a box, a line, a
selection or empty space; an agent makes one with `comment add`. Each comment starts a new thread,
which lasts until the comment's author deletes it.

**Also known as:** "on-node comment" and "inside comment" for its two kinds; `Comment` on
`NoteThread`, with where it was made as `ThreadPlace` (`OnItems`, `InsideOf`, `InsideWorld`) in
the domain code; `ThreadPlaceDto` in the API.

**Rules:**
- A comment can only be made in a plan: an open plan in the desktop app, a named plan in the
  command-line app.
- It can be made on every node (every box on every map level, including the steps of a method
  flow) and every connection (a line between two boxes, rolled up or not), whether the plan
  changes it or not.
- Made from a selection, it's on every selected node and connection. Made from empty space, it's
  inside the scope being viewed, or inside the world view itself in the world view.
- Its text can't be blank. In the command-line app, a named node or connection that can't be found
  in the plan refuses the command, saying which one, and nothing is added.
- Making one starts a thread. It doesn't change any plan status and doesn't need the
  [Edit Lock](../../storage/edit-lock.md).
- It names its nodes and connections as the plan named them when it was written. They're looked up
  again in the plan as it stands now each time the plan is opened or read; one the plan moved or
  renamed since isn't found.
- An on-node comment shows only among its nodes' neighbors, never while scoped into a node it's on;
  once per view, on the first copy drawn, and for a group, next to the first item drawn. A comment
  on a line shows only on that exact line, not on the links it stands for. An inside comment shows
  only while viewing its scope, in a corner of the map.
- Deleting a comment deletes its whole thread, replies and all; the desktop asks first.

**Watch out:** "comment" here is only the first note of a thread, not any note; the notes after
it are replies. A comment isn't a [Plan Change](../plan-change.md), even though both are kept in
a plan.

**In code:**

- **Domain** — the `Comment` of a `NoteThread`
  (`src/Core/VizArchitect.Core/Planning/Feedback/NoteThread.cs`), made by `PlanThreads.Start`
  (`src/Core/VizArchitect.Core/Planning/Feedback/PlanThreads.cs`); where it was made is
  `ThreadPlace`, `NoteTarget` and `NoteLine` (`src/Core/VizArchitect.Core/Planning/Feedback/`),
  looked up by `ThreadResolver`
  (`src/Core/VizArchitect.Core/Planning/Feedback/ThreadResolver.cs`).
- **Data** — the first note and the place of a thread in the plan file's `threads`
  (`ThreadFileDocument`, `NoteTargetFileDocument`, `src/Core/VizArchitect.Core/Storage/`).
- **UI** — the Comment menu item (`CommentMenu`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CommentMenu.cs`), and the comment markers drawn by
  `MapCanvas` (`src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Comments.cs`,
  `src/Apps/VizArchitect.App.Desktop/Map/CommentMarkerLayout.cs`).
- **API** — `IOpenSystem.StartThread` with `ThreadPlaceDto`, `NoteTargetRef` and `NoteLineRef`
  (`src/Core/VizArchitect.Core.Api/`); in the command-line app, `comment add` with `--inside`
  (`src/Apps/VizArchitect.App.Cli/Commands/CommentCommands.cs`).

**Related:**

- **is a** [Note](note.md)
- **starts** [Thread](thread.md) — one comment per thread
- **is answered by** [Reply](reply.md)s — any number, in the order written
- **is on** any node on the map and any connection ([Integration](../../integration/integration.md)
  lines, rolled up or not) — one or more; or **is inside** one node or the world view

**Sources:** [Request 020](../../../../specs/020-plan-comments/request.md),
[Request 020 architecture](../../../../specs/020-plan-comments/architecture/),
`src/Core/VizArchitect.Core/Planning/Feedback/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/`,
`src/Apps/VizArchitect.App.Cli/Commands/CommentCommands.cs`
