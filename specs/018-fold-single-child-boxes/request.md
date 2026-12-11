# Request: Fold open boxes that show only one box

**Source:** reported directly

> If an expanded group is only rendered with 1 node (i.e. a namespace with only 1 class shown, a
> class with only 1 method shown) in it's content, fold the labels of those groups up to show the
> path of parents but only with 1 group.
>
> Each level in the path of parents will be listed on it's own line tabbing over each level
>
> For example:
>
> Nodes Storage nested in MiRead nested in Core where Storage contains 2 classes (MiReadContext and
> User) would display as shown in the image:
>
> [Image: one box whose header lists "Core", then "MiRead" indented under it, then "Storage"
> indented under that; inside the box are two class boxes, MiReadContext and User.]
>
> In order to still allow me to interract with each level as if it's a distinct node, if I drag a
> node over one of the labels in the list, it allows me to drop the item in that node specifically
> which will trigger a re-evaluation of the folding-in of that hierarchy. Similarly, clicking a
> specific label line opens a context menu for that label's node.
>
> If lines are rendered as pointing directly to a node within that list, that node does not fold
> in. That way the line's destination can be accurately portrayed. Once the line is hidden or
> removed, then it's node becomes elegible for folding in, possibly triggering a redraw to apply
> the fold-in.

**Feedback folded in (2026-12-07):**

> also, right now, there's no padding between nested nodes and their groups header box. Add
> padding there like what's around the sides and bottom.

**Feedback folded in (2026-12-11):**

> Make the component level fold code inside open build units. [...] I want build units to be
> included in the fold. Keep all the details in it, just include it in the fold. Yeah that means
> the header's line for the build unit will be taller than the namespaces. That's fine.

