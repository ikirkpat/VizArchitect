# Request 020: Comments on a plan

**Source:** reported directly

> As an architect, I want to add comments to a node or connection in a plan so that I can send
> feedback to the agent or architect who designed the plan.
>
> As an agent, I want to reply to a comment so that I can respond to feedback from the architect.
>
> As an architect, I want to reply to a comment or earlier reply so that I can continue the dialog
> with the other commenter.
>
> All of this applies only to plan mode unless explicitly state otherwise.
>
> Domain:
> * A comment is a note on a node in a plan.
> * A reply is a note responding to a comment or earlier reply.
> * A thread is a conversation which starts with a comment followed by replys one after another.
>   The order of replies matters since a reply on a reply doesn't make sense coming before what
>   it's replying to.
> * Every note (comment | reply) will record and display the author. Use the git user email to
>   retrieve this. If that can't be resolved, use the session's username (like the user's username
>   on the computer login session). How the user is resolved will most likely change in the future
>   though and be dependant on the particular app being used.
>
> Desktop UX:
> * Add context menu item on every node (whether changed or unchanged) called "Comment". This
>   prompts user with a comment box where they type the text of the comment.
> * Existing comments display in the canvas next to the node, initially as a collapsed circle with
>   a comment icon. Clicking the circle expands to show the comment and thread of responses. A text
>   box at the bottom of the thread lets me add another response to the thread.
> * Comments made on a node show up wherever that node shows up. However, comments on a node don't
>   show when scoped into that node.
> * Comments made on the canvas are seen as being made on the node in which the scope is being
>   viewed. These comments don't show up on the node when looking at the node in the context of
>   it's neighbors; only when scoped into that node. Essentially, if comment was made on node when
>   the node wasn't scoped into, show it only when not scoped into. If comment was made on canvas
>   (empty space) when scoped into that node, show it only when scoped into that node. This is to
>   distinguish between the context in which a comment was made. empty-space comments are usually
>   about the nodes content/children, not the node itself related to it's parents.
> * Comments can be made while having a group of nodes and connections multi-selected. The comment
>   applies to all nodes/connections in the selection.
>
> CLI UX:
> * Add a way for the agent to list all comments. Each record of a comment will show the node(s)
>   and/or connection(s) on which it was made, the author of the comment, the number of replies in
>   the thread and the last person to reply.
> * The agent can list the comment and replies in a given thread.
> * The agent can reply in a thread.
> * The agent can start a thread by commenting on one or more (like multi-selection) nodes. The use
>   case for this is when an agent needs to highlight something significant about a planned change.
>
> If a comment's node can no longer be resolved due to it's node being renamed/re-id'd (ex. It was
> moved but then moved again or moved back), show the comment where it's nodes can be resolved bt
> otherwise, if none can be resolved, just don't show the comment (in desktop or CLI) since that
> comment is out of date now.

## Clarified terms

| Term in the request | What it means |
|---|---|
| "context menu item on **every** node (whether changed or unchanged)" | Every box on every map level, no exceptions: the system, external systems, components, build units, external packages, package groups, namespaces, code folders, code files, types, members, and every step in a method flow (member uses, decisions, loops, try blocks, exits). Lines get it too (Q11). |
| "Comments made on a node show up **wherever** that node shows up" | In every view where the node is drawn, but **once per view**: when the same node is drawn more than once in one view (such as a member used several times in a method flow), its marker goes on the first copy drawn (Q1). |
| "**Every** note … will record and display the author" | Taken as meant: no note without an author. Not asked. |
| "applies to **all** nodes/connections in the selection" | Taken as meant: every selected box and line. Not asked. |
| "if **none** can be resolved, just don't show the comment" | Taken as meant: hidden in both apps. Not asked. |
| "**All** of this applies **only** to plan mode" | Nothing in the request says otherwise, so every part of it needs an open plan (desktop) or a named plan (command-line app). Not asked. |

Words used below:

