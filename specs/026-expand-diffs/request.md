# Request 026: Expand Diffs

**Source:** reported directly

> I want the ability to expand all diff nodes down to the member level in the current view so that
> I can take in the shape of the whole diff.
>
> Add a menu action under the "Diffs" menu (requires 025 to be done) called "Expand Diffs". This
> will expand all nodes that have children down to the member level (so you see the members but
> not the flow of the members). This button only expands what's not hidden by other things in the
> "View" menu and through other means like context menu per-item hiding.

Added later:

> I want to also be able to expand diffs starting from a particular node.
>
> Add a context menu item on all code-based nodes including build units called "Expand Diffs From
> Here". This will invoke the expand diffs just like in the view menu action but with 2 exceptions:
> - expand only diffs that can trace a connection to or from this node.
> - Do not hide other stuff. This action has an addative effect only. So I suppose it's quite
>   different from the view menu version in that sense.

Added later:

> Add a context menu item on the nodes that have this diff from here feature applicable that is
> called "Hide Everything Else". This can also be invoked in a multi-selection context (even a mix
> of node types). This action will hide everything except the items selected. This feature,
> combined with the "expand all diffs from here" will let me focus on particular call stacks.
>
> As part of this, make the "Expand Diffs From Here" context menu item also be called in the same
> type of multi-selection context.

Added later:

> I want to tweak the behavior for non-diff nodes. If I chose the "Expand Diffs From Here" on a
> non-diff node, then search that nodes call stack recursively for diff-nodes connected to it
> directly or indirectly (either connected to or from it). Then for each diff-node connected to it,
> apply the "Expand Diffs From Here" action to those nodes.

Added later (feedback on the first build):

> Expand Diffs From Here should bring back hidden boxes on the call stack. Example: select a test
> method, Hide Everything Else, then Expand Diffs From Here on it: the changed method it references,
> in boxes Hide Everything Else hid, should show up.

## Clarified terms

| Term in the request | What it means |
|---|---|
| "expand **all** diff nodes" / "expand **all** nodes that have children" | Only diff nodes. Expand Diffs opens every box on the level that is a diff node and has something inside it. An unchanged box (such as an untouched class next to a changed one) stays as it is. Because a box holding a change is itself modified, the whole path down to every change opens. |
| "**only** expands what's not hidden" | Every kind of hiding counts, with no exceptions: Hide on a box, Show Only Diffs, Primarily Nodes, Show Removed off, and the View toggles (Show External Packages, Show Platform Libraries, Show Other Build Units). A box that isn't on the map right now is left alone, and so is everything inside it. Expand Diffs never brings a hidden box back. |
| "**all** code-based nodes including build units" | Build units, namespaces, code folders, code files, types and members of the system's own code. Not external packages or anything inside them, and not method flow nodes. *(Q9, Q15)* |
| "hide **everything** except the items selected" | Every shown box on the current view, except the selected boxes, the boxes that hold them, and the boxes inside them. Selected external packages don't count as kept. *(Q12, Q13)* |
| "Do not hide other stuff. This action has an **addative** effect only" | Expand Diffs From Here only adds to the map: it opens boxes and brings back the hidden boxes on the call stack (every item on a kept branch and the boxes holding it), and never closes or hides anything. It undoes Hide, Hide Everything Else, Show Only Diffs and Show Removed off for those boxes, not Primarily Nodes or the View toggles. *(Q7, Q21–Q23)* |
| "expand **only** diffs that can trace a connection to or from this node" | The diff boxes Expand Diffs would open, limited to those inside the starting box or holding an item on a branch from it. *(Q5, Q6, Q17)* |
| "search that node's **call stack** recursively" (a **branch**) | From the starting box, follow connections one way only, down (what it calls, inherits from, implements) or up (what does that to it), through any number of items, changed or not, never turning around. Every connection counts, including links between build units. A branch is kept only up to its last diff item; one with no diff item is dropped. *(Q17–Q20)* |

Words used below (same as requests 016 and 025):

- **Box**: a node on the map, such as a build unit, namespace, folder, code file, type or member.
- **Open a box** (expand): show what's inside a box in place, with everything around it staying on
  the map. A **closed box** shows only its name.