A component's level folds too: an open build unit whose only shown child is an open namespace or
folder folds with it, and so on down. The build unit's label line keeps all its details: its name,
its badges, its toggle, its link icons on hover, and its status ("Generated …" or "Never
generated") under its name, so its line is taller than the code levels' lines. As everywhere, a
build unit a drawn line ends at stays apart. This replaces "a component's level never folds" below.

**Absolute terms (clarified 2026-12-07):**

- "If an expanded group is **only** rendered with 1 node": this applies on **levels that show
  code**: open boxes on a build unit's code level (OQ2), and on a component's level (feedback of
  2026-12-11). The world view, the System level and the method flow never fold.
- "rendered with **1 node**": counts only what's **shown right now**. Children left off by Hide,
  Diffs Only or a View toggle don't count, so hiding or showing a child can start or undo a fold.
- An open box folds only into an **open** only child. If the only child is closed, or has nothing
  inside it (such as a single method), nothing folds: the child stays drawn as its own box inside
  the last open box, as MiReadContext and User are in the sketch.

**Clarified (2026-12-07):** OQ1 to OQ7 are answered; see **Open questions**. The main effects: a
label line behaves like its level's own box for clicks (OQ1); build unit and external package boxes
on a code level fold too (OQ2); each label line keeps its own plan look (OQ3); a line in the middle
of a chain keeps only that level apart (OQ4); only palette drops target a label line (OQ7).

**Scope:** how open boxes on a code level are drawn when each shows only one open box, and how the
user works with each level of such a folded box (clicking it, palette drops onto it, its menu); plus a
gap between every open box's header and the boxes inside it. Only the desktop app's map changes.
Not in scope: folding on the world view and System level, or the method flow; the
command-line app's reads; anything saved.

**Words used here:**

- **Open box**: a box that's been expanded, so its contents show inside it while everything
  around it stays on the map. A **closed box** shows only its name.
- **Shown child**: a box drawn directly inside an open box right now.
- **Chain**: a run of open boxes where each one's only shown child is the next open box, as Core →
  MiRead → Storage in the sketch.
- **Folded box**: the single box drawn in place of a chain. Its header lists each level of the
  chain on its own line, each line indented one step more than the one above, and its inside shows
  the last level's contents.
- **Label line**: one line of a folded box's header, standing for one level of the chain.
- **Line** (on the map): a drawn link between two boxes, as today. A line **ends at** a box when
  its arrow starts or stops at that box's edge, rather than at a box inside it.

## Breakdown

1. **How will the map decide which open boxes fold together?**
   On a code level, an open box whose only shown child is an open box folds together with that
   child. This repeats down the chain, so Core (only MiRead shown) → MiRead (only Storage shown) →
   Storage (two classes shown) becomes one folded box listing Core, MiRead and Storage, with
   MiReadContext and User inside it. **C**
   1. **How will the map know how many children a box shows?**
      By counting the boxes drawn directly inside it right now. Children hidden by Hide, Diffs
      Only or a View toggle (Show External Packages, Show Platform Libraries, Show Other Build
      Units) don't count. Which children are shown is already known today. **A**
   2. **What if the only shown child is closed, or has nothing inside it?**
      No fold. The child stays its own box inside the parent. A class with one method shown is
      drawn as today: the class box with the method box inside it. **C**
   3. **What if a level in the chain has a line ending at it?**
      That level stays apart: it keeps its own box and header, so the line's end is drawn at the
      right place. It neither joins the level above nor takes in the level below. The levels above
      it can still fold together, and so can the levels below it, inside it (OQ4). For example, in
      Core → MiRead → Storage → Data with a line ending at MiRead, Core is its own box; inside it
      MiRead is its own box; inside that, Storage and Data fold into one box. **C**
      1. **How will the map know a line ends at a level?**
         From the lines drawn on the level right now, including rolled-up lines (a link between
         hidden or closed boxes inside it, drawn to the nearest shown box). Which box each line
         ends at is already known today. **A**
   4. **Which boxes can fold?**
      Every open box on a build unit's code level: namespaces, code folders, code files and
      types, and the boxes of another owned build unit or an external package shown on that level,
      with the code inside them (OQ2). For example, an external package whose only shown child is
      an open namespace folds with it. Package groups don't fold. Nothing folds on the world view,
      the System level, or the method flow. A component's level folds the same way, its own build
      units included (feedback of 2026-12-11). **C**
   5. **Is the fold saved anywhere?**
      No. It's only how the map is drawn, worked out each time the level is drawn, like box
      positions today. Nothing changes in the system or the plan. **C**

2. **How will a folded box be drawn?**
   As one box. Its header lists each level of the chain from the top down, one per label line,
   each line indented one step more than the line above. Its inside shows the last level's
   contents, laid out as that level's open box would show them. **C**
   1. **How will each level's plan status and marks show?**
      Each label line keeps its own level's look: its plan status color (new, removed, modified,
      renamed, moved), its warnings and its "new" mark, as its own box would show them. The box's
      outline takes the last level's look (OQ3). **C**
   2. **How will the folded box get its size and place?**
      The same way an open box does today: its inside is sized to its contents, and its header
      grows by one line per level. **B** (open boxes have a one-line header today)

3. **How will the user drop something into a specific level of a folded box?**
   While planning, by dragging a palette entry over a label line. That level is the drop target:
   the new item goes inside that level, as a palette drop onto that level's own box does today
   (OQ7). **C**
   1. **How will the user know which level they're dropping into?**
      The label line under the pointer is highlighted while the palette entry is over it. **C**
   2. **What if the palette entry is over the folded box's inside, not a label line?**
      It's dropped into the last level of the chain, as a palette drop into that level's open box
      is today. **A**
   3. **What happens to the fold after the drop?**
      Once the new item is added to the plan, the map works out the folds again for that part of
      the map. The new item gives its level a second shown child, so the chain unfolds at that
      level. **C**
   4. **What happens when an existing box is dragged over a label line?**
      Nothing new: it moves as it does today, inside its own parent, and label lines aren't drop
      targets for it. Moving a code item to another parent stays in the details panel (OQ7). **A**