- **Note**: a comment or a reply.
- **Comment**: the note that starts a thread, made on one or more nodes and connections, or on the
  world view.
- **Reply**: a note added to the end of a thread.
- **Thread**: a comment followed by its replies, in the order they were written.
- **Author**: who wrote a note: an email (or computer login name), plus whether it came from an
  agent (the command-line app) or a person (the desktop app).
- **Node**: a box on the map (see the first row above).
- **Connection**: a line on the map between two boxes, rolled up or not.
- **Scope**: what's being viewed: the world view, or the node whose inside is shown (the system on
  the System level, a component on its level, a build unit or code box on a code level, a member in
  its method flow).
- **On-node comment**: a comment made on nodes and connections (from their menu or a selection).
  Shown where they're drawn among their neighbors, never while scoped into a node it's on.
- **Inside comment**: a comment made on empty map space. It's about the scope's contents, and
  shows only while viewing that scope.
- **Comment marker**: the collapsed circle with a comment icon drawn next to a node or line, or in
  the map's corner for inside comments.

## Breakdown

### Who wrote it

1. **How will the product know who wrote a note?**
   It records the author on the note when it's written: an email or login name, and whether it's
   from an agent or a person. The product has no idea of a user or author today. **(C)**
   1. **How will the email be found?**
      From the git email set for the repository holding the system's code. If there's none there
      (or the code isn't on this machine), from the person's general git settings. If git gives no
      email at all, the computer login name of the person running the app is used. *(Q2)* **(C)**
   2. **How will an agent's notes be told apart from the architect's?**
      Every note written from the command-line app is marked as from an agent, shown next to its
      email (for example "agent (ian@…)"). Notes from the desktop are from a person. *(Q3)* **(C)**
   3. **How will the way an author is found change later?**
      Each app finds its own author, so a future app (such as a VS Code extension) can find it its
      own way. The note keeps only who wrote it, not how that was found. **(C)**
   4. **How will the author be shown?**
      Next to each note, in both apps. **(C)**
   5. **How will the time a note was written be kept?**
      Each note records the date and time it was written, and both apps show it. *(Q4)* **(C)**

### Where comments live

2. **How will comments be kept?**
   In the plan's file, with the plan they were made in, so anyone who opens that plan sees them and
   they travel with the plan wherever it's shared. Other plans and the actual state never see them.
   *(Q5)* **(C)**
   1. **How will comments affect the plan's changes?**
      Not at all. A comment isn't a plan change: it doesn't mark anything modified, doesn't show in
      the change list, and isn't checked or flagged like a change. Commenting on an unchanged node
      leaves it unchanged. Reverting changes, or emptying the plan, leaves its threads alone. **(C)**
   2. **How will a copy of the plan treat its comments?**
      Save As (desktop) and plan copy (command line) carry every thread to the new file. *(Q5)*
      **(C)**
   3. **What happens to the threads when the plan is deleted?**
      They go with it, since they're in its file. **(A)**
   4. **How will adding, editing or deleting a note fit with the edit lock** (only one app can
      change a system at a time)?
      Notes don't need the edit lock. Either app can add, edit or delete notes while the other
      holds it, and neither app's notes are lost when both write to the plan's file. *(Q6)* **(C)**
   5. **How will a note written in the desktop be saved?**
      Straight away, to the plan's file, without saving the plan's other unsaved work. The
      command-line app saves every change straight away already. *(Q7)* **(A, B)**
      1. **What if the plan has never been saved?** (A plan just started in the desktop may not be
         in a file yet.)
         Its notes are held and written with the plan's first save. Until then only that desktop
         sees them; closing the plan without saving loses them with the rest of the plan. *(Q26)*
         **(C)**
   6. **How will each app see notes the other just added, edited or deleted?**
      The command-line app reads the plan's file on every command. **(A)** The desktop today
      reloads the open plan when another app changes its file only if it has no unsaved work. **(A)**
      Notes need more: the desktop picks up the other app's notes even while it has unsaved plan
      changes, without losing those changes, and saving its plan changes never drops notes the other
      app wrote. *(Q6, Q7)* **(B)**

### What a comment points at

3. **How will a comment remember what it was made on?**
   It keeps each node and connection it was made on, named the way the open plan names them when
   the comment is written (an item the plan moved or renamed by its new name and place), and
   whether it's an on-node or inside comment. An inside comment made in the world view is on the
   world view itself. *(Q12)* **(C)**
   1. **How will a node be named?**
      By its place and ID on the map, the way both apps already name items. **(A)**
   2. **How will a connection be named?**
      By its two ends and its pattern, the way the command-line app already names links. A
      rolled-up line is named by the two boxes it's drawn between and its pattern; the comment is on
      that line only, not on the links it stands for. *(Q8)* **(A, C)**

4. **How will the product decide where a comment can still be shown?**
   Each time the plan is opened or read, each node and connection a comment points at is looked up
   in the plan as it stands now. **(C)**
   1. **What happens when some of them can't be found?**
      The comment shows only on the ones that can be found. **(C)**
   2. **What happens when none of them can be found?**
      The thread isn't shown in either app, and isn't listed in the command-line app. It's out of
      date. **(C)**
   3. **What makes a node or connection impossible to find?**
      Anything that changes the name it was saved under: the plan moving, renaming or re-IDing it
      after the comment, reverting a move or rename, reverting the change that added it, or the code
      no longer having it after a refresh. A rolled-up line also can't be found once nothing it
      stood for is left between those two boxes. A removed item the plan still draws (in red) can
      still be found. **(C)**
   4. **What happens to an out-of-date thread later?**
      It's kept for good, never cleaned up. If its node can be found again (for example, a move is
      undone by moving it back), it shows again. *(Q9)* **(C)**