- **Diff node**: a node the open plan marks new, removed, modified, renamed or moved, or whose
  change is flagged ("⚠ Plan"). A box holding a change is itself modified, so it's a diff node.
- **Shown**: on the map right now, not left off by any kind of hiding.
- **Current view**: the level shown in the window's current tab.
- **Connection**: a link between two items, whether made by hand or found in the code (calls,
  inherits, implements, source reference), drawn as a line between the boxes that hold its ends.
- **Starting box**: a box the user picked Expand Diffs From Here on: the box right-clicked, or
  each selected box when several are selected.
- **Selected boxes**: the box right-clicked, or all the boxes selected when the user right-clicks
  one of several selected boxes.

## Breakdown

### Desktop app

1. **How will the user find Expand Diffs?**
   As a new item, **Expand Diffs**, in the Diffs submenu of the View menu, next to Show Only Diffs,
   Primarily Nodes and Show Removed. **(C)**
   1. **When will it be available?**
      Only while a plan is open, because the whole Diffs submenu is shown only then. **(A)**
   2. **On which levels will it do something?**
      On the levels where boxes open in place: a component's level (build units, and the code
      inside them) and a build unit's code level (namespaces or folders, code files, types, and
      external packages). On the world view, the System level and a method flow, no box opens in
      place, so the item is greyed out there: shown in the Diffs submenu but not clickable. *(Q1)*
      **(C)**

2. **How will the user expand the diffs?**
   By clicking Expand Diffs. It's a one-time action, not an on/off toggle: it opens boxes once and
   shows no check mark. **(C)**
   1. **Which boxes will it open?**
      Every shown box on the current view that is a diff node and has at least one shown box
      inside it, at every depth. A box that opens may reveal more diff boxes inside it; those open too, until
      only members (or boxes with nothing inside) are left closed. *(clarified "all")* **(C)**
      1. **How far down will it go?**
         Down to the member level. Types open to show their members. Members have nothing inside
         them on the map, so they stay as they are, and no method flow is opened. **(A)**
      2. **Which kinds of diff nodes count?**
         All of them: new, removed, modified, renamed, moved, and flagged. A removed box opens to
         show its removed contents, unless Show Removed is off, which hides it. **(A)**
      3. **What about a diff box whose contents are all hidden?**
         It stays closed. A diff box opens only if at least one thing inside it is shown, so
         Expand Diffs never leaves an empty open box. *(Q2)* **(C)**
   2. **Which boxes will it skip?**
      Unchanged boxes, and every box that isn't shown for any reason (Hide, Show Only Diffs,
      Primarily Nodes, Show Removed off, the View toggles). It doesn't bring any hidden box back.
      *(clarified "only")* **(C)**
   3. **What happens to boxes that are already open?**
      They all stay open, changed or not. Expand Diffs only opens boxes; it never closes one.
      *(Q3)* **(A)**
   4. **What will the user see inside an opened box?**
      Whatever that box shows today when opened by hand. With Show Only Diffs off, unchanged
      children show next to changed ones; with it on, only what Show Only Diffs keeps. **(A)**
   5. **How will open boxes that each show only one box be drawn?**
      As today: a run of open boxes that each show only the next one folds into one box. Expand
      Diffs may create new folds, the same as opening those boxes by hand would. **(A)**
   6. **Will the map move so the user can see the whole diff?**
      Yes. After opening the boxes, the map pans and zooms to fit the whole level on screen, the
      same as View's Fit to View does today. *(Q4)* **(B)**

3. **How will the opened boxes behave afterwards?**
   The same as boxes the user opened by hand. They stay open on that level for that window while
   the system is open, are copied to a new window split off from it, and are never saved. Opening
   them is never unsaved work and never changes the plan or the system. **(A)**
   1. **How will the user close them again?**
      One by one with Collapse, as today. This request adds no "collapse all". **(A)**
   2. **What happens when the plan changes after Expand Diffs?**
      Nothing opens by itself. Since it's a one-time action, a new diff box stays closed until the
      user opens it or clicks Expand Diffs again. **(C)**
   3. **What happens when a hidden box is brought back later?**
      It comes back as it was. Expand Diffs didn't touch it, so it isn't opened. **(C)**

