# Request 019: Move code items between parents

**Source:** reported directly.

> As a planner (architect or agent), I want to move code-level nodes and members around from one
> parent node (like a class or namespace) to another so that I can plan out a re-structure or
> refactor. code level connections to the moved node would move with it to keep referential
> integrity. If this would break reference recursion rules (moving to a build unit that would result
> in build unit dependency recursion, the move should not be allowed.

## Clarified terms

- **"code level connections"** means every connection, without exception: every "calls",
  "inherits" and "implements" link into or out of the moved item and anything inside it, and every
  member use in another member's method flow that uses a moved member.

## Today vs. this request

Today a plan can already move a namespace, code folder, code file, type or member to another parent
**inside the same build unit** (desktop: the Parent field of the item's details; command line:
`code move`). The item keeps who it is, so its links stay with it. This request adds:

- moving a code item **to another build unit or external package**, or out of one, carrying every
  connection along;
- **Cut and Paste** in the desktop to do it;
- refusing a move that would make **build units depend on each other in a loop**;
- keeping the build units' "package reference" links in step with the move.

## Breakdown

A = already in the product, B = in the product but needs to change, C = not in the product.

1. **How will a planner pick the code item to move?**
   1. **In the desktop?** They select its box on a code level of the map and pick **Cut** from its
      right-click menu or press Ctrl+X, while a plan is open (OQ1). **C**
      1. **What does Cut do?** Nothing changes yet. The item is remembered and drawn faded, with a
         dashed outline instead of a solid one, until it's pasted, another item is cut, Esc is
         pressed, or the plan is closed (OQ12). **C**
      2. **When can't it be cut?** When no plan is open, Cut is grayed out in the menu and Ctrl+X does
         nothing. **C**
   2. **In the command line?** They name it in `code move`, under a plan. **A**
   3. **Which code items can be moved?** Namespaces, code folders, code files, types and members,
      whether they come from the code or the plan added them, of the system's own build units and of
      external packages (OQ8). **A** (inside a build unit); **C** (in and out of external packages
      and across build units).

2. **How will a planner pick where the item goes?**
   1. **In the desktop?** They pick **Paste** from a box's right-click menu, or press Ctrl+V (OQ1).
      **C**
      1. **What does Ctrl+V paste into?** The selected box, or, when nothing on the canvas is
         selected, the item the canvas is scoped to. Pasting into a build unit or external package
         box, or a level scoped to one, puts the item at its top. **C**
      2. **What if the paste isn't allowed there?** Paste is grayed out in the right-click menu, and
         Ctrl+V shows an error window with the reason (the reasons are in 3). **C**
      3. **Does the Parent field in the item's details stay?** Yes, for moves inside its build
         unit. **A**
      4. **What happens to View → Fit to View, which uses Ctrl+V today?** It moves to Ctrl+0
         (Cmd+0), so Ctrl+V only pastes (OQ13). **B**
   2. **In the command line?** `--parent` on `code move` takes a full reference that names the build
      unit or external package as well as the parent, the same way nodes are named elsewhere on the
      command line. A reference to the build unit or package itself means its top (OQ2). **B**
   3. **Which build units and packages can it go to?** Any build unit of the open system, in any
      component, including build units the plan adds, build units never generated, and build units
      in another language or with no language adapter; and any external package (OQ3, OQ8). **C**

3. **How will the product decide whether the item may go there?**
   1. **Does the item's kind fit the new parent?** Namespaces go in namespaces or at the top;
      code folders in code folders or at the top; code files in code folders or at the top; types in
      namespaces, code files, types or at the top; members only in types. Otherwise it's refused
      ("A … can't go …"). **A**
   2. **Is the new parent the item itself or inside it?** Refused ("A code item can't go inside
      itself."). **A**
   3. **Does the new place already have an item with the same name and kind?** Refused, checked
      against the build unit or package it's going to. **B** (today only its own build unit is
      checked).
   4. **Would the move make build units depend on each other in a loop?** **C**
      1. **Which dependencies count?** Saved "package reference" links between build units, plus the
         dependencies implied by code links that cross build units (what the map rolls up into
         "package reference"), in the plan's view of the system after the move (OQ4). Only build
         units count: external packages and components aren't part of the loop check (OQ4, OQ11).
         **B**
      2. **How will the product work out what the move adds?** After the move, every connection
         into or out of the moved item (and what's inside it) that crosses build units means the
         source's build unit depends on the target's. A connection between the moved item and its
         old build unit now crosses build units; one between the moved item and its new build unit
         no longer does. **C**
      3. **What happens when it would make a loop?** The move is refused, nothing changes, and the
         reason names the build units in the loop, such as "This would make a loop: Web → Domain →
         Web." (OQ7). **C**
   5. **Can an item go into an external package when it uses the system's own code?** Yes, with no
      extra rule; the plan shows the package using the system's code (OQ11). **C**
   6. **Does the planner need an open plan and the edit lock?** Yes, like every plan change. **A**

4. **How will the connections follow the moved item?**
   1. **Inside the same build unit?** The item stays the same item, so its links and every member
      use of it stay as they are. **A**
   2. **To another build unit or package?** Every "calls", "inherits" and "implements" link into or
      out of the item and anything inside it is re-pointed to the item in its new place, whether the
      link came from the code or the plan added it. **C**
   3. **What happens to member uses of a moved member in other members' method flows?** Each one
      now uses the member in its new place. **C**
   4. **What happens to the moved member's own method flow?** It goes with the member, unchanged.
      **C**
   5. **What happens to what's inside a moved box?** It moves with it: a namespace's namespaces and
      types, a folder's folders and files, a file's or type's types, and a type's members. **A**
      (inside a build unit); **C** (to another build unit or package).
   6. **Where does a moved type sit in the other grouping?** In the grouping it was pasted in, it
      takes the new parent; in the other, it sits at the top of its new build unit or package, as a
      move inside one build unit does today (OQ9). **A** (inside a build unit); **B** (across).

5. **How will the build-unit links keep up with the move?**
   1. **What if a build unit now uses another one with no "package reference" link between them?**
      The move adds that link to the plan, as a new link (OQ5). **C**
   2. **What if a build unit now uses an external package?** Nothing is added: a build unit's use of
      a package comes from its code links, not a saved link. **A**
   3. **What if a saved "package reference" link between two build units has no code using it any
      more?** **C**
      1. **In the desktop?** The paste asks first: "Moving this node out of {buildUnitName} will
         result in a package reference between {sourceBuildUnitName} and {targetBuildUnitName} but
         without any actual code usages between them. Would you like to remove the package
         reference?" Yes removes the link in the plan; No keeps it (OQ10). **C**
      2. **In the command line?** The link is kept, and the answer lists it as no longer used. An
         option on `code move` removes such links instead (OQ10). **C**

6. **How will the move show in the plan?**
   1. **On the map?** The item is drawn in its new place in yellow, as "moved". Its old and new
      parents, up to the system, are "modified". **A** (inside a build unit); **B** (the old and new
      build units or packages, and their components if they differ, become "modified").
   2. **What about the links that followed it?** Each is "moved": drawn yellow at its new ends and
      listed in the change list under its new source (OQ6). **C**
   3. **What about build-unit links the move added or removed?** Added ones are "new" (green),
      removed ones "removed" (red), like any other link change. **A**
   4. **In the change list?** The item is listed under its new place with "moved from …", which
      names the old build unit or package when it changed. **B**
   5. **In the command line?** `planStatus` "moved" on the item and its followed links. **B**

7. **How will a planner take a move back?**
   1. **With Revert Change?** It puts the item back in its old place with every connection that
      followed it, drops the build-unit links the move added, and puts back the ones it removed. **A**
      (inside a build unit); **B** (across).
   2. **By moving it back to where it was?** The item's change is dropped, as with any edit that
      matches the actual state again. **A** (inside a build unit); **B** (across).

8. **How will a saved move be checked when the plan is opened or read again?**
   Like every plan change: if the item or its new parent is gone, or a rule now refuses the move,
   it's flagged with the reason and left out of the planned view. **A**. **B**: the loop rule from
   3.4 is one of those rules, so a move that now makes a loop (because the code changed) is flagged.

## Domain model

| Concept | Status |
|---|---|
| Planner (architect or agent; a role, not its own doc) | documented, as used in Plan |
| Plan | documented |
| Plan Change | documented |
| Namespace | documented |
| Code Folder | documented |
| Code File | documented |
| Type | documented |
| Member | documented |
| Build Unit | documented |
| Component | documented |
| External Package | documented |
| Integration | documented |
| Integration Pattern | documented |
| Method Flow | documented |
| Member Use | documented |
| Actual State | documented |
| Edit Lock | documented |

No new concepts. A "move" is a kind of Plan Change, a "build-unit dependency" is a "package
reference" Integration between build units, and Cut and Paste are desktop gestures for a move.

### Actions

**Cut the item (1)**
- Relationships: a planner marks a code item of a Build Unit or External Package to move.
- Policies: **only** while a plan is open. Changes nothing.
- Events: the mark lasts **until** it's pasted, another item is cut, Esc is pressed, or the plan is
  closed.

**Paste it / name its new place (2)**
- Relationships: the item moves *from* its parent *to* a new parent (a namespace, code folder, code
  file or type) or the top of a Build Unit or External Package, under a Plan.
- Policies: the paste target is the selected box, **or** the scoped item **if** nothing is
  selected; **only** with the edit lock. Ctrl+V only pastes; Fit to View moves to Ctrl+0.

**Check the move (3)**
- Relationships: the move is checked against the new parent's kind, the items already there, and
  the build-unit dependencies of the plan's view of the system after the move.
- Policies: refused **if** the kind doesn't fit the parent; **if** the parent is the item or inside
  it; **if** the new place has an item of the same name and kind; **if** the build-unit dependencies
  after the move (saved links and those implied by code) lead from a build unit back to itself. A
  refused move changes nothing; the desktop grays out Paste and the reason names the loop.

**Carry the connections (4)**
- Relationships: every Integration ("calls", "inherits", "implements") into or out of the item and
  what's inside it is re-pointed *to* the item's new place; every Member Use of a moved member uses
  it in its new place; a moved member keeps its Method Flow; a box's contents move with it.
- Policies: every connection follows, without exception. A moved type sits at the top of its new
  owner in the other grouping.
- Events: **when** the item moves, its connections move with it, in the same change.

**Keep build-unit links in step (5)**
- Relationships: the move adds "package reference" Integrations *between* Build Units that now need
  one, and may remove ones no code uses any more.
- Policies: add **if** a build unit now uses another with no saved link; remove **only if** the
  planner says yes (desktop) or asks for it (command line).

**Show the move (6)**
- Relationships: Plan Changes mark the item and its followed links "moved", the build-unit links
  "new" or "removed", and the old and new parents "modified".
- Policies: shown in the new place; yellow on the map; listed with where it moved from.

**Take it back (7)**
- Relationships: Revert Change puts the item, its contents, its connections and the build-unit links
  back as the Actual State has them.
- Policies: moving it back to where it was drops the change.

**Recheck it (8)**
- Events: **when** the plan is opened or read, the move is checked again.
- Policies: flagged **if** the item or its parent is gone, or **if** the move would now make a
  build-unit loop.

## Domain changes

No concept is added, renamed or retired. These are redefined.

| Concept | Breakdown | What changes |
|---|---|---|
| Plan Change | 2, 3.3, 3.4, 4, 5, 6, 7, 8 | A move can take a code item to another build unit or package, carries every connection with it, keeps build-unit links in step, marks followed links "moved", and is refused or flagged when it would make a build-unit loop. |
| Type | 1.3, 2.3, 4.6 | In a plan, a type can move to another build unit or external package. |
| Member | 1.3, 2.3, 4.3, 4.4 | In a plan, a member can move to a type in another build unit or package, taking its method flow along. |
| Namespace, Code Folder, Code File | 1.3, 2.3, 4.5 | In a plan, these can move to another build unit or package with everything inside them. |
| External Package | 1.3, 2.3, 3.5 | A plan can move code items into and out of it. |
| Integration | 4.2, 5, 6.2 | A code link's ends follow a code item a plan moves; a move adds and may remove "package reference" links between build units. |
| Integration Pattern | 3.4 | The "package reference" loop rule also refuses a code item's move, counting code links that cross build units. |
| Member Use | 4.3 | A member use follows the member it uses when a plan moves it. |

### `planning/plan-change.md`
- **Concept doc → Rules**, add:
  - "A plan can move a code item to another parent in its own build unit, in another build unit of
    the system, or in an external package, and out of an external package. Everything inside it goes
    with it, and every connection follows it: each "calls", "inherits" and "implements" link into
    or out of it or anything inside it, each member use of a moved member in another method flow,
    and a moved member's own method flow. A followed link is "moved"."
  - "A move adds a "package reference" link between build units that now need one, and, if the
    planner agrees, removes one no code uses any more. Reverting the move undoes both."
  - "A move is refused, and nothing changes, if the build-unit dependencies after it (saved links
    and those implied by code links) would make a loop; the reason names the build units in it. A
    saved move that would now make a loop is flagged."
  - "In the desktop, Cut (Ctrl+X) marks a code item to move, drawn faded with a dashed outline, and
    Paste (Ctrl+V) moves it into the selected box, or the scoped item when nothing is selected.
    Paste is grayed out where it isn't allowed, and Ctrl+V there shows why."
  - Change "Removed items stay drawn; moved items show in their new place." to add: "A move to
    another build unit or package makes both modified, and its entry says where it moved from."
- **Related**: no change.

### `map/code/type.md`
- **Concept doc → Rules**: change "A plan can add, change, rename, move or remove one" to "A plan
  can add, change, rename or remove one, and move it in its build unit or package, to another build
  unit of the system, or into or out of an external package; its members, the types inside it, and
  every link to and from them follow it. In the other grouping it sits at the top of its new
  owner."
- **Related**: on **belongs to** Build Unit, add "— in a plan, it can move to another, or to an
  external package".

### `map/code/member.md`
- **Concept doc → Rules**: change "A plan can add, change, rename, move or remove one" to "A plan
  can add, change, rename or remove one, and move it to another type, in any build unit of the
  system or external package; its method flow, its links and every member use of it follow it."
- **Related**: on **belongs to** Type, add "— in a plan, it can move to another".

### `map/code/namespace.md`, `map/code/code-folder.md`, `map/code/code-file.md`
- **Concept doc → Rules**: change "A plan can add, change, rename, move or remove one" to "A plan
  can add, change, rename or remove one, and move it in its build unit or to another build unit of
  the system (or, for a namespace, into or out of an external package), with everything inside it."
- **Related**: on **belongs to** Build Unit, add "— in a plan, it can move to another".

### `map/external-package.md`
- **Concept doc → Rules**, add: "A plan can move code items into and out of an external package, as
  with a build unit's code, even when the moved code uses the system's own code."

### `integration/integration.md`
- **Concept doc → Rules**, add:
  - "When a plan moves a type or member, or a box holding one, every code link into or out of it
    follows it to its new place, even in another build unit or package, and is "moved"."
  - "A move adds the "package reference" links between build units that its code now needs, and
    removes ones no code uses any more if the planner agrees."

### `integration/integration-pattern.md`
- **Concept doc → Rules**: change "If the pattern or a link's source point is marked, a link that
  would lead back to its source through that pattern's links is refused." to add: "A plan's move of
  a code item is refused the same way if the build units would then depend on each other in a loop,
  counting saved "package reference" links and the code links that cross build units. The reason
  names the build units in the loop."

### `map/code/flow/member-use.md`
- **Concept doc → Rules**, add: "When a plan moves the member a member use uses, the member use
  follows it to its new place."

### `README.md` and `ontology.ttl`
No change: the concepts' one-phrase summaries and their relationships stay the same.

## Non-functional requirements

- A move is all or nothing: if it's refused, nothing in the plan changes; if it's made, the item,
  every one of its connections, and the build-unit links it adds or removes change together, and
  revert together (implied by "should not be allowed" and "keep referential integrity").

## Open questions

1. **OQ1** (1.1, 2.1): In the desktop, how does a planner move an item to another build unit?
   - **Answer:** Cut and paste, with Ctrl+X and Ctrl+V and in the right-click menus. If paste isn't
     allowed, Paste is grayed out in the menu and Ctrl+V shows an error window. Ctrl+V pastes into
     the selected item, or the item the canvas is scoped to when nothing on the canvas is selected.
2. **OQ2** (2.2): In the command line, how does a planner name a new parent (or the top) in another
   build unit?
   - **Answer:** `--parent` takes a full reference that includes the build unit.
3. **OQ3** (2.3): Which build units can an item move to?
   - **Answer:** Any build unit of the open system, including build units the plan adds, build units
     never generated, and build units in another language.
4. **OQ4** (3.4.1): Which links count when checking for a build-unit loop?
   - **Answer:** Saved "package reference" links plus the dependencies implied by code links that
     cross build units. Loops between components don't count.
5. **OQ5** (5.1): When a move makes one build unit use another with no link between them, should the
   plan add it?
   - **Answer:** Yes, add the links automatically.
6. **OQ6** (6.2): How do the links that followed a move show in the plan?
   - **Answer:** Yellow, as changed, under their new ends.
7. **OQ7** (3.4.3): Does a loop refusal name the build units in the loop?
   - **Answer:** Yes, it names the loop.
8. **OQ8** (1.3, 2.3): Can external package items be moved, or items moved into a package?
   - **Answer:** Both ways.
9. **OQ9** (4.6): Where does a moved type sit in the other grouping?
   - **Answer:** At the top of its new build unit, as a move inside one build unit does today.
10. **OQ10** (5.3): Should a move remove a saved build-unit link no code uses any more?
    - **Answer:** The desktop asks: "Moving this node out of {buildUnitName} will result in a package
      reference between {sourceBuildUnitName} and {targetBuildUnitName} but without any actual code
      usages between them. Would you like to remove the package reference?" The command line keeps
      the link and reports it, with an option to remove it instead.
11. **OQ11** (3.5): Can an item move into an external package when it uses the system's own code?
    - **Answer:** Yes, freely, with no extra rule.
12. **OQ12** (1.1.1): How does Cut behave before the item is pasted?
    - **Answer:** It changes nothing. The item is drawn faded, with a dashed outline instead of a
      solid one, and remembered until it's pasted, another item is cut, Esc is pressed, or the plan
      is closed. Paste does the whole move as one change. Cut is grayed out with no plan open.
13. **OQ13** (2.1): Ctrl+V (Cmd+V) is already the shortcut for View → Fit to View in the desktop.
    Which one should Ctrl+V do, and what shortcut does the other one get?
    - **Answer:** Ctrl+V (Cmd+V) pastes. View → Fit to View moves to Ctrl+0 (Cmd+0).

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

Fixed while checking: External Package was added to domain changes, since code items can now move
into and out of one (C3). OQ13's answer added breakdown 2.1.4; Fit to View's shortcut is a screen
detail, not a domain concept, so domain changes stay the same (C3).
