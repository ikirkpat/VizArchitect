# Request: two links between the same two boxes, one each way, are drawn as two lines

**Source:** reported directly (bug 004, `symptoms.md` and `root-cause.md` in this folder)

A user opens a system in the desktop app, goes to the world view, and has two links between the
system and an outside system: one from the system to the payment service, and one from the payment
service back to the system (its webhook). They must see two separate lines between the two boxes,
side by side, one for each direction, each with its own arrowhead and its own label, and be able to
click and select each one on its own. Today both links are drawn along the same path, with their
labels on the same spot, so they look like one line with an arrowhead at each end, and only one of
them can ever be clicked.

The same holds on every level of the map, not only the world view: any two boxes with lines both
ways (two build units with links each way, two types or members that call each other) show one line
per direction, side by side.

## Breakdown

1. **How will a user see the links between two boxes that are linked both ways?** As separate
   lines side by side, one per direction, each with its arrowhead at its own target box and its
   own label, on every level of the map. **B** (today the lines for the two directions are drawn on
   the same path, so they look like one line with an arrowhead at each end, and their labels sit on
   top of each other; lines that all run the same way are already drawn side by side)
   1. **How will the user tell which line goes which way?** By its arrowhead, which points at its
      own target box, and its label, which sits on its own line, apart from the other's. **B**
      (today the arrowheads seem to belong to one line and the labels overlap)
   2. **How will lines between the same two boxes look when there are more than two, running both
      ways?** Every line is drawn apart from every other, side by side and evenly spaced, whatever
      way each runs. **B** (today lines running opposite ways can land on each other)
2. **How will a user pick one of the two links?** By clicking its own line (or its label), which
   selects that link alone; the other link can be clicked just as well. **B** (today only one of
   the two can ever be picked, anywhere along the line; the other can't be reached by clicking)
3. **How will a user act on a picked link?** As for any link today: its menu, its breakdown,
   removing it, commenting on it. **A** (unchanged once each link can be picked)

## Domain model

| Concept | Status |
|---|---|
| Integration (link) | documented |
| System | documented |
| External System | documented |
| Build Unit | documented |
| Type | documented |
| Member | documented |

**See links both ways** (1)
- Relationships: an Integration runs from its source item to its target item; two Integrations
  between the same two items, one each way, are each shown as their own line.
- Policies: every line between the same two items is drawn apart from the others, **whatever**
  direction it runs; each line's arrowhead is at **its own** target.
- Events: none new.

**Pick a link** (2)
- Relationships: a click on a line picks the one Integration that line shows.
- Policies: **each** line can be picked on its own.

**Act on a picked link** (3)
- Relationships: unchanged.

## Domain changes

None. The Integration doc already says each link is shown as a line with an arrowhead from its
source box to its target box, and that two systems may have one link each way; drawing them apart
is that rule actually holding. No concept changes meaning.

## Non-functional requirements

None.

## Open questions

- **OQ1** (1): Which other view also shows the overlap? (From `symptoms.md`.)
  - **Answer (2026-12-16, from the investigation):** every view. All levels of the map draw their
    lines the same way, so any two boxes with lines both ways overlap: the world view, build units
    on a component's level, and types or members on a code level.
- **OQ2** (2): Can clicking ever reach the link underneath, for example near one end, or only ever
  the one on top? (From `symptoms.md`.)
  - **Answer (2026-12-16, from the investigation):** only ever the one on top. Both lines cover the
    same whole path, so a click anywhere on it, near either end or on the label, picks the same
    link.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase (classes, files, tables, endpoints, services, frameworks). Everything is in domain language.

**Fixed while checking:** C4: both `[NEEDS CLARIFICATION]` markers from `symptoms.md` are recorded
as OQ1 and OQ2, answered from the investigation's evidence (see `root-cause.md`).
