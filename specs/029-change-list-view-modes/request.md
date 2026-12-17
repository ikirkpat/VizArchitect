# Request 029: Change List View Modes

**Source:** reported directly

> In the diff list in a plan, I want a toggle next to the collapse button that toggles minimal vs
> compact vs structured view modes in the diff list.
>
> * The structured mode is how the diff list behaves right now.
> * The compact mode will have the following difference from structured mode:
>
> if a node in the list is the only child shown of it's parent in that list, that child node list
> item folds up into it's parent's list item on the same line. Do this recursively. The combined
> item should be formatted like this:
>
> **ChildNode** <{nodeType}> {diffType} (path to node including it's parent)
>
> However, this should only apply up to and not including the coponent. So components should get
> their own line and only 1 level below them should start folding into eachother.
> Also, use a `#` to separate build units from their namespaces to help visualize that distinction
> in folding (see my example)
>
> An example: use the screenshot as the structured mode. The minimal mode view of that would be
> something like this:
>
> ```
> MiRead <system> Modified
>   MiRead.Core <component> Modified
>     Core <namespace> Modified (API#MiRead/Api/)
>       SomeClass <class> New
>       ClassroomsController <class> Modified (Endpoints/Classrooms/)
>   MiRead.Tests <component> Modified
>     Authentication <namespace> Modified (MiRead.Api.Common#MiRead/Api/Common/)
>       AuthenticationConfiguration <class> Modified
>       MiCredentialsSignIn <static class> Modified
> ```
>
> * Minimal view will simply list every node that is changed individually with it's path at the
>   end of the line like in the compact view. It won't show a structured tree like in the
>   structured view mode
>
> *(Screenshot: the change list today, in Structured mode. MiRead «system» → MiRead.Core
> «component» → API «build unit» → MiRead → Api → Core «namespace» holding SomeClass «class» New
> and Endpoints → Classrooms → ClassroomsController «class» Modified; and MiRead.Tests «component»
> → MiRead.Api.Common «build unit» → MiRead → Api → Common → Authentication «namespace» holding
> AuthenticationConfigurations «class» and MiCredentialsSignIn «static class», all Modified.)*

## Clarified terms

| Term in the request | What it means |
|---|---|
| "list **every** node that is changed" (Minimal) | Every entry the plan changes itself, of every kind: boxes, types whose members changed (members never get their own line, so the type stands in for them), methods whose flow changed, flow steps, and links. An entry that is "Modified" only because something inside it changed (such as the system, a component or a namespace in the example) is left out. |
| "the **only** child shown of its parent" (Compact) | A child folds into its parent only when the parent is "Modified" just because of what's inside it. A parent the plan changes itself (new, removed, renamed, moved, modified by its own edits, or flagged "⚠ Plan") keeps its own line, so its status still shows. "Shown" means in the list, whether or not the user has closed the entry with its arrow (Q4). |
| "this should **only** apply up to and not including the component" (Compact) | The system and components always keep their own line. Folding takes in build units, namespaces, code folders, code files and types, plus external packages and package groups. Methods, flow steps, links and external systems always keep their own line. |

The example in the request is the Compact mode example; calling it "minimal" was a slip (Q11).

Words used below:

- **Change list**: the list of the open plan's changes, shown in the plan changes panel at the
  side of a map window, under the plan's title, with its Collapse button. (The request calls it
  the "diff list".)
- **Entry**: one line of the change list today: an item, its kind (such as «class»), and its
  plan status (such as Modified), with the entries inside it below it.
- **Changed itself**: the plan has its own change for the entry: it's new, removed, renamed or
  moved, has its own edits, is a type whose members changed, or is flagged. The opposite is an
  entry that is "Modified" only because something inside it changed.
- **View mode**: how the change list lays its entries out: **Structured**, **Compact** or
  **Minimal**.
- **Folded line**: in Compact mode, one line standing for a run of entries where each holds only
  the next. It shows the last entry of the run, with the path of the ones above it.