4. **How will the user find Expand Diffs From Here?**
   As a new item, **Expand Diffs From Here**, in the right-click menu of a box, and in the
   right-click menu of several selected boxes, even boxes of different kinds (say, a build unit, a
   type and a member). **(C)**
   1. **On which boxes will it be?**
      On build units and code boxes: namespaces, code folders, code files, types and members.
      External packages and method flow nodes don't get it, and neither does any box inside an
      external package (its namespaces, types and members). *(Q9, Q15)* **(C)**
      1. **What if the selection mixes in something that doesn't get it?**
         The item still shows, as long as at least one selected box gets it. It acts on those
         boxes and ignores the rest of the selection (external packages, lines). *(Q13)* **(C)**
   2. **When will it be available?**
      Only while a plan is open, like the Diffs submenu. With no plan open, it's left out of the
      menu, not greyed out. *(Q10)* **(C)**

5. **How will the user expand the diffs from one box?**
   By clicking Expand Diffs From Here. Like Expand Diffs, it's a one-time action that opens boxes
   once. With several boxes selected, each is a starting box, and it opens every box any one of
   them would open on its own. **(C)**
   1. **Which boxes will it open?**
      The same boxes Expand Diffs would open on the current view (shown diff boxes with something
      shown inside, down to the member level), but only those that are the starting box, are inside
      it, or hold something reached from it through connections. *(clarified "only")* **(C)**
      1. **How far does a connection reach?**
         Along branches, like a call stack. Starting from what's in the starting box, a branch
         follows connections one way only: down (what it calls, inherits from or implements, then
         what those do, and so on) or up (what calls, inherits from or implements it, then what does
         that to those, and so on). A branch never turns around: if A calls B and C also calls B,
         going down from A reaches B but not C. A branch goes through any number of boxes, changed
         or not. If A calls B and B calls C, going down from A reaches both B and C. Every kind of
         connection counts: calls, inherits and implements between code items, and links between
         build units, each with its own direction. *(Q5, Q19, Q20)* **(C)**
         A branch is kept only up to its last diff item: unchanged items can be in the middle of a
         branch but not at its end, so the unchanged items past the last diff on a branch don't
         count, and a branch with no diff item on it doesn't count at all. The starting box is the
         one exception: it counts even though it's unchanged. What a kept branch reaches is every
         item on it, from the starting box to its last diff item, changed or not. *(Q17, Q18)* **(C)**
         A connection reaches the item at its other end. Reaching a whole build unit through a
         link between build units (a saved link, or a source reference) goes on only through that
         build unit's own links to other build units; its code counts as reached only when a link
         between code items (calls, inherits, implements) reaches it. *(Q16)* **(C)**
      2. **Do changes inside the starting box count?**
         Yes. The starting box's own changed contents open too, the same as Expand Diffs would open
         them, plus everything reached through connections. *(Q6)* **(C)**
      4. **What if the starting box isn't a diff?**
         It works the same way. The branches from it, up and down, through unchanged items, find
         the diff items connected to it directly or through other items. Each branch goes on past
         a diff item to the diff items beyond it, and stops at its last diff item. So it opens what
         Expand Diffs From Here would open from each diff item it finds, along the same branches.
         A branch with no diff item on it opens nothing. *(Q17, Q18, Q20)* **(C)**
      3. **Do hidden boxes break the chain?**
         No. The chain is followed on through hidden boxes, the same as through shown ones
         (A calls hidden B, B calls C: C counts). *(Q11)* **(C)**
      5. **What happens to hidden boxes on the call stack?**
         They come back. A hidden box that holds an item on a kept branch is brought back, the same
         way Show Hidden… brings a box back, and opens like any other diff box it would open. In
         the example, selecting a test method, Hide Everything Else, then Expand Diffs From Here on
         it brings back the changed method it references and the boxes that hold it. *(Q21)* **(C)**
         1. **Which boxes come back?**
            Every item on a kept branch, from the starting box to its last diff item, changed or
            not, and the boxes that hold each of them. Their siblings and anything off the call
            stack stay hidden. *(Q22)* **(C)**
         2. **Which kinds of hiding does it undo?**
            Hiding of single boxes: Hide (and Hide Everything Else), Show Only Diffs and Show
            Removed off. A box left off by Primarily Nodes or the View toggles (Show External
            Packages, Show Platform Libraries, Show Other Build Units) stays off, and the branch is
            still followed through it. *(Q23)* **(C)**
         3. **Do the boxes inside a brought-back box come back too?**
            Only the ones on the call stack. A brought-back box then opens like any shown diff box
            Expand Diffs From Here would open, showing what's inside it that isn't hidden. *(Q22)*
            **(C)**
   2. **What does "additive only" mean for it?**
      It only adds to the map: it opens boxes and brings back hidden boxes on the call stack (5.1.5).
      It never closes a box or hides one, and boxes already open stay open. The View menu Expand
      Diffs stays as written: it never brings a hidden box back. *(Q7, Q21)* **(C)**
   3. **Will the map move?**
      Yes. After opening the boxes, the map fits the whole level on screen, the same as Expand
      Diffs and Fit to View. *(Q8)* **(C)**

