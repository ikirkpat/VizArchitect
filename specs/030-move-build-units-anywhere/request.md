# Request 030: Move Build Units Anywhere

**Source:** reported directly

> When I am not in plan mode and try to move a build unit from one component to another, the
> action is not allowed.
>
> Allow me to click-drag build units from one component to another:
>
> 1. Add build unit 1 to component A
> 2. Add build unit 2 to component B
> 3. Generate code which results in build unit 1 referencing build unit 2 (this is just so I can
>    see build unit 2 in component A.)
> 4. Scope into component A
> 5. Click-drag build unit 2 (which shows up in component A because of references) out of
>    component B into component A.
>
> Also, add a context menu on build units called "Move to Component...". This brings up a dialog
> that lets the user search for and select build units with a similar UI to that of the search
> dialog. Map this context menu item to "CTRL+M" when the build unit is selected. This action
> supports multi-select and the action applies to all the build units selected (ignoring
> connections included in the selection).
>
> Moving build units can be done outside or inside a plan.
>
> Also, enable the "Remove" action for build units when not in plan mode. It's disabled right now.

**Correction from the user:** Remove isn't disabled because no plan is open. It's disabled when
the build unit is shown on the level of a component that doesn't own it. The ask stands: Remove
should work in that case too.

## Clarified terms

| Term in the request | What it means |
|---|---|
| "applies to **all** the build units selected" | Every selected build unit moves, except one that's already in the target component: it's skipped without a word. Any other problem (such as an ID or name already taken in the target component) stops the whole move, nothing moves, and the user is told why. |
| "search for and select **build units**" (the dialog) | The dialog lists the system's **components**, the possible targets of the move (Q1). |

Words used below:

- **Owning component**: the component a build unit belongs to.
- **Visiting build unit**: a build unit shown on another component's level because something there
  links to it (light blue, inside its own component's box). Build unit 2 on component A's level in
  the request is one.
- **Move**: putting a build unit, with its code and links, into another component.
- **Target component**: the component a move puts build units into.

## Breakdown

### Moving a build unit

1. **How will a build unit move to another component today?**
   Only while a plan is open: the Edit dialog shows a component picker, and the command-line app
   has a move command. Its code and every link into or out of it follow it. Outside a plan, a move
   is refused. **(A)**

2. **How will a user move a build unit outside a plan?**
   The same ways as in a plan (dragging, Move to Component…, Ctrl+M, the Edit dialog's component
   picker, the command-line move), but the move changes the system as it is now instead of adding
   a plan change. **(B)**
   1. **How will that move be kept?**
      Like any other change to the system as it is now: unsaved work in the desktop app until
      File → Save; the command-line app saves it straight away. **(A)**
   2. **What happens to the build unit's code, links and code location?**
      Its code, generated contents, links (both ways) and code path go with it unchanged. Only its
      owning component changes. **(A)**
   3. **Is the move refused if the target component already has a build unit with the same ID or
      name?**
      Yes, as today in a plan, and the user is told why. **(A)**
   4. **How will the command-line app move one outside a plan?**
      With its existing move command, which no longer needs a plan to be open. **(B)** *(Q4)*
   5. **How will the Edit dialog move one outside a plan?**
      Its component picker shows whether or not a plan is open. **(B)** *(Q5)*

3. **How will a user move a build unit inside a plan?**
   As today: it's a plan change, the build unit is drawn "moved" in yellow, and Revert Change takes
   it back. The new ways (dragging, Move to Component…, Ctrl+M) make the same plan change. **(A)**

### Dragging

4. **How will a user see a build unit from another component on a component's level?**
   After generating, a build unit linked from this component's build units is shown inside its
   own component's box, in light blue. **(A)**

5. **How will a user drag a build unit into another component?**
   By dragging its box out of where it is and dropping it on another component. Today dragging
   only rearranges boxes, and positions aren't saved. **(C)**
   1. **Where can it be dropped to move it?**
      On the empty space of the component being viewed, which moves it into that component; or
      into another component's box shown on the level, which moves it into that component. This
      works for visiting build units and for the viewed component's own build units (dragged out
      into another component's box). **(C)** *(Q2)*
   2. **What does a drop that isn't into another component do?**
      What it does today: it only repositions the box, for example a visiting build unit dropped
      inside its own component's box, or an own build unit dropped on the viewed component's
      space. **(A)**
   3. **Can build units be moved by dragging on the System level?**
      No. Dragging there stays as it is today. **(A)** *(Q2)*
   4. **What does dragging one of several selected build units do?**
      Every selected build unit moves, with the same rules as Move to Component…: ones already in
      the target are skipped, and any other problem moves none of them. Selected links are
      ignored. **(C)** *(Q3)*
   5. **How will the user know a drop will move the build units?**
      While the drag is over a component that would receive them (the viewed component's space or
      another component's box), that component is highlighted. **(C)** *(Q6)*
   6. **How will the user know a drop would be refused?**
      While the drag is over a component the move would be refused into (such as one where an ID
      or name is already taken), it's shown as not allowed. Dropping there moves nothing and tells
      the user why. **(C)** *(Q6)*
   7. **Where does a moved build unit show afterwards?**
      As one of the target component's build units: at the spot it was dropped when that's the
      viewed component's space, or inside the target component's box otherwise. Positions still
      aren't saved. **(C)**

### Move to Component…

6. **How will a user ask to move selected build units to another component?**
   With **Move to Component…** in a build unit's right-click menu, or Ctrl+M while one or more
   build units are selected. **(C)**
   1. **Which build units does it act on?**
      Every selected build unit, both the component's own and visiting ones. Selected links are
      ignored. **(C)**
   2. **When is it grayed out?**
      When no build unit is selected, or the user can't change the system (another app holds the
      edit lock, or the map is busy). **(C)**

7. **How will the user pick the target component?**
   In a dialog that works like the Find dialog: type to search, see matching results, pick one.
   **(C)**
   1. **What does the dialog list?**
      The system's components. **(C)** *(Q1)*
   2. **What does each result show?**
      Like a Find result: its name, its kind and where it sits. **(C)**

8. **How will the move be carried out for several build units?**
   Build units already in the target component are skipped. If any other one can't move, nothing
   moves and the user is told why. Otherwise all of them move together, as one change (inside a
   plan, one plan change per build unit). This holds for Move to Component…, Ctrl+M and dragging.
   **(C)**

### Removing

9. **How will a user remove a build unit from its own component's level?**
   From its right-click menu (Remove) or Delete, after a question listing its links, inside or
   outside a plan. **(A)**

10. **How will a user remove a visiting build unit?**
    The same way, from the level it's visiting. Today Remove is grayed out there. It removes the
    build unit from its owning component, with its links, after the same question. **(B)**
    1. **Do Edit, Rename, Edit Code and Generate Code also work on a visiting build unit?**
       Not asked for; they stay as they are today. **(A)**

## Domain model

| Concept | Status |
|---|---|
| Build Unit | documented |
| Component | documented |
| Plan | documented |
| Plan Change | documented |
| Actual State | documented |
| Integration | documented |
| Edit Lock | documented |

**Move build units** (Breakdown 2, 3, 5, 6, 8)
- Relationships: a user moves one or more build units *from* their owning components *to* a
  target component; their links and code go with them. Inside a plan, each move is a plan change;
  outside one, the moves change the actual state.
- Policies: a move is refused if the target already has a build unit with its ID or name. When
  several build units move, ones already in the target are skipped; any other refusal stops the
  whole move. Only the app holding the edit lock can move. Dragging moves build units only when
  dropped on another component, and only on a component's level.
- Events: once a move is made outside a plan, it's unsaved work in the desktop app until
  File → Save; the command-line app saves it straight away. While a drag is over a component, the
  component shows whether it would receive the build units or refuse them.

**Pick a target component** (Breakdown 7)
- Relationships: the user searches the system's components and picks one.
- Policies: none beyond the move's own.

**Remove a build unit** (Breakdown 9, 10)
- Relationships: a user removes a build unit from its owning component, from any level it's shown
  on; its links go with it.
- Policies: asks first, listing its links. Only the app holding the edit lock can remove.

## Domain changes

**Build Unit** redefined: it can now be moved to another component at any time, not only in a
plan, and removed from any level it's shown on. (Breakdown 2, 5, 6, 8, 10)

- **Concept doc** (`map/build-unit.md`):
  - Opening paragraph: add "A build unit can be moved to another component, with its code and
    links, inside or outside a plan: by dragging it onto another component on a component's level,
    with Move to Component… (Ctrl+M), from the Edit dialog, or with the command-line app's move."
  - **Rules**: after "A build unit belongs to exactly one component. Removing the component
    removes its build units; changing the component's ID keeps them." add "It can be moved to
    another component at any time; its code, code path and links go with it. A move is refused if
    the other component already has a build unit with its ID or name. Moving several at once skips
    the ones already in the target component; any other refusal moves none of them." Change "Users
    can drag a build unit's box to rearrange its component's level, but its position isn't saved."
    to "Users can drag a build unit's box to rearrange its component's level, but its position
    isn't saved. Dropping it (with any other selected build units) on the viewed component's space
    or another component's box moves it into that component; the component is highlighted while
    the drag is over it, or shown as not allowed when the move would be refused." Change "The user
    can edit, rename, change the code path of, or remove a build unit at any time. Removing asks
    first." to add "It can be removed from any level it's shown on, including another
    component's."
- **Related concept docs**: none change.
- **`README.md`**: Build Unit entry becomes "a part of a component that stands for one unit of
  code the language builds, added by hand (or automatically when other code uses it) and movable
  to another component at any time, with a path to its code …" (rest unchanged).
- **`ontology.ttl`**: `:BuildUnit`'s `rdfs:comment` adds "and can be moved to another component
  by hand at any time". No new relationships.

**Plan Change** redefined: moving a build unit to another component is no longer plan-only.
(Breakdown 2, 3)

- **Concept doc** (`planning/plan-change.md`):
  - **Rules**: in "Some changes can be made only in a plan: …", drop "moving a build unit to
    another component".
- **Related concept docs**: none change.
- **`README.md`**: no change.
- **`ontology.ttl`**: no change.

**Integration** redefined during implementation (user decision, 2026-12-17): a hand-drawn link
may join build units in different components, so a moved build unit keeps its links and a saved
system still opens. Drawing on the map still offers only the build units on the level.
(Breakdown 2.2)

- **Concept doc** (`integration/integration.md`): the first rule no longer limits hand-made links
  between build units to one component.

## Non-functional requirements

- Only the app holding the edit lock can move or remove build units (from the existing Edit Lock
  rules).
- A multi-build-unit move happens as a whole or not at all (apart from the skipped ones), so the
  system is never left half-moved.

## Open questions

- **Q1** (Breakdown 7.1): The request says the Move to Component… dialog lets the user "search for
  and select build units". Did you mean it lists **components** to pick the target from?
  - **Answer:** Yes, it lists the system's components.
- **Q2** (Breakdown 5.1, 5.3): Where can a dragged build unit be dropped? Only on the empty space of
  the component being viewed, or also into another component's box shown on the level (including
  dragging the viewed component's own build unit into it)? Should dragging between expanded
  component boxes on the System level also move build units?
  - **Answer:** On the viewed component's space and into other component boxes shown on the level
    (including the viewed component's own build units). Not on the System level.
- **Q3** (Breakdown 5.4): When several build units are selected and the user drags one of them,
  do all selected build units move, like Move to Component…?
  - **Answer:** Yes, every selected build unit moves, with the same rules as Move to Component….
- **Q4** (Breakdown 2.4): Should the command-line app's move also work outside a plan, to match?
  - **Answer:** Yes.
- **Q5** (Breakdown 2.5): Should the Edit dialog's component picker also show outside a plan, or
  is it enough to have dragging and Move to Component… there?
  - **Answer:** Yes, it shows outside a plan too.
- **Q6** (Breakdown 5.5, 5.6): While dragging, how should the map show that dropping will move the
  build unit (for example, highlighting the component it would go into)? Or is no hint needed?
  - **Answer:** Highlight the component that would receive it, and show it as not allowed when the
    move would be refused; dropping there tells the user why.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

**Fixed while checking:** the Remove part was restated after the user's correction (it's grayed
out for a visiting build unit, not because no plan is open). After the answers, the breakdown
gained the command-line and Edit dialog moves outside a plan (2.4, 2.5), the drop places and the
System level (5.1–5.3), the drag hint and refusal (5.5, 5.6), and the Build Unit domain change now
covers dragging several build units and the drag hint.