### Desktop: making a comment

5. **How will the architect start a thread on a node?**
   By right-clicking any node in plan mode and choosing **Comment**, which opens a box to type the
   comment in. The menu item is on every node, changed or unchanged, on every level, including
   method-flow steps. The node menu already exists on every level; the item is new. **(B)**
   1. **What if the text is blank?**
      It can't be saved. **(C)**
   2. **How will the architect cancel?**
      By closing the box without saving; nothing is kept. **(C)**
   3. **What kind of text can a note hold?**
      Markdown, of any length, shown formatted in the desktop. *(Q10)* **(C)**

6. **How will the architect comment on a connection?**
   By right-clicking any line in plan mode and choosing **Comment**, the same as a node. Lines
   already have a right-click menu; the item is new. *(Q11)* **(B)**

7. **How will the architect comment on several nodes and connections at once?**
   By selecting them (CTRL+click or the selection box, as today) and choosing **Comment** from the
   menu of any selected item. The one comment is made on every selected node and connection. Multi
   selection and the shared menu already exist. **(A)** The Comment item is new. **(C)**

8. **How will the architect make an inside comment?**
   By right-clicking empty map space and choosing **Comment**. The comment is made on the scope as
   an inside comment: on the system on the System level, the component on a component's level, the
   build unit (or code box) on a code level, the member in its method flow, and on the world view
   itself in the world view. The empty-space menu already exists on every level; the item is new.
   *(Q12)* **(B)**

### Desktop: seeing comments