6. **How will boxes opened from one box behave afterwards?**
   The same as boxes opened by Expand Diffs (3): kept per level in that window, never saved, closed
   one by one with Collapse, and nothing opens by itself when the plan changes. **(A)**

7. **How will the user find Hide Everything Else?**
   As a new item, **Hide Everything Else**, in the right-click menu of the same boxes as Expand
   Diffs From Here (build units, namespaces, code folders, code files, types and members), for one
   box or several selected boxes of mixed kinds. **(C)**
   1. **When will it be available?**
      Always, with or without a plan open, like Hide. *(Q14)* **(C)**
   2. **What if the selection mixes in something that doesn't get it?**
      The item still shows, as long as at least one selected box gets it. Selected boxes that
      don't get it, such as external packages, aren't kept, so they're hidden with everything
      else. Selected lines are ignored. *(Q13)* **(C)**

8. **How will the user hide everything else?**
   By clicking Hide Everything Else. Every shown box on the current view that isn't one of the
   selected boxes is hidden, the same way Hide hides one box. It's a one-time action. **(C)**
   1. **Which boxes stay shown?**
      The selected boxes, the boxes that hold them (a selected member's type, code file,
      namespace or folder, and build unit), and every box inside them. Everything else, siblings
      included, is hidden. *(Q12)* **(C)**
   2. **What happens to the lines?**
      As with Hide today: a line goes when a box at either end is hidden. **(A)**
   3. **Does it reach other levels or windows?**
      No. Like Hide, it only hides boxes on the current view in that window, and is never saved or
      unsaved work. **(A)**
   4. **Does the map move afterwards?**
      As with Hide today. **(A)**

9. **How will the user bring the hidden boxes back?**
   As today: Show Hidden… and Show All Hidden in the View menu, Show Connected Nodes on a box. A
   hidden box comes back as it was. **(A)** Expand Diffs From Here also brings back the hidden
   boxes on the call stack from the boxes it starts from (5.1.5). *(Q21)* **(C)**

10. **How will the user focus on a call stack?**
    By using the two together: select a box on the call stack (or several), pick Hide Everything
    Else, then Expand Diffs From Here. Everything off the call stack stays hidden; the hidden boxes
    on it come back and open (5.1.5), so the map shows the call stack and nothing else. *(Q21)*
    **(C)**

### Command-line app

11. **Will agents get anything new?**
   No. Opening boxes is a desktop map view action; the command-line app has no open or closed
   boxes. **(A)**

## Domain model