- **Path**: the names of the entries a line stands in for or sits under, written after the line in
  brackets. Namespaces, folders and files are each followed by `/`; a build unit or external
  package is followed by `#` instead; types and methods are joined with `.`.

## Breakdown

### Desktop app

1. **How will the user switch between view modes?**
   With a new three-way choice next to the change list's Collapse button, showing Structured,
   Compact and Minimal at once with the current one marked. One click picks any mode. **(C)**
   *(Q1)*
   1. **Which mode is on when a plan is opened?**
      The window's current mode. Opening another plan doesn't change it. On a machine where no
      mode has ever been picked, it's Minimal. **(C)** *(Q2)*
   2. **How will the chosen mode be remembered?**
      Each window keeps its own mode, and a window split off from another starts with that
      window's mode. The last mode picked in any window is also kept on this machine, so the next
      run of the app, and a window opened any other way, starts with it. It's never saved with the
      system or the plan, and picking a mode is never unsaved work. **(C)** *(Q3, Q12)*
   3. **What happens to the choice while the list is collapsed or hidden?**
      Collapse and Hide work as today. The mode stays as chosen and applies again when the list
      comes back. **(C)**

2. **How will the user read the list in Structured mode?**
   Exactly as today: a tree that follows the map, from the system down through components, build
   units, namespaces or folders, files and types, with methods, flow steps and links where they sit
   today. **(A)**