9. **How will the architect see that something has comments?**
   A comment marker (a collapsed circle with a comment icon) is drawn next to it. **(C)**
   1. **Where will an on-node comment show?**
      In every view where one of its nodes or connections is drawn among other nodes, never while
      scoped into a node it's on. When a node is drawn more than once in one view, only the first
      copy drawn gets the marker. *(Q1)* **(C)**
   2. **Where will a comment made on several nodes and connections show?**
      Once per view, next to the first of them drawn in that view (top-left first). Opening it
      highlights the others drawn in the view. *(Q13)* **(C)**
   3. **How will a node or line with several threads show them?**
      With one marker showing how many threads it has. Opening it shows each thread, one under
      another. *(Q14)* **(C)**
   4. **Where will an inside comment show?**
      Only while viewing its scope, as one marker pinned to a corner of the map, with a count,
      holding every inside comment for that scope. *(Q15)* **(C)**
   5. **Where will a comment on a connection show?**
      Next to its line, only where that exact line is drawn. A comment on a link doesn't show on
      the rolled-up line that holds it on a higher level, and a comment on a rolled-up line doesn't
      show on the links inside it. *(Q8)* **(C)**
   6. **What happens when a commented node or line isn't drawn** (inside a closed box, hidden, or
      left out by Diffs Only or a View toggle)?
      Its marker isn't shown until it's drawn again. A closed box doesn't show markers for what's
      inside it. *(Q16)* **(C)**
   7. **What happens when no plan is open?**
      No markers and no Comment menu items. Closing the plan takes the markers away. **(C)**

10. **How will the architect read a thread?**
    By clicking its marker. It opens to show the comment, then each reply in the order written,
    each with its author, the time it was written, and whether and when it was edited. **(C)**
    1. **How will the architect close it again?**
       By clicking its circle again. Clicking elsewhere leaves it open, so several can be open at
       once. *(Q17)* **(C)**

### Replying

11. **How will the architect reply?**
    In the text box at the bottom of an open thread. The reply goes at the end of the thread, after
    every note already in it, with the architect as author. A blank reply can't be added. **(C)**
    1. **How will a reply to an earlier reply work?**
       The same way: a thread is one line of notes, so every reply follows the last note. Nothing
       branches. **(C)**

12. **How will the agent reply?**
    With a command-line command that names the thread and gives the text. The reply goes at the end
    of the thread, marked as from an agent. Plan only. A blank reply, or an out-of-date or unknown
    thread, is refused. **(C)**

### Editing and deleting notes

13. **How will an author edit their own note?** *(Q22)*
    In the desktop, from the note in an open thread; in the command-line app, with a command that
    names the thread and the note and gives the new text. The text is replaced; the old text isn't
    kept. Blank text is refused. **(C)**
    1. **What counts as a note being the author's own?**
       Same author and same kind: the desktop can change a person's note with the email it finds,
       and the command-line app can change an agent's note with the email it finds. Neither app can
       change the other kind's notes, even with the same email. *(Q24)* **(C)**
    2. **How will others know a note was edited?**
       It shows that it was edited, and when. *(Q25)* **(C)**

14. **How will an author delete their own note?** *(Q22)*
    The same places as editing (13), with the same rule for what's their own (13.1). **(C)**
    1. **What happens when the deleted note is a reply?**
       Only that reply is removed; the rest of the thread stays in order. **(C)**
    2. **What happens when the deleted note is the comment that starts the thread?**
       The whole thread, every reply included, is deleted. The desktop asks first. *(Q23)* **(C)**

### Command-line app

15. **How will the agent see the comments in a plan?**
    With a command that lists the plan's threads. Plan only. Each one shows **(C)**:
    - an ID to name the thread by in other commands,
    - the nodes and connections it's on, as they're named in the plan now (only the ones that can
      still be found), and whether it's an on-node or inside comment (or on the world view),
    - the comment's author (agent or person, and email),
    - how many replies it has,
    - who wrote the last reply (none if there are no replies).
    1. **Which threads are left out?**
       Out-of-date ones (4.2). **(C)**
    2. **Will the list show the comment's text?**
       No; the agent reads the thread to see it. *(Q18)* **(C)**
    3. **How will the agent narrow the list?** *(Q19)*
       - To the threads on a given node or connection. **(C)**
       - To the threads waiting for an agent: those whose last note isn't from an agent. **(C)**

16. **How will the agent read one thread?**
    With a command that names the thread and shows the comment and every reply, in order, each with
    an ID, its author, the time written, whether and when it was edited, and its text. An
    out-of-date or unknown thread is refused as not found. **(C)**