| Concept | Status |
|---|---|
| [Plan](../../docs/domain/planning/plan.md) | documented |
| [Plan Change](../../docs/domain/planning/plan-change.md), with its plan status and flags | documented |
| Diff node | documented, as the plan status of a [Plan Change](../../docs/domain/planning/plan-change.md) |
| Box: [Build Unit](../../docs/domain/map/build-unit.md), [External Package](../../docs/domain/map/external-package.md), [Namespace](../../docs/domain/map/code/namespace.md), [Code Folder](../../docs/domain/map/code/code-folder.md), [Code File](../../docs/domain/map/code/code-file.md), [Type](../../docs/domain/map/code/type.md), [Member](../../docs/domain/map/code/member.md) | documented |
| [Component](../../docs/domain/map/component.md) (its level) | documented |
| [System](../../docs/domain/map/system.md) (its level), and the world view | documented |
| [Method Flow](../../docs/domain/map/code/flow/method-flow.md) | documented |
| [Folded Box](../../docs/domain/map/code/folded-box.md) | documented |
| [Integration](../../docs/domain/integration/integration.md) (a connection) | documented |
| [Map Window](../../docs/domain/workspace/map-window.md), which keeps open and hidden boxes per window | documented |
| [Map Tab](../../docs/domain/workspace/map-tab.md), whose shown level is the current view | documented |
| Open box, closed box | in the product; a view state of a box, not a domain concept |
| Expand Diffs, Expand Diffs From Here, Hide Everything Else | new; view actions, not domain concepts |
| Selection of several boxes, and its right-click menu | in the product; a view state, not a domain concept |
| Show Hidden…, Show All Hidden, Show Connected Nodes | in the product; view actions, not domain concepts |
| Box right-click menu, Show Connections To This / From This | in the product; menus and view actions, not domain concepts |
| Diffs submenu, Show Only Diffs, Primarily Nodes, Show Removed | in the product (request 025); menus and view settings, not domain concepts |
| Fit to View | in the product; a view action, not a domain concept |
| Hide, the View toggles (Show External Packages, Show Platform Libraries, Show Other Build Units) | in the product; view actions and settings, not domain concepts |

**Expand the diffs** (2)
- Relationships: the user opens boxes *on* the current view of a map tab. Which boxes open depends
  *on* their plan status in the open plan. Opening a box reveals its members, namespaces, files or
  types, which may open in turn.
- Business policies: available **only** while a plan is open, and greyed out on the world view,
  the System level and a method flow. A box opens **only if** it's a diff node, it's shown, and at
  least one box inside it is shown. Members and method flows are never opened. Hidden boxes stay
  hidden. Open boxes are never closed.
- Business events: **when** the user clicks Expand Diffs, the boxes open once, and **then** the
  map fits the whole level on screen. **After** that, plan changes open nothing by themselves.

**Keep the opened boxes** (3)
- Relationships: opened boxes are kept *by* the map window, per level, like boxes opened by hand.
- Business policies: opening boxes never changes the plan or the system and is never unsaved work.
- Business events: **when** a new window is split off, it copies them. **When** the system closes,
  they're forgotten.

**Find Expand Diffs From Here** (4)
- Relationships: the item is *on* the right-click menu of a build unit, namespace, code folder,
  code file, type or member.
- Business policies: in the menu **only** while a plan is open; otherwise left out. **Not** on
  external packages or method flow nodes. With several selected, shown **if** at least one
  selected box gets it, acting **only** on those.

**Expand the diffs from one box** (5)
- Relationships: the user opens boxes *on* the current view, starting *from* one box. Which boxes
  open depends *on* their plan status and *on* the connections between their contents and the
  starting box.
- Business policies: an item is reached **only if** it's on a branch from the starting box, one way
  (down or up), up to the branch's last diff item; a branch with no diff item reaches nothing.
  A hidden box comes back **if** it is or holds a reached item **and** it was hidden by Hide, Hide
  Everything Else, Show Only Diffs or Show Removed off; **not** if Primarily Nodes or a View toggle
  left it off. A box opens **only if** it's a diff node with something shown inside, **and** it is
  the starting box, is inside it, or holds a reached item. Open boxes are never closed and nothing
  is hidden.
- Business events: **when** the user clicks Expand Diffs From Here, the boxes open once, and
  **then** the map fits the whole level on screen.

**Find Hide Everything Else** (7)
- Relationships: the item is *on* the right-click menu of the same boxes as Expand Diffs From
  Here, one or several selected.
- Business policies: in the menu **whether or not** a plan is open. With several selected, shown
  **if** at least one selected box gets it.