3. **How will the user read the list in Compact mode?**
   As the Structured tree, with runs of single entries folded onto one line. **(C)**
   1. **Which entries fold?**
      An entry folds into its parent's line when it's the only entry inside that parent, and the
      parent is "Modified" only because of what's inside it. This repeats down the run, so a chain
      of single entries becomes one line. **(C)**
      1. **Where does folding start and stop?**
         The system and components always keep their own line. Build units, namespaces, code
         folders, code files, types, external packages and package groups can fold. Methods, flow
         steps, links and external systems never fold: they keep their own line, and a parent
         whose only entry is one of them doesn't fold into it. **(C)**
      2. **What about a parent the plan changed itself?**
         It keeps its own line, so its own status (such as New or Renamed) still shows. The
         entries inside it can still fold among themselves. **(C)**
      3. **Does an entry the user has closed (with its arrow) still fold with its only entry?**
         Yes. Folding looks at what's in the list, not at what's open, so the list doesn't reshape
         as the user opens and closes entries. **(C)** *(Q4)*
   2. **How will a folded line read?**
      **Name** «kind» Status (path), where the name, kind and status are the last entry's, and the
      path lists the entries above it in the run, from the top of the run down. For example:
      **Core** «namespace» Modified (API#MiRead/Api/), and **ClassroomsController** «class»
      Modified (Endpoints/Classrooms/). A line that doesn't fold has no path. **(C)**
      1. **How is the kind written?**
         The way the list writes kinds today, «class», in every mode. **(A)** *(Q5)*
      2. **What goes after an external package's name in a path?**
         `#`, as for a build unit, since a package holds namespaces the same way. **(C)** *(Q6)*
      3. **What about a rename or move note, or a "⚠ Plan" warning?**
         The line keeps the last entry's note and warning, as its entry shows them today. The
         entries above it in the run are "Modified" only because of what's inside them, so they
         have none. **(B)**
   3. **How will the user act on a folded line?**
      It acts as the last entry of the run: clicking it goes to that item on the map, its
      open/close arrow opens or closes that entry, and Revert Change reverts it. Reverting it drops
      the same changes as reverting any entry above it in the run would, since each holds only it.
      **(B)**
   4. **How will the folded list stay in order?**
      Entries keep the order they have in Structured mode; a folded line takes the place of the
      top entry of its run. **(A)**

4. **How will the user read the list in Minimal mode?**
   As a flat list, not a tree: one line per entry the plan changes itself, of every kind (boxes,
   types whose members changed, methods whose flow changed, flow steps and links). Entries that are
   "Modified" only because of what's inside them aren't listed. **(C)**
   1. **How will a Minimal line read?**
      **Name** «kind» Status (path), as in Compact mode, with the path to the entry. **(C)**
      1. **Where does the path start?**
         At the component, such as **SomeClass** «class» New (MiRead.Core/API#MiRead/Api/Core/).
         An entry with nothing above it but the system (a changed component, external system,
         external package or package group the system holds directly) has no path. **(C)** *(Q7)*
      2. **How is the path written past a type?**
         Types and methods are joined with `.`, with no separator after the last one. A flow step
         in method Get reads (MiRead.Core/API#MiRead/Api/Core/Endpoints/Classrooms/ClassroomsController.Get).
         **(C)** *(Q8)*
      3. **Where does a link's path lead?**
         To the box its source is drawn in, where Structured mode lists it today. **(C)**
   2. **In what order are Minimal lines listed?**
      In the order they'd appear in the Structured tree, so changes from the same place stay
      together. **(C)** *(Q9)*
   3. **How will the user act on a Minimal line?**
      As on its entry today: clicking goes to the item on the map, and Revert Change reverts it.
      A Minimal line has no open/close arrow, since what's inside it that the plan changed has its
      own line. **(C)**

5. **How will the list update as the plan changes?**
   As today: whenever the plan's changes or the open plan change, the list is read again, now laid
   out in the window's mode. **(B)**

### Command-line app

6. **Will the command-line app's list of changes offer these modes?**
   No. This is desktop only; the command-line app keeps its tree as it is. **(A)** *(Q10)*

## Domain model

**Concepts:**

| Concept | Documented? |
|---|---|
| Plan | Documented |
| Plan Change | Documented (its entries make up the change list) |
| Map Window | Documented (holds the plan changes panel) |
| System, Component, Build Unit, External System, External Package, Package Group | Documented |
| Namespace, Code Folder, Code File, Type, Member | Documented |
| Method Flow (and its steps) | Documented |
| Integration (links) | Documented |
| Change List View Mode | **New** (Structured, Compact, Minimal; Compact's folded lines and the paths are part of it) |

**Actions:**

- **Switch the view mode** (1)
  - Relationships: the user picks a view mode **for** a map window's change list; the machine
    **keeps** the last one picked.
  - Business policies: a window shows **only** one mode at a time. Each window has its own mode; a
    split-off window copies its source's. A new run, or a window opened any other way, starts
    **with** the last mode picked on this machine, or Minimal **if** none was ever picked. The
    mode is **never** saved with the system or plan.
  - Business events: **when** the user picks a mode, the list is laid out again in it and the
    machine remembers it.
- **Read the list in Compact mode** (3)
  - Relationships: a folded line **stands for** a run of entries; it **shows** the last entry and
    the path **of** the entries above it.
  - Business policies: an entry folds **only if** it's the only entry in its parent **and** the
    parent is Modified only because of what's inside it, whether or not the parent is closed. The
    system, components, methods, flow steps, links and external systems **never** fold. A path
    puts `#` after a build unit or external package, `/` after a namespace, folder or file, and
    `.` between types and methods.
  - Business events: folding is worked out again **whenever** the list is read.
- **Read the list in Minimal mode** (4)
  - Relationships: each line **shows** one plan change and the path **to** it, from its component.
  - Business policies: a line is listed **only if** the plan changes its entry itself. Lines keep
    the Structured tree's order.
- **Act on a line** (3.3, 4.3)
  - Relationships: a line **goes to** its item on the map; Revert Change **reverts** its change.
  - Business policies: a folded line acts as the last entry of its run.
- **Keep the list up to date** (5)
  - Business events: **when** the plan's changes or the open plan change, the list is read again
    in the window's mode.

## Domain changes

- **Adds** Change List View Mode (from 1, 3 and 4): how a map window's plan change list lays out
  its entries: Structured (the tree that follows the map), Compact (that tree with runs of single
  entries folded onto one line with their path), or Minimal (a flat list of only the entries the
  plan changes itself, each with its path from its component); kept per window, with the last one
  picked remembered on the machine.
  `/mich-docs-init-domain-concept "Change List View Mode" Workspace`
- **Redefines** [Plan Change](../../docs/domain/planning/plan-change.md) (from 2, 3 and 4),
  `planning/plan-change.md`:
  - **Concept doc, Rules:** replace "The change list follows the map: the system, its components,
    build units, namespaces or folders, and types." with "In Structured mode, the change list
    follows the map: the system, its components, build units, namespaces or folders, and types.
    Compact and Minimal modes lay the same changes out differently (see
    [Change List View Mode](../workspace/change-list-view-mode.md))."
  - **Related concept docs:** none change.
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change.
- **Redefines** [Map Window](../../docs/domain/workspace/map-window.md) (from 1.2),
  `workspace/map-window.md`:
  - **Concept doc, Rules:** in "Each window keeps its own View choices … and plan changes panel
    (its width, whether its tree is collapsed, and whether it's hidden to a strip at the edge)",
    add "and its change list view mode" to what the plan changes panel keeps, and add the rule:
    "The change list view mode last picked in any window is kept on this machine; a new run of the
    app, and a window not split off from another, starts with it (Minimal until one is picked)."
  - **Related concept docs:** none change (the new concept's doc lists Map Window as related).
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change (the new concept's relationship to Map Window is added with it).

## Non-functional requirements

None.

## Open questions

- **Q1** (1): Is the control one button that steps through Structured → Compact → Minimal, or a
  three-way choice that shows all three at once?
  - **Answer:** A three-way choice showing all three at once.
- **Q2** (1.1): Which mode is the list in when a plan is first opened?
  - **Answer:** Minimal.
- **Q3** (1.2): Is the mode kept per window, copied to a split-off window, and never saved, like
  the panel's other settings? Or should it be remembered between runs of the app?
  - **Answer:** Remembered between runs.
- **Q4** (3.1.3): Does an entry the user has closed with its arrow still fold with its only entry?
  Or does folding count only the entries actually showing?
  - **Answer:** It still folds; folding looks at what's in the list, not what's open.
- **Q5** (3.2.1): Should kinds keep the list's current «class» style, or switch to `<class>` as
  written in the request?
  - **Answer:** Keep «class».
- **Q6** (3.2.2): In a path, does an external package's name get a `#` after it, like a build
  unit's?
  - **Answer:** Yes, use `#`.
- **Q7** (4.1.1): Where does a Minimal line's path start: at the component, at the system, or at
  the build unit?
  - **Answer:** At the component.
- **Q8** (4.1.2): In a path that passes through types and methods, what separates them?
  - **Answer:** `.`, as in ClassroomsController.Get.
- **Q9** (4.2): In what order are Minimal lines listed?
  - **Answer:** The Structured tree's order.
- **Q10** (6): Should the command-line app's list of changes also offer Compact and Minimal, or is
  this desktop only?
  - **Answer:** Desktop only.
- **Q11**: The example in the request is called "the minimal mode view", but it's a tree with
  folded lines. Is it the Compact mode example?
  - **Answer:** Yes, it's the Compact example.
- **Q12** (1.2, from Q3): With several windows open, does picking a mode in one window change it in
  every window, or does each window keep its own?
  - **Answer:** Each window keeps its own; a split-off window copies its source's, and the last
    mode picked in any window is what new runs and other new windows start with.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

Fixed while checking: Map Window added to Domain changes, since the panel now keeps one more
setting per window (C3); the command-line app's change list got its own question (C1). After
clarifying: Q3's answer raised Q12 about several windows, which was asked and answered; Map
Window's rule now also covers the mode kept on the machine (C3); the "is the example Compact"
question moved from the breakdown into Clarified terms, now that it's answered (C1).