17. **How will the agent start a thread?**
    With a command that names one or more nodes and connections, and gives the text. The comment is
    made on them, marked as from an agent. Plan only. *(Q20)* **(C)**
    1. **How will the agent make an inside comment?**
       With an option on the same command saying the comment is inside the one node named (or on
       the world view, with no node named). *(Q21)* **(C)**
    2. **What if a named node or connection can't be found in the plan?**
       The command is refused, saying which one, and nothing is added. **(C)**
    3. **What if the text is blank?**
       The command is refused. **(C)**

## Domain model

| Concept | Status |
|---|---|
| Note (a comment or a reply): text, author, time written, time edited | new |
| Comment | new |
| Reply | new |
| Thread | new |
| Author | part of Note: an email or login name plus agent or person; found by each app its own way; not a concept of its own |
| [Plan](../../docs/domain/planning/plan.md) | documented; now holds threads |
| [Plan Change](../../docs/domain/planning/plan-change.md) | documented; unchanged (comments aren't plan changes) |
| [Plan File](../../docs/domain/storage/plan-file.md) | documented; now holds the plan's threads |
| [Edit Lock](../../docs/domain/storage/edit-lock.md) | documented; notes don't need it |
| [Code Location](../../docs/domain/storage/code-location.md) | documented; its repository's git email is the first source of an author |
| Node: [System](../../docs/domain/map/system.md), [External System](../../docs/domain/map/external-system.md), [Component](../../docs/domain/map/component.md), [Build Unit](../../docs/domain/map/build-unit.md), [External Package](../../docs/domain/map/external-package.md), [Package Group](../../docs/domain/map/package-group.md), [Namespace](../../docs/domain/map/code/namespace.md), [Code Folder](../../docs/domain/map/code/code-folder.md), [Code File](../../docs/domain/map/code/code-file.md), [Type](../../docs/domain/map/code/type.md), [Member](../../docs/domain/map/code/member.md) | documented |
| [Method Flow](../../docs/domain/map/code/flow/method-flow.md) and its steps ([Member Use](../../docs/domain/map/code/flow/member-use.md), [Decision](../../docs/domain/map/code/flow/decision.md), [Loop](../../docs/domain/map/code/flow/loop.md), [Try Block](../../docs/domain/map/code/flow/try-block.md), [Exit](../../docs/domain/map/code/flow/exit.md)) | documented |
| Connection: [Integration](../../docs/domain/integration/integration.md) (a line, rolled up or not) | documented |
| [Actual State](../../docs/domain/map/actual-state.md) | documented; a comment's nodes are looked up in the plan's view of it |
| World view | in the product as a map level; an inside comment can be on it; not a concept of its own |
| Scope, on-node comment, inside comment | screen and comment terms: whether a comment is on-node or inside is a rule of Comment |
| Comment marker, Comment menu item | screen parts, not domain concepts |

**Find the author** (1)
- Relationships: an app finds the author *for* each note it writes, *from* the git settings of the
  system's code repository, the person's git settings, or the computer login.
- Business policies: the code repository's git email **if** set; **otherwise** the general git
  email; **otherwise** the login name. Notes from the command-line app are **always** marked as from
  an agent; from the desktop, from a person.
- Business events: **when** a note is written, its author and time are recorded.

**Start a thread** (5, 6, 7, 8, 17)
- Relationships: an architect or agent writes a comment *on* one or more nodes and connections, or
  *inside* a scope, *in* a plan; it starts a thread *in* that plan.
- Business policies: **only** in plan mode. Allowed on **every** node and line, changed or
  unchanged. Made on **all** selected nodes and connections. From empty space, made inside the
  scope (the world view itself in the world view). Text can't be blank. A named item that can't be
  found refuses the command. Doesn't change any plan status. Doesn't need the edit lock.
- Business events: **when** the comment is saved, the thread exists and its marker appears.

**Reply** (11, 12)
- Relationships: an architect or agent writes a reply *to* a thread; it follows the last note.
- Business policies: **only** in plan mode. Always added at the end; threads never branch. Text
  can't be blank. Doesn't need the edit lock.
- Business events: **when** a reply is added, it becomes the thread's last note and its author the
  last person to reply.

**Edit a note** (13)
- Relationships: an author changes the text *of* their own note.
- Business policies: **only** the note's own author and kind (person in the desktop, agent in the
  command-line app). Text can't be blank. The old text isn't kept.