**Hide everything else** (8, 9)
- Relationships: the user hides boxes *on* the current view, keeping the selected boxes.
- Business policies: every shown box is hidden **unless** it's a selected box that gets the item,
  holds one, or is inside one. Hidden boxes are kept by the map window per level, like Hide.
- Business events: **when** the user clicks Hide Everything Else, the boxes are hidden once.
  **After** that, they come back only through Show Hidden…, Show All Hidden, Show Connected Nodes,
  or Expand Diffs From Here for the ones on a call stack.

## Domain changes

None. Expand Diffs is a view action, like Show Only Diffs and the per-box Expand, which the domain
docs don't cover. Plans, plan statuses, boxes and map windows keep their meaning.

## Non-functional requirements

- Expand Diffs only changes what's on screen. It doesn't change the plan or the system, so it works
  while another app holds the edit lock. (Same as the other Diffs items, request 025.)

## Open questions

- **Q1** (1.2): What does Expand Diffs do on a level where no box opens in place: the world view,
  the System level, or a method flow? Is the item greyed out there, or does it do nothing?
  - **Answer:** Greyed out.
- **Q2** (2.1.3): A shown diff box whose contents are all hidden (for example, by Hide or Show
  Removed off): does Expand Diffs open it anyway, showing it empty inside, or leave it closed?
  - **Answer:** Leave it closed.
- **Q3** (2.3): Does Expand Diffs close boxes that are open but unchanged, so only the diff is
  open afterwards, or does it leave them open?
  - **Answer:** Leave them open. Expand Diffs never closes a box.
- **Q4** (2.6): After Expand Diffs, does the map pan and zoom to fit everything on the level, or
  stay where it is?
  - **Answer:** Zoom to fit the whole level, like Fit to View.
