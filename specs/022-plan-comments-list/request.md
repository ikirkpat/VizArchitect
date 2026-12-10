# Request: A comments list in the Plan changes panel

**Source:** reported directly

> Add a comments list to the desktop app's Plan changes panel. Each row shows the thread's
> nodes/connections, author, reply count and last replier. Clicking a row navigates to where the
> comment shows and opens it.

**Terms used below**

- **Plan changes panel**: the panel on the side of the desktop map, shown while a plan is open,
  that holds the plan's name and its change list. It can be collapsed and resized.
- **Change list**: the tree of plan changes in that panel. Clicking an entry shows its map level,
  brings its box back if it was hidden, selects it and centers the map on it.
- **Comments list**: the new list this request adds to the same panel: one row per shown thread of
  the open plan.
- **Where the comment shows**: the map view a thread's comment marker is drawn in. For an on-node
  comment, that's the view where its first node or line is drawn among its neighbors (never while
  scoped into a node it's on). For an inside comment, it's the node or world view it's inside.
- **Last replier**: the author of the thread's last reply.

**Absolute terms**

- "**Each** row shows the thread's nodes/connections, author, reply count and last replier":
  exceptions allowed. A row for an inside comment shows where it's inside (a node, or the world
  view) instead of nodes and connections. A thread with no replies shows 0 replies and no last
  replier.

**Sketch** (for the idea only; layout is decided later)

```
┌─ Plan changes ───────────────────────┐
│ Add billing service            [▾]   │
│                                      │
│ ▾ ■ OrderSystem        system  mod   │
│   ▾ ■ Billing      component  new    │
│       ■ Invoice         type  new    │
│   ▸ ■ Orders       component  mod    │
│                                      │
│ ── Comments (3) ──────────────────── │
│ ┌──────────────────────────────────┐ │
│ │ 💬 Invoice, Orders → Billing     │ │
│ │ dana@example.com · 2 replies     │ │
│ │ last: 🤖 agent@example.com       │ │
│ └──────────────────────────────────┘ │
│ ┌──────────────────────────────────┐ │
│ │ 💬 Inside Billing                │ │
│ │ 🤖 agent@example.com · 0 replies │ │
│ └──────────────────────────────────┘ │
│ ┌──────────────────────────────────┐ │
│ │ 💬 World view                    │ │
│ │ sam@example.com · 1 reply        │ │
│ │ last: dana@example.com           │ │
│ └──────────────────────────────────┘ │
└──────────────────────────────────────┘

Click "Invoice, Orders → Billing"  ──►  map goes to the Billing level,
                                        selects Invoice and the line,
                                        and opens the marker next to Invoice
                                        with only that thread showing.
```

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will threads get into a plan?**
   An architect adds a comment from the map's right-click menu; an agent uses the command-line
   app. Replies are added under an open thread. **A**

2. **How will an architect see the comments list?**
   While a plan is open, the Plan changes panel shows a comments list below the change list, under
   a "Comments" heading with the number of threads listed. **C**
   1. **How will the panel decide which threads are listed?**
      Every thread of the open plan that's shown on the map: an out-of-date thread (none of its
      nodes or connections can be found) stays hidden, as it is everywhere else. A thread inside
      the world view is always listed. **C** (the hiding rule itself is **A**)
   2. **How will the rows be ordered?**
      In the order the threads were started, oldest first: the order the plan already keeps them
      in. A row doesn't move when someone replies. **C** (Q1)
   3. **How will a row show the thread's nodes and connections?**
      It names the nodes and connections the comment is on that can still be found in the plan,
      as the plan names them now; a connection is named by its two ends. It shows at most the first
      three, then "+N more" for the rest. Nodes or connections that can't be found are left out. An
      inside comment shows where it's inside instead ("Inside Billing", or "World view"). **C** (Q2)
   4. **How will a row show the author?**
      It shows the comment's author (email or login name) and whether an agent or a person wrote
      it. The author is already recorded with every note (**A**); showing it in a row is **C**.
   5. **How will a row show the reply count?**
      The number of replies in the thread, not counting the comment. **C**
   6. **How will a row show the last replier?**
      The author of the thread's last reply, with whether it's an agent or a person. A thread with
      no replies shows no last replier. The last replier is already a known fact about a thread
      (**A**); showing it is **C**.
   7. **How will the list stay current?**
      It updates whenever a note is added, edited or deleted (in this app or another one), and
      whenever plan changes make a thread's nodes found or not found, the same way the map's
      comment markers already do. **B** (markers already follow these; the list must too)
   8. **What will the list show when the plan has no threads?**
      The "Comments" heading stays, with a gray "No comments yet" message, the same way the change
      list says when there are no changes. **C** (Q3)
   9. **How will the list be collapsed?**
      The comments list has its own collapse toggle, apart from the change list's, so each list
      collapses on its own. With the change list collapsed, the comments list sits right under the
      plan's title. **C** (Q3, changed after implementation)

3. **How will clicking a row take the architect to the comment?**
   The map moves to where the comment shows, selects the comment's nodes and connections there,
   and opens the thread. **C**
   1. **How will "where the comment shows" be decided?**
      By the rules the map already uses to draw comment markers: an on-node comment shows next to
      the first of its nodes or lines drawn, in the view that shows its nodes among their
      neighbors; an inside comment shows in a corner of the map while viewing its scope; a world
      view comment shows in the world view. When the comment's nodes are on different map levels,
      the click goes to the level where the marker is drawn first, as the map already decides it.
      **A** (Q4)
   2. **How will the thread be opened?**
      As if its comment marker had been clicked, but with only the clicked thread showing, even
      when other threads share that marker. **B** (opening a marker exists; opening it with one
      chosen thread is new) (Q5)
   3. **Will the comment's nodes and connections be selected on the map?**
      Yes. Every node and connection the comment is on that's drawn in that view is selected, and
      the map centers on them, the way a change list click selects its box. For an inside comment,
      nothing is selected. **C** (Q6)
   4. **What happens if the comment's node isn't drawn in that view?**
      The same as a change list click: a node the architect hid is shown again; a node folded into
      another box is selected on its own line of the folded box, which still acts as its own box.
      **A** (the change list already does this; the comments list reuses that behavior) (Q7)