- Business events: **when** edited, the note shows that it was edited and when.

**Delete a note** (14)
- Relationships: an author deletes their own note *from* a thread.
- Business policies: **only** the note's own author and kind. Deleting a reply removes only it.
  Deleting the comment deletes the whole thread; the desktop asks first.
- Business events: **when** deleted, the note (or thread) is gone from both apps.

**Save and share notes** (2)
- Relationships: a plan's file holds its threads; Save As and plan copy carry them.
- Business policies: notes are saved straight away and don't need the edit lock; neither app's
  notes are lost when both write. A never-saved plan's notes wait for its first save.
- Business events: **when** another app adds, edits or deletes a note, the desktop shows it, even
  with unsaved plan changes, without losing them.

**Show comments on the map** (9, 10)
- Relationships: a marker is drawn *next to* a node or line a thread is on, or *in the corner* of
  the scope it's inside.
- Business policies: shown **only** while a plan is open and the item is drawn. An on-node comment
  shows **only** among its nodes' neighbors, never while scoped into a node it's on; once per view,
  on the first copy drawn, and for a group, next to the first item drawn. An inside comment shows
  **only** while viewing its scope. A line's comment shows **only** on that exact line. Several
  threads share one marker with a count.
- Business events: **when** the architect clicks a marker, its threads open; **when** they click it
  again, they close.

**Look up a comment's nodes** (3, 4)
- Relationships: a comment points *at* nodes and connections, named as the plan named them when it
  was written; they're looked up *in* the plan as it stands now.
- Business policies: shown on the ones found; **if none** is found, hidden in both apps but kept
  for good.
- Business events: **each time** the plan is opened or read, the lookup is done again.

**List threads** (15)
- Relationships: an agent lists the threads *of* a plan, optionally *on* one node or connection, or
  waiting for an agent.
- Business policies: **only** under a named plan. Out-of-date threads are left out. No comment text
  in the list.
- Business events: none; it only reads.

**Read a thread** (16)
- Relationships: an agent reads the notes *of* one thread.
- Business policies: an out-of-date or unknown thread is refused as not found.
- Business events: none; it only reads.

## Domain changes

**Adds** (area `Planning/Feedback`):

- **Note** (from 1, 13, 14): a piece of feedback written in a plan, a comment or a reply, holding
  its Markdown text, its author (an email or login name, and whether an agent or a person wrote
  it), when it was written and when it was last edited.
  `/mich-docs-init-domain-concept "Note" Planning/Feedback`
- **Comment** (from 3, 5–8, 17): the note that starts a thread, made on one or more nodes and
  connections of a plan, or inside the node or world view being viewed.
  `/mich-docs-init-domain-concept "Comment" Planning/Feedback`
- **Reply** (from 11, 12): a note added to the end of a thread, answering the notes before it.
  `/mich-docs-init-domain-concept "Reply" Planning/Feedback`
- **Thread** (from 2, 4, 15, 16): a conversation kept in a plan, made of one comment and its replies
  in the order they were written, shown only while at least one of its comment's nodes or
  connections can still be found.
  `/mich-docs-init-domain-concept "Thread" Planning/Feedback`

**Redefines:**

