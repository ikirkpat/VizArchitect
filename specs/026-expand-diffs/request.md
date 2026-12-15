# Request 026: Expand Diffs

**Source:** reported directly

> I want the ability to expand all diff nodes down to the member level in the current view so that
> I can take in the shape of the whole diff.
>
> Add a menu action under the "Diffs" menu (requires 025 to be done) called "Expand Diffs". This
> will expand all nodes that have children down to the member level (so you see the members but
> not the flow of the members). This button only expands what's not hidden by other things in the
> "View" menu and through other means like context menu per-item hiding.

## Clarified terms

| Term in the request | What it means |
|---|---|
| "expand **all** diff nodes" / "expand **all** nodes that have children" | Only diff nodes. Expand Diffs opens every box on the level that is a diff node and has something inside it. An unchanged box (such as an untouched class next to a changed one) stays as it is. Because a box holding a change is itself modified, the whole path down to every change opens. |
| "**only** expands what's not hidden" | Every kind of hiding counts, with no exceptions: Hide on a box, Show Only Diffs, Primarily Nodes, Show Removed off, and the View toggles (Show External Packages, Show Platform Libraries, Show Other Build Units). A box that isn't on the map right now is left alone, and so is everything inside it. Expand Diffs never brings a hidden box back. |

Words used below (same as requests 016 and 025):

- **Box**: a node on the map, such as a build unit, namespace, folder, code file, type or member.
- **Open a box** (expand): show what's inside a box in place, with everything around it staying on
  the map. A **closed box** shows only its name.
- **Diff node**: a node the open plan marks new, removed, modified, renamed or moved, or whose
  change is flagged ("⚠ Plan"). A box holding a change is itself modified, so it's a diff node.
- **Shown**: on the map right now, not left off by any kind of hiding.
- **Current view**: the level shown in the window's current tab.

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

### Command-line app

4. **Will agents get anything new?**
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
| [Map Window](../../docs/domain/workspace/map-window.md), which keeps open and hidden boxes per window | documented |
| [Map Tab](../../docs/domain/workspace/map-tab.md), whose shown level is the current view | documented |
| Open box, closed box | in the product; a view state of a box, not a domain concept |
| Expand Diffs | new; a view action, not a domain concept |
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