- **Q5** (5.1.1): For Expand Diffs From Here, how far does "trace a connection" reach? Only diff
  boxes joined to the starting box directly, or also those reached by following connections onward
  through other boxes (A calls B, B calls C: does C's box open when starting from A)?
  - **Answer:** Follow the whole chain.
- **Q6** (5.1.2): Do changes inside the starting box itself open too (its own changed contents),
  or only boxes reached through connections?
  - **Answer:** Inside counts too.
- **Q7** (5.2): "Do not hide other stuff" contrasts with the View menu version. As written, Expand
  Diffs only opens boxes and skips hidden ones; it never closes or hides anything. Should Expand
  Diffs change (for example, close boxes that aren't diffs), or does Expand Diffs From Here differ
  in another way, such as bringing back hidden connected boxes?
  - **Answer:** No difference. Both only open boxes and skip hidden ones. Expand Diffs stays as
    written.
  - **Later:** for Expand Diffs From Here, replaced by Q21: it brings back hidden boxes on the
    call stack. Expand Diffs stays as written.
- **Q8** (5.3): After Expand Diffs From Here, does the map fit the whole level on screen, or stay
  where it is?
  - **Answer:** Fit the whole level.
- **Q9** (4.1): Which boxes get Expand Diffs From Here? Build units, namespaces, code folders, code
  files, types and members are in. What about external packages and method flow nodes?
  - **Answer:** Neither.
- **Q10** (4.2): With no plan open, is Expand Diffs From Here left out of the right-click menu, or
  shown greyed out?
  - **Answer:** Leave it out.
- **Q11** (5.1.3): When the chain of connections passes through a hidden box (A calls hidden B, B
  calls shown C), does the trace keep going to C, or stop at B?
  - **Answer:** Keep going to C. B stays hidden.
  - **Later:** "B stays hidden" is replaced by Q21 and Q22: B is on the call stack, so it comes back.

- **Q12** (8.1): Besides the selected boxes, what does Hide Everything Else keep shown? The boxes
  that hold them (a member's type, file, namespace and build unit), and the boxes inside them?
  - **Answer:** Keep the holders and the contents.
- **Q13** (4.1.1, 7.2): When the selection also holds something that doesn't get these items (an
  external package or a line), are the items left out of the menu, or do they act on the boxes
  that get them and ignore the rest?
  - **Answer:** Act on the rest. Hide Everything Else hides the unsupported boxes with everything
    else.
- **Q14** (7.1): Is Hide Everything Else only there while a plan is open, like Expand Diffs From
  Here, or always, like Hide?
  - **Answer:** Always.

- **Q15** (4.1): Do the namespaces, types and members inside an external package get Expand Diffs
  From Here and Hide Everything Else?
  - **Answer:** No. Nothing from an external package gets them.
- **Q16** (5.1.1): When the chain reaches a whole build unit through a link between build units,
  does it go on through all of that build unit's code, or only through its own links to other
  build units?
  - **Answer:** Only its links to other build units.

- **Q17** (5.1.4): When Expand Diffs From Here starts from a diff item, how far does it follow
  connections? Today it follows the whole chain through any box, changed or not (Q5), so starting
  from the diff items a non-diff box reaches opens the same boxes as starting from the non-diff box
  itself. Should it instead follow connections only through diff items (a chain of changed items),
  only one step out, or stay as it is?
  - **Answer:** Follow only paths that contain diffs and end when there are no more diffs. The
    ends of a branch must be diffs; non-diffs can be in the middle, just not at the end. The
    exception is the node the action was run on. Show all branches that contain diffs, stopping at
    the last diff in the branch.
- **Q18** (5.1.4): When searching from a non-diff starting box for the diff items connected to it,
  does the search stop at the first diff item on each path, or go on past diff items to find the
  ones beyond them too?
  - **Answer:** Go on past them (answered with Q17): a branch stops at its last diff item.
- **Q19** (5.1.4): The tweak says "call stack". Does the search follow only calls, or every
  connection between code items (calls, inherits, implements) and between build units, as the
  chain does today?
  - **Answer:** Every connection: calls, inherits and implements between code items, and links
    between build units.
- **Q20** (5.1.1): Does a branch keep one direction, like a call stack (A calls B and C also calls
  B: going down from A, does C count)?
  - **Answer:** One direction per branch. C doesn't count.
- **Q21** (5.1.5, 5.2, 10): Feedback on the first build. With a test method selected, Hide
  Everything Else, then Expand Diffs From Here showed nothing, because hidden boxes were never
  brought back (the earlier answers to Q7 and Q11). Should Expand Diffs From Here bring back hidden
  boxes on the call stack?
  - **Answer:** Yes. The earlier reading (never brings a hidden box back) misread the request.
    This replaces the "hidden boxes stay hidden" part of the answers to Q7 and Q11.
- **Q22** (5.1.5): Which hidden boxes come back: only the boxes holding a **diff** item on a kept
  branch (and the boxes around it), or every item on a kept branch, unchanged middle steps
  included (A calls unchanged hidden B, B calls changed C: does B come back too)?
  - **Answer:** The whole branch. Every item on a kept branch comes back, from the starting box to
    its last diff, unchanged middle steps included: B and C both come back.
- **Q23** (5.1.5): Which kinds of hiding does it undo? Hide (and Hide Everything Else) for sure.
  What about boxes left off by Show Only Diffs, Show Removed off, Primarily Nodes, or the View
  toggles (Show External Packages, Show Platform Libraries, Show Other Build Units)?
  - **Answer:** Box hiding only: Hide (and Hide Everything Else), Show Only Diffs and Show Removed
    off. Primarily Nodes and the View toggles stay as they are, so boxes they leave off stay off.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

Fixed while checking: added Folded Box, Map Tab and the hiding actions to the Domain model (C2).
After clarifying, added Fit to View to the Domain model (C2).
After adding Expand Diffs From Here: added Integration and the box right-click menu to the Domain
model (C2).
After adding Hide Everything Else: added the selection of several boxes, Show Hidden…, Show All
Hidden and Show Connected Nodes to the Domain model (C2).
After the non-diff tweak: added "branch" to Clarified terms; it's a way of tracing on the map, not
a domain concept, so the Domain model and Domain changes don't change (C2, C3).
After the feedback that From Here brings back hidden boxes (Q21–Q23): reworked 5.1.3, 5.1.5, 5.2,
9 and 10 and the action policies. Bringing a box back is already in the Domain model (Show Hidden…
and Show Connected Nodes), so the Domain model and Domain changes don't change (C2, C3).