- **Plan** (from 2) — `planning/plan.md`
  - **Concept doc**:
    - Description: after "A reviewer opens it to see the system as if the changes were built, with
      each change colored by its status." add "Reviewers and agents leave comments on its nodes and
      connections, which stay with the plan as threads."
    - **Rules:** add "A plan has any number of threads. They aren't plan changes: they never change
      a plan status, aren't listed with the changes, aren't checked or flagged, and reverting or
      emptying the plan leaves them alone." Change "Starting, editing, reverting changes in and
      deleting a plan need the system's Edit Lock, like any change; reading one never does." to add
      "Adding, editing and deleting notes never need it." Update the command-line bullet to say the
      plan's threads are listed, shown, started, replied to, edited and deleted with commands
      (names decided by the design).
    - **Related:** add "**has many** [Thread](feedback/thread.md) — the feedback left on it".
  - **Related concept docs**: none beyond what the new concepts' docs add.
  - **`README.md`**: change Plan's entry to "a named set of proposed changes to one system, kept in
    a plan file (in its system folder by default, or anywhere a planner saves it) as a difference
    from its actual state, which a planner starts, changes and deletes and a reviewer opens to see
    the system as if the changes were built and to comment on it."
  - **`ontology.ttl`**: update Plan's `rdfs:comment` to match, and add a `hasThread` relationship
    from Plan to Thread (if the init skill hasn't already added it with Thread).
- **Plan File** (from 2, 2.2, 2.5, 2.6) — `storage/plan-file.md`
  - **Concept doc**:
    - Description: "its details and its changes" becomes "its details, its changes and its
      threads".
    - **Rules:** "A plan file holds exactly one plan." gains "with its threads". Save As and copy
      rule: add "with every thread". Change "When another app changes the open plan's file and
      there's no unsaved work, the desktop app reloads it." to add "Notes are written to the file
      straight away, without the edit lock; the desktop shows notes another app wrote even while it
      has unsaved work, and saving never drops them. A plan never saved keeps its notes until its
      first save."
    - **Related:** add "**holds** [Thread](../planning/feedback/thread.md)s — of its plan".
  - **`README.md`**: change Plan File's entry to "the `.vap` file that holds one plan and its
    threads, kept in its system folder's plans folder or anywhere a planner saves it, pointing by a
    relative path to the system file it belongs to, which is only the default system to open it
    with."
  - **`ontology.ttl`**: update Plan File's `rdfs:comment` to match, and add a `holdsThread`
    relationship from Plan File to Thread.
- **Edit Lock** (from 2.4) — `storage/edit-lock.md`
  - **Concept doc**:
    - **Rules:** change "At most one app holds a system's edit lock, and only that app can change
      the system." to add "Notes on a plan are the exception: either app can add, edit or delete
      them while another app holds the lock." Change the command-line "refuses changes" rule to
      say note commands aren't refused.
  - **Related concept docs**: Thread's doc gets "**doesn't need** Edit Lock" (written by the init
    skill).
  - **`README.md`**: change Edit Lock's entry to "which app may change a system right now: one app
    at a time holds it, and while one does, every other app can only read the system and add,
    edit or delete notes on a plan."
  - **`ontology.ttl`**: update Edit Lock's `rdfs:comment` to match.

## Non-functional requirements

- Comments must stay with the plan, so the architect and the agent see the same threads whichever
  app they use and wherever the plan is shared (stated: the agent reads the architect's comments;
  Q5).
- An architect and an agent will comment on the same plan at the same time, with both apps open.
  A note written in one app must never be lost because of the other app's work, and must never
  cost the architect unsaved plan changes (implied by the back-and-forth the request describes;
  Q6, Q7).
- Every note shows who wrote it, whether that was an agent, and when (stated; Q3, Q4).
- Only a note's own author, through the same kind of app, can edit or delete it (Q24).

## Open questions

- **Q1** (Clarified terms, 9.1): When one node is drawn several times in one view (such as a
  member used in several places in a method flow), which copy gets the comment marker?
  - **Answer:** The first one drawn.
- **Q2** (1.1): Which git email is used: the person's general git settings on the machine, or the
  settings of the repository that holds the system's code?
  - **Answer:** The code repository's settings (falling back to the general setting, then the
    login name).