## Domain model

**Concepts**

| Concept | Status |
|---|---|
| Plan | documented |
| Plan Change (and its change list) | documented |
| Thread | documented |
| Comment (on-node and inside) | documented |
| Reply | documented |
| Note (author: email or login name, agent or person) | documented |
| Folded Box | documented |
| Comments list | new, but part of Thread (see Domain changes) |
| Plan changes panel | a place in the desktop app, not a domain concept |
| Node, connection, world view, hidden box | used as documented under Comment and the Map area |

**Actions**

- **Architect views the comments list**
  - Relationships: the list belongs to the open plan; it lists the plan's threads; each row shows
    its thread's comment's nodes and connections (or its inside scope), its comment's author, its
    replies' count and its last reply's author.
  - Policies: only a thread that's shown on the map is listed (out-of-date threads are not); rows
    follow the order threads were started; a row names at most three nodes or connections, then
    "+N more"; an inside comment's row names its scope instead of nodes; a thread without replies
    has no last replier; with no threads, the list says "No comments yet".
  - Events: when a plan is opened the list is filled; when a note is added, edited or deleted, or
    plan changes alter which nodes can be found, the list updates; when the comments list is
    collapsed, its rows hide; collapsing the change list leaves it shown.
- **Architect clicks a row**
  - Relationships: the row leads to the map view where its thread's comment marker is drawn,
    selects the comment's nodes and connections there, and opens only that thread.
  - Policies: the view is chosen by the existing marker rules (first drawn node or line, among its
    neighbors; or the inside scope; or the world view); a hidden node is shown again and a folded
    node is selected on its line, as a change list click does; only the clicked thread opens, even
    if its marker holds others.
  - Events: after the map shows the view, the nodes are selected and the thread opens.

## Domain changes

- **Redefines: Thread** (from breakdown questions 2, 2.1–2.9 and 3.1–3.4)
  - File: `planning/feedback/thread.md`
  - **Concept doc**, **Rules** section, add:
    - "In the desktop app, the Plan changes panel lists every shown thread of the open plan in its
      comments list, below the change list, in the order they were started. Each row names up to
      three of the comment's nodes and connections that can still be found (then "+N more"), or,
      for an inside comment, where it's inside; its author; how many replies it has; and who
      replied last. With no threads, it says "No comments yet". It collapses on its own, apart from the change list."
    - "Clicking a row shows the map where its comment marker is drawn, selects the comment's nodes
      and connections there (bringing back a hidden one, as the change list does), and opens only
      that thread."
    - Reword the existing rule "isn't listed with the changes" to "isn't listed among the changes
      in the change list", so it doesn't read as contradicting the new comments list.
    - Extend the out-of-date rule: "hidden in both apps" now also covers the comments list.
  - **Related concept docs**: none change.
  - **`README.md`**: no change to the Thread entry.
  - **`ontology.ttl`**: no change. No new concept or relationship; the comments list is a way of
    showing threads, not a concept of its own.

## Non-functional requirements

- **The comments list loads within 3 seconds** (added 2026-12-10). On a large system (the size of
  the MiRead copy), the list's rows show within 3 seconds of a plan being opened, a note being
  added, edited or deleted, or a plan change. Applies to breakdown 2 and 2.7. The map stays usable
  while the list loads.

## Open questions

- **Q1** (breakdown 2.2): How should the rows be ordered? In the order threads were started (how
  the plan keeps them), newest activity first, or grouped by where they are on the map?
  - **Answer:** In the order they were started, oldest first.
- **Q2** (breakdown 2.3): When a comment is on many nodes and connections, should the row list
  them all, or show the first few and "+N more"?
  - **Answer:** The first three, then "+N more".
- **Q3** (breakdown 2.8, 2.9): When the plan has no threads, should the list show an empty message
  ("No comments yet") or be left out? And should the panel's collapse button collapse the comments
  list along with the change list, or should the comments list collapse on its own?
  - **Answer:** Show "No comments yet". The panel's one collapse button collapses both lists
    together.
  - **Changed after implementation:** the user asked for each list to collapse on its own. The
    comments list now has its own collapse toggle.
- **Q4** (breakdown 3.1): When a comment's nodes are on different map levels (for example a
  component and a type inside another component), which level should clicking go to: where the
  marker is drawn first, or somewhere that shows all of them?
  - **Answer:** Where the marker is drawn first, by the map's existing rules.
- **Q5** (breakdown 3.2): When several threads share one comment marker, should clicking a row open
  only that thread, or all the marker's threads with the clicked one brought to view?
  - **Answer:** Only the clicked thread.
- **Q6** (breakdown 3.3): Should clicking a row also select the comment's nodes and connections on
  the map, the way clicking a change selects its box?
  - **Answer:** Yes, select them.
- **Q7** (breakdown 3.4): If the comment's node is hidden by the architect or folded into another
  box, should clicking the row show it, or still go to the view without a visible marker?
  - **Answer:** Do what a change list click does: a hidden node is shown again, and a folded node is
    selected on its own line of the folded box.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** the "Plan changes panel" was first listed as a domain concept; it's a
place in the desktop app, so it's marked as not a concept. The Thread rule "isn't listed with the
changes" was added to the domain changes so it doesn't clash with the new list. Folded Box was
added to the domain model after Q7's answer brought it into the breakdown.