4. **How will the user work with one level of a folded box as if it were its own box?**
   Through its label line, which takes the same clicks as the level's own box (OQ1). **C**
   1. **Which click does what?**
      Right-click opens that level's own menu, the one its box shows today (Collapse, Hide, Show
      Connections To/From This, Show Connected Nodes, Open in Editor, Remove, and so on). A single
      click selects that level. A double-click drills into that level (OQ1). **C**
   2. **What happens to the fold when a level is changed from its menu?**
      The map works out the folds again. Collapsing a level closes it, so the levels above it may
      still fold and the closed level becomes their only child's box. Collapsing the top level
      closes the whole chain. Hiding a level removes it and its contents from the map, as today.
      **C**
   3. **Will shortcuts act on a level the user picked from a folded box?**
      Yes. When a level is selected, Ctrl+E, Ctrl+H, Ctrl+G and Delete act on it as on its own
      box. **C**
   4. **What happens when Find, a plan change entry, or Show Connected Nodes jumps to a folded
      level?**
      The map stays folded and that level's label line is highlighted, as its box would be (OQ5).
      **C**

5. **How will a line's change start or undo a fold?**
   When a line that ends at a level is hidden (Hide All Connections, or the line's other end is
   hidden) or removed, that level can fold again, and the map redraws with the fold. When a line
   comes back or is added so that it ends at a folded level, the chain unfolds at that level, and
   the map redraws. **C**
   1. **What else starts or undoes a fold?**
      Anything that changes which boxes are shown or open on the level: expanding, collapsing,
      hiding and showing boxes, Diffs Only, the View toggles, switching grouping, opening or
      closing a plan, plan changes, and refreshing code. Each makes the map work out the folds
      again. **C**

6. **How will a selection box treat a folded box?**
   A selection box (CTRL+drag) that fully encloses a folded box selects every level in the chain
   and everything shown inside it, as it does today for an open box with children inside (OQ6).
   **C**

7. **How will an open box space its contents from its header?** (feedback)
   With the same gap between the header and the boxes inside it as there is between those boxes
   and the open box's sides and bottom. Today there's no gap at the top, so nested boxes touch the
   header. This applies to every open box on every level, folded or not, including a folded box's
   taller header. **B**

## Domain model

| Concept | Status |
|---|---|
| Folded Box | new |
| Namespace | documented (`map/code/namespace.md`) |
| Code Folder | documented (`map/code/code-folder.md`) |
| Code File | documented (`map/code/code-file.md`) |
| Type | documented (`map/code/type.md`) |
| Member | documented (`map/code/member.md`) |
| Build Unit | documented (`map/build-unit.md`) |
| External Package | documented (`map/external-package.md`) |
| Package Group | documented (`map/package-group.md`) |
| Integration (line) | documented (`integration/integration.md`) |
| Plan | documented (`planning/plan.md`) |
| Plan Change | documented (`planning/plan-change.md`) |

Map-only ideas that aren't domain concepts: open box, closed box, shown child, chain, label line,
selection box, Hide, Diffs Only, the View toggles, the gap inside an open box.

**Folding boxes together** (1)
- Relationships: a Folded Box stands for a chain of open Namespaces, Code Folders, Code Files,
  Types, Build Units and External Packages on a Build Unit's code level, and holds the last
  level's shown children.
- Policies: a box folds **only if** it's open, on a code level or a component's level, not a Package Group, and its only
  shown child is an open box; **only** shown children count; a box that a line ends at **never**
  joins the level above or takes in the level below, but the levels above and below it still can;
  nothing is saved.
- Events: **when** what's shown, opened, or lined up on the level changes, the folds are worked
  out again.

**Drawing a folded box** (2)
- Relationships: each label line shows one level's name, plan status and marks; the outline shows
  the last level's.
- Policies: one line per level, each indented one step more than the one above.

**Dropping into a level** (3)
- Relationships: in a Plan, a palette entry dropped on one level of a Folded Box adds a new item
  inside that level (a Plan Change, "new"), as a drop onto the level's own box does today.
- Policies: **only** palette drops target a label line; the label line under the pointer is the
  drop target; the inside of the folded box is the last level; an existing box dragged over a
  label line just moves, as today.
- Events: **after** the new item is added, the folds are worked out again.

**Working with one level** (4)
- Relationships: a label line opens its level's own menu, is selected, drilled into, found and
  jumped to as that level.