- **Q3** (1.2, 12): An agent usually runs the command-line app on the architect's own machine, so
  it gets the same git email. How should the agent's notes be told apart?
  - **Answer:** Every note written from the command-line app is marked as from an agent.
- **Q4** (1.5): Should each note keep and show the date and time it was written?
  - **Answer:** Keep it and show it.
- **Q5** (2, 2.2): Should threads be kept inside the plan file, and should Save As and plan copy
  carry the threads to the new file?
  - **Answer:** In the plan file, and copies keep them.
- **Q6** (2.4): Should notes follow the edit lock like any change, or be allowed while another app
  holds it?
  - **Answer:** Notes skip the lock; notes from both apps end up in the plan file without losing
    either side's.
- **Q7** (2.5): In the desktop app, should a note be saved the moment it's added, or wait for
  File → Save?
  - **Answer:** Saved straight away.
- **Q8** (3.2, 9.5): What is a comment on a rolled-up line on, and does a comment on a link show
  on the rolled-up line that holds it?
  - **Answer:** The line itself only (between those two boxes, with its pattern). A link's comment
    doesn't climb to rolled-up lines.
- **Q9** (4.4): Should comments that can no longer be found be kept forever, or cleared out?
  - **Answer:** Kept forever.
- **Q10** (5.3): Is a note plain text or formatted? Is there a length limit?
  - **Answer:** Markdown, no limit.
- **Q11** (6): Should a line's own right-click menu get **Comment** too?
  - **Answer:** Yes, lines get Comment too.
- **Q12** (3, 8): What is an empty-space comment in the world view on?
  - **Answer:** The world view itself.
- **Q13** (9.2): For a comment on several nodes and connections, should its marker show next to
  each, or once? If once, where?
  - **Answer:** Once, next to the first of them drawn in the view (top-left first); opening it
    highlights the others.
- **Q14** (9.3): When a node has several threads, one marker per thread or one with a count?
  - **Answer:** One marker with a count.
- **Q15** (9.4): Where should an inside comment's marker go?
  - **Answer:** A fixed corner of the map.
- **Q16** (9.6): When a commented node isn't drawn, should its marker show on the closed box
  holding it?
  - **Answer:** No, it isn't shown.
- **Q17** (10.1): How does an open thread close?
  - **Answer:** Only by clicking its circle again.
- **Q18** (15.2): Should the agent's list of threads show the comment's text?
  - **Answer:** No, only the fields the request names.
- **Q19** (15.3): Should the agent be able to filter the list?
  - **Answer:** Yes: by node (or connection), and to threads waiting for an agent (last note not
    from an agent).
- **Q20** (17): Can the agent start a thread on connections too?
  - **Answer:** Yes, nodes and connections.
- **Q21** (17.1): Can the agent make an inside comment?
  - **Answer:** Yes, with an option on the start-thread command.
- **Q22** (13, 14): Should anyone be able to edit or delete a note, or mark a thread as dealt with?
  - **Answer:** Authors can edit and delete their own notes. No resolving threads.
- **Q23** (14.2): When an author deletes the comment that starts a thread, what happens to its
  replies?
  - **Answer:** The whole thread goes (the desktop asks first).
- **Q24** (13.1): What counts as a note being someone's own?
  - **Answer:** Same author and same kind of app: the desktop changes a person's notes with its
    email, the command-line app changes an agent's notes with its email.
- **Q25** (13.2): Should an edited note show that it was edited?
  - **Answer:** Yes, it shows "edited" and when.
- **Q26** (2.5.1): What happens to a note added to a desktop plan that has never been saved?
  - **Answer:** It waits for the plan's first save; until then only the desktop sees it.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

Fixed while checking: added Code Location and the world view to the Domain model (C2); added Edit
Lock to Domain changes, since notes now skip it, and made Plan File's change definite after Q5
(C3); added Q23–Q26, which came up from the answers to Q22 and Q7, and asked them (C4).