- Policies: right-click opens the menu, a click selects, a double-click drills in; a jump
  highlights the label line without unfolding.
- Events: **after** a level is collapsed, hidden or otherwise changed from its menu, the folds are
  worked out again.

**Lines** (5)
- Relationships: an Integration's line that ends at a level keeps that level apart.
- Events: **once** the line is hidden or removed, the level can fold; **when** a line comes to end
  at a folded level, it unfolds there.

**Selecting** (6)
- Policies: enclosing a folded box selects every level in the chain and its shown contents.

**Spacing inside an open box** (7)
- Policies: the gap under the header matches the gap at the sides and bottom, for every open box.

## Domain changes

| Change | Concept | From | Doc update |
|---|---|---|---|
| Adds | **Folded Box** (`Map/Code`): one box drawn on a code level in place of a chain of open boxes that each show only the next, listing each level's name on its own indented line and showing the last level's contents. | 1, 2 | `/mich-docs-init-domain-concept "Folded Box" Map/Code` |
| Redefines | **Namespace** | 1 | See below. |

**Namespace** (`map/code/namespace.md`)

- **Concept doc**: **Rules**: replace "A namespace inside another one is shown inside it, one box
  per part of its name." with "A namespace inside another one is shown inside it, one box per part
  of its name, unless the outer one is open and shows only that one, open, with no line ending at
  either; then they're drawn as one [Folded Box](folded-box.md), one line per part of the name."
  **Related**: add "**can be drawn in** [Folded Box](folded-box.md) — when it's open and part of a
  chain of open boxes that each show only the next".
- **Related concept docs**: none beyond the ones the Folded Box init adds (Code Folder, Code File,
  Type, Build Unit, External Package, Integration).
- **`README.md`**: no change to Namespace's entry.
- **`ontology.ttl`**: no change for Namespace beyond the arrow the Folded Box init adds.

## Non-functional requirements

None.

## Open questions

- **OQ1** (4, 4.1, 4.3): The request says "clicking a specific label line opens a context menu".
  Is that a right-click, as on boxes today? And what do a single click and a double-click on a
  label line do?
  - **Answer:** Like a box: right-click opens the level's menu, a single click selects that level
    (so shortcuts act on it), a double-click drills into that level.
- **OQ2** (1.4): Do open boxes of another owned build unit, or of an external package, shown on a
  code level fold too, along with the namespaces, folders, files and types inside them?
  - **Answer:** Yes, every open box on a code level folds, including another build unit's or an
    external package's box. Package groups don't.
- **OQ3** (2.1): Should each label line keep its own level's plan status color, warning and "new"
  mark, or should the folded box take one color for the whole chain?
  - **Answer:** Each label line keeps its own; the box outline takes the last level's look.
- **OQ4** (1.3): When a line ends at a level in the middle of a chain, that level keeps its own
  box. Can the levels below it still fold together, inside it?
  - **Answer:** Yes. Only the level the line ends at stays apart; the levels above and below it
    can still fold.
- **OQ5** (4.4): When Find, a plan change entry or Show Connected Nodes jumps to a level inside a
  folded box, is highlighting its label line enough, or should the map unfold that level?
  - **Answer:** Highlight the label line; the map stays folded.
- **OQ6** (6): Should a selection box that fully encloses a folded box select every level in the
  chain plus its contents?
  - **Answer:** Yes, every level and its shown contents.
- **OQ7** (3; raised by `/mich-architect`, 2026-12-07): On a code level today, dragging an
  existing box onto another box doesn't move it inside; only palette drops (while planning) land
  "in" a box. When an existing box is dragged onto a label line, what should happen?
  Options: (a) nothing new: label lines take palette drops only, and a dragged existing box just
  moves as today; (b) in a plan, it moves the item into that level (a "moved" plan change), and
  the same works when dropped onto any open or closed box on a code level, folded or not.
  - **Answer:** (a) Palette drops only. A dragged existing box moves as today. Drag-to-move for
    code items can be its own request later.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

**Fixed while checking:** C2: added Package Group to the domain model (named in 1.4 as the one
open box that doesn't fold).
