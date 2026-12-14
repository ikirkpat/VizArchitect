# Request: Multiple windows and tabs

**Source:** reported directly

> As an architect, I want to have multiple windows and tabs open so that I can easily compare
> different parts of the system's architecture together.
>
> **Acceptance criteria**
>
> - A. I can open a node (anywhere clicking would open a node's scope, such as the search result
>   list or diff list) in a new tab (middle mouse button click, CTRL+double click, context menu item
>   "Open in New Tab", CTRL+T while selected).
> - B. I can open a node (anywhere clicking would open a node's scope, such as the search result
>   list or diff list) in a new window (CTRL+SHIFT+click, context menu item "Split to New Window",
>   CTRL+N while selected).
> - C. I can open a new tab without a current selection (CTRL+T without selection, a little
>   "new tab" button at the end of the tab list). This just opens the new tab in the current scope.
> - D. I can open a new window without a current selection (CTRL+N without selection, an
>   "Add New Window" item in the View menu). This just opens the new window in the current scope.
> - E. I can hide the diff/comment list drawer in the plan mode view.
> - F. I can drag tabs to re-order them.
> - G. I can detach a tab from a window to make a new window for it (context menu on the tab with
>   item "Split to New Window", click+drag leaving the tab bar after about a few millimeters).
> - H. I can join a tab to an existing window by dragging it over that window's tab bar. This adds
>   it at the position where I drop it (first half of another tab drops it before that tab, second
>   half drops it after).
>
> **UI design**
>
> - The tab list goes right below the nav menu.
>   - Move the "Edit System" action into the "Edit" menu, and remove the "Refresh all Code" button,
>     leaving just the item in the "Edit" menu.
>   - The tab list looks like the ones in Google Chrome or VS Code.
>   - Each tab is named after the item it's scoped into (name only).
>   - Tabs with unsaved changes show the same mark the window title does.
> - Windows that aren't the primary window don't have the "File" or "Edit" menus.
>   - Move the Plan menu item into the "File" menu instead of the "Edit" menu.
> - Opening a node that's already open in the current window just switches to that tab (except
>   breadcrumb navigation, which opens in the current tab).
> - Opening a node that's open in another window ignores that other window and opens it as if it
>   weren't open anywhere (even when opening it in yet another new window).
> - Every window's title shows the same unsaved mark for the whole system, not per window.
> - For G and H, use Google Chrome's animation style (see the screencast
>   `/home/lydian/Videos/Screencasts/Screencast from 2026-12-14 08-54-23.mp4`).
> - Each window has its own copy of the View choices and per-node view actions (like "Hide" in a
>   node's context menu). A new window starts with the choices of the window it was split from. If
>   it opens on the same scope, it also starts with the same pan and zoom, which can then differ
>   from window to window.
> - Each tab keeps its own back/forward history.

**Terms used below**

- **Node**: a box on the map you can scope into: a system, external system, component, build
  unit, external package, package group, namespace, code folder, code file, type, or member with a
  method flow.
- **Scope**: the map level a node opens onto (its inside, or a member's method flow), or the world
  view. Scoping into a node is "opening" it.
- **Primary window**: the window the app opens with, the only one with the File and Edit menus.
  **Secondary window**: any other window.
- **Tab bar**: the row of tabs right below a window's menus.
- **View choices**: the View menu toggles and options: layout direction, Show External Packages,
  Show Platform Libraries, Show Other Build Units, Diffs Only, line labels, and so on.
- **Per-box view actions**: things done to boxes only to change what's shown: Hide / Show Hidden /
  Show All Hidden, Expand / Collapse, hiding and showing connections, moving boxes, Reset Layout.
- **Plan changes panel**: the drawer at the side of the map, shown while a plan is open, holding
  the plan's title, its change list and its comments list. (The request calls it the "diff/comment
  list drawer".)

**Absolute terms**

- "**anywhere** clicking would open a node's scope" (A, B): every place except breadcrumbs.
  Clicking a breadcrumb always opens in the current tab. Each breadcrumb gets a context menu with
  "Open in New Tab" and "Split to New Window" instead.
- "**All** windows will show the same indicator": every window, primary and secondary, without
  exception.
- "**Each** window has its own copy of the View selections and per-node view actions": all of
  them, with no exceptions. That includes Group Code by Folder, which today is saved with the
  system. It becomes a temporary toggle like the other View choices: kept per window, never saved,
  never counted as unsaved work. (The user's reason: systems with more than one language want
  different groupings for different code, so it was never really a system-wide choice.)
- "Windows that aren't the primary window **won't** have the File or Edit nav menu items": only
  those two menus are gone. Everything else, including editing on the map, comments, and shortcuts
  like Ctrl+S, still works in a secondary window.
- "**Each** tab maintains its own back/forward history": yes. A tab opened from another tab (or a
  window opened from one) starts with a copy of that tab's history, as Chrome does when it
  duplicates a tab. A tab that's moved, detached, or joined to another window keeps its history.

## Breakdown

1. **How will an architect open a node in a new tab?**
   With middle-click, Ctrl+double-click, the "Open in New Tab" context menu item, or Ctrl+T while
   the node is selected. **(C)**
   1. **How will they do it on the map?**
      Middle-click a box, Ctrl+double-click it, right-click it and pick "Open in New Tab", or
      select it and press Ctrl+T. Today a box opens in place by double-click or by its context
      menu's "Open". **(C)**
      1. **How will Ctrl+T behave when several boxes are selected?**
         Not stated. See open question 3.
      2. **How will Ctrl+double-click get along with Ctrl+click, which today adds or removes a box
         from the selection?**
         Assumed: the double-click opens the node in a new tab, and the selection is left as it
         was before the first click. **(C)**
   2. **How will they do it from the lists that open a node: Find results, the change list, the
      comments list, and the back/forward buttons and back list?**
      The same gestures on a row or button: middle-click, Ctrl+double-click, and an "Open in New
      Tab" item in the row's context menu. Ctrl+T on a selected row works the same way. Today those
      lists only open in place. **(C)**
      1. **What does opening a comments-list row in a new tab do besides opening the scope?**
         The same as opening it in place today: it shows where the comment is drawn and opens that
         thread, in the new tab. **(C)**
      2. **What does opening a Find result in a new tab do?**
         The same as opening it in place today: the new tab goes to the result's level, selects
         the result, and centers on it. **(C)**
   3. **How will they do it from the breadcrumbs?**
      Right-click a breadcrumb and pick "Open in New Tab". A plain click still opens that level in
      the current tab, as it does today. **(C)**
   4. **Where will the new tab go in the tab bar, and does it become the active tab?**
      Not stated. See open question 4.
   5. **What will the new tab start with?**
      The node's scope, a copy of the back/forward history of the tab it was opened from, and the
      window's View choices and per-box view actions (they belong to the window). **(C)**
      1. **What pan and zoom will it start with?**
         If it opens on the same scope as the tab it came from, the same pan and zoom (as for
         windows). Otherwise the level's usual starting view, as today. **(C)**
   6. **What if the node is already open in a tab of this window?**
      The window switches to that tab instead of opening another one. **(C)**
      1. **When doesn't that rule apply?**
         Breadcrumbs, which always open in the current tab, and Ctrl+T or the "new tab" button with
         nothing selected, which always make a new tab on the current scope (see 3). Whether
         back/forward also opens in the current tab is open question 5. **(C)**
   7. **What will the tab be called?**
      The name of the node it's scoped into, name only (no kind or path). A method flow's tab is
      its member's name. What the world view's tab is called is open question 6. **(C)**
   8. **How will a tab show that it has unsaved changes?**
      With the same mark the window title uses. Which changes count for a tab is open question 7.
      **(C)**

2. **How will an architect open a node in a new window?**
   With Ctrl+Shift+click, the "Split to New Window" context menu item, or Ctrl+N while the node is
   selected, in every place from 1.1–1.3 (breadcrumbs only through their context menu). **(C)**
   1. **Is it Ctrl+Shift+click or Ctrl+Shift+double-click on the map, where a plain click only
      selects and a double-click opens?**
      Not stated. See open question 2.
   2. **How will Ctrl+N work, given that Ctrl+N means New System today?**
      Not stated. See open question 1.
   3. **What will the new window start with?**
      One tab on the node, with a copy of the history of the tab it was opened from. It also gets
      a copy of the View choices and per-box view actions of the window it was opened from, and
      their pan and zoom if it opens on the same scope. It's a secondary window: no File or Edit
      menu. **(C)**
   4. **What if the node is already open in another window?**
      That's ignored. It opens as if it weren't open anywhere. If it's open in a tab of the
      current window, opening it in a new window still makes the new window (the switch-to-tab
      rule is only for opening in a tab). **(C)**

3. **How will an architect open a new tab with nothing selected?**
   Press Ctrl+T with nothing selected, or click the small "new tab" button at the end of the tab
   bar. The new tab opens on the current tab's scope, with its pan, zoom and a copy of its
   history. **(C)**

4. **How will an architect open a new window with nothing selected?**
   Press Ctrl+N with nothing selected (see open question 1), or pick "Add New Window" from the View
   menu. The View menu is in every window, so this works from secondary windows too. The new
   window opens on the current scope, with copies of the current window's View choices, per-box
   view actions, pan and zoom, and of the current tab's history. **(C)**

5. **How will an architect switch between tabs?**
   Click a tab in the tab bar. Only the active tab's scope is shown in the window. **(C)**

6. **How will an architect close a tab or a window?**
   Not in the request. See open question 8.

7. **How will an architect reorder tabs?**
   Drag a tab along the tab bar. The other tabs slide out of the way as in Chrome, and the tab
   lands where it's dropped. **(C)**

8. **How will an architect detach a tab into a new window?**
   Right-click the tab and pick "Split to New Window", or drag the tab more than a few millimeters
   off the tab bar. The tab follows the pointer as in Chrome, and when dropped away from any tab
   bar it becomes a new secondary window there. **(C)**
   1. **What does the detached tab keep?**
      Its history, scope, pan and zoom. Its new window starts with copies of the View choices and
      per-box view actions of the window it left. **(C)**
   2. **What happens to the window it left?**
      It keeps its other tabs. If that was a secondary window's only tab, dragging it simply moves
      that window, as in Chrome. What happens when the primary window has no tabs left is open
      question 9. **(C)**

9. **How will an architect join a tab to another window?**
   Drag it over that window's tab bar and drop it. Dropped on the first half of a tab, it goes
   before that tab; on the second half, after it. The other tabs slide aside as in Chrome. **(C)**
   1. **What does the joined tab keep?**
      Its history, scope, pan and zoom. It takes on the receiving window's View choices and per-box
      view actions, because those belong to the window. **(C)**
   2. **What happens to the window it left?**
      As in 8.2. A secondary window with no tabs left closes. **(C)**

10. **How will each window keep its own View choices and per-box view actions?**
    Every View choice and per-box view action is kept per window and applies to all of that
    window's tabs. Changing one in one window doesn't touch the others. Today there's only one
    window. **(B)**
    1. **How will Group Code by Folder behave?**
       Like every other View choice: a temporary toggle kept per window, copied into a new window
       from the window it was split from, never saved with the system, and never counted as
       unsaved work. Today it's one shared setting of the system, saved with it, and switching it
       is an unsaved change to the actual state. **(B)**
       1. **What grouping will the first window start with when a system is opened?**
          Not stated. See open question 15.
       2. **What happens to the grouping already saved in existing systems?**
          Assumed: it's no longer read or written. A system saved with "by folder" opens with the
          starting grouping from 10.1.1. **(B)**
       3. **How will the command-line app handle grouping, now that there's no saved setting to
          set or report?**
          Not stated. See open question 16.
    2. **How will the plan changes panel's state (hidden, collapsed, width) behave?**
       See open question 11.

11. **How will each tab keep its own back/forward history?**
    Back, Forward, the back list and Alt+Left / Alt+Right work on the active tab's history only.
    Today there's one history for the whole window. **(B)**

12. **How will an architect see that the system has unsaved changes?**
    Every window's title shows the same `*` mark whenever the system has unsaved work, no matter
    which window made the change. Today that's only the one window. **(B)**

13. **How will an architect change and save the system from a secondary window?**
    The same way as in the primary window, except through the File and Edit menus: editing on the
    map, comments, palette drafts, Revert Change, and shortcuts like Ctrl+S and Ctrl+R all work.
    **(C)**
    1. **How will a change made in one window show in the others?**
       Right away. Every window shows the same open system and the same unsaved work. **(C)**
    2. **How will opening or closing a plan affect the windows?**
       Not stated. See open question 10.

14. **How will an architect hide the plan changes panel?**
    Not designed in the request beyond "can hide it". Today it can be resized, and the change list
    and comments list inside it can each be collapsed, but the panel itself can't be hidden while
    a plan is open. **(C)**
    1. **How will they show it again, and is it hidden per window?**
       Not stated. See open question 11.

15. **How will the menus change?**
    1. **Edit System**: moves from a button above the map into the Edit menu. **(B)**
    2. **Refresh All Code**: its button above the map goes away. The Edit menu item stays. **(B)**
    3. **Plan**: the Plan submenu (New, Open, Close, Edit, Delete Plan) moves from the Edit menu
       to the File menu. **(B)**
    4. **Add New Window**: a new View menu item (see 4). **(C)**
    5. **Secondary windows**: have no File or Edit menu. **(C)**

16. **How will Find work with several tabs and windows?**
    Find opens from a window and searches from that window's active tab's level, as today.
    Opening a result in place uses the active tab. The gestures in 1.2 and 2 open it in a new tab
    or window. **(B)**

17. **What will happen to secondary windows when the system is closed, another system is opened,
    a new system is started, or the app exits?**
    Not stated. See open question 12.

18. **What will happen to a tab whose node no longer exists (removed, renamed by a refresh, or
    gone because a plan was closed or its changes were discarded)?**
    Not stated. See open question 13.

19. **Will the open tabs and windows be remembered the next time the system is opened?**
    Not stated. See open question 14.

## Domain model

| Concept | Status |
|---|---|
| Architect | documented as the user role throughout (planner, reviewer) |
| System | documented ([System](../../docs/domain/map/system.md)) |
| Node (system, external system, component, build unit, external package, package group, code items, member with a method flow) | documented, one doc per kind under `map/` |
| Plan | documented ([Plan](../../docs/domain/planning/plan.md)) |
| Plan Change (change list entries) | documented ([Plan Change](../../docs/domain/planning/plan-change.md)) |
| Thread / Comment (comments list rows) | documented ([Thread](../../docs/domain/planning/feedback/thread.md), [Comment](../../docs/domain/planning/feedback/comment.md)) |
| Edit Lock | documented ([Edit Lock](../../docs/domain/storage/edit-lock.md)), unchanged: one app still holds it however many windows it has |
| **Map Tab** | **new** |
| **Map Window** (primary, secondary) | **new** |
| Code grouping (by namespace or by folder) | documented as a rule of [System](../../docs/domain/map/system.md) and in [Namespace](../../docs/domain/map/code/namespace.md) / [Code Folder](../../docs/domain/map/code/code-folder.md); **redefined**: no longer a saved setting of the system, now a View choice of each map window |
| Language Adapter | documented ([Language Adapter](../../docs/domain/adapters/language-adapter.md)); its description ties what it fills in to "the system's grouping", which goes away |
| Command-line app | mentioned throughout the domain docs; affected only through code grouping (open question 16) |
| Scope, breadcrumbs, back/forward history, View choices, per-box view actions, pan and zoom, selection, Find, plan changes panel, unsaved work | already in the product and only mentioned in passing in the domain docs; this request uses them without making them separate concepts |

**Behavior**

- **Open a node in a new tab** (1, 3)
  - Relationships: an architect opens a *node* from a *map window* into a new *map tab* of that
    window. The tab is *scoped into* the node and *copies the history of* the tab it came from.
  - Policies: if the node is already open in a tab of the same window, switch to that tab instead
    (except for breadcrumbs, and for Ctrl+T or the "new tab" button with nothing selected). Tabs in
    other windows are ignored. With nothing selected, the new tab uses the current scope.
    Breadcrumbs open in a new tab only through their context menu.
  - Events: when the tab opens, it starts with its origin tab's pan and zoom if the scope is the
    same.
- **Open a node in a new window** (2, 4)
  - Relationships: an architect *splits* a node from a *map window* into a new secondary *map
    window* with one tab. The window *copies the View choices and per-box view actions of* the
    window it came from.
  - Policies: open tabs in other windows are ignored. A new window is never primary. With nothing
    selected, it opens on the current scope.
  - Events: when the window opens on the same scope, it starts with the same pan and zoom.
- **Switch, reorder, detach and join tabs** (5, 7, 8, 9)
  - Relationships: a *map window* *holds* an ordered list of *map tabs*, one of them active. A
    tab *moves* between windows.
  - Policies: a drop on the first half of a tab goes before it, on the second half after it. A
    drag becomes a detach only after it leaves the tab bar by a few millimeters. A moved tab keeps
    its history, scope, pan and zoom, and takes on the receiving window's view choices. A secondary
    window with no tabs left closes.
  - Events: when the drag leaves the tab bar, the tab comes off. When it's dropped away from any
    tab bar, a new window is made there.
- **Keep view state per window and history per tab** (10, 11)
  - Relationships: a *map window* *has its own* View choices and per-box view actions. A *map tab*
    *has its own* history, scope, pan and zoom.
  - Policies: code grouping is a View choice of the *map window* like the rest. It's never saved
    with the *system*, so switching it isn't unsaved work and doesn't change the *actual state*.
- **Show unsaved work** (1.8, 12)
  - Relationships: every *map window*'s title shows the *system*'s unsaved mark. A *map tab*
    shows the same mark for its own unsaved changes.
  - Policies: the window mark is system-wide, never per window.
  - Events: when any window makes a change, every window's title shows the mark at once.
- **Change and save from any window** (13)
  - Relationships: every *map window* shows the same open *system* and *plan*.
  - Policies: only the primary window has the File and Edit menus. Every other way to change or
    save works in every window.
- **Hide the plan changes panel** (14)
  - Policies: an architect may hide it while a plan is open.
- **Menu moves** (15)
  - Policies: Edit System is in the Edit menu, Refresh All Code only in the Edit menu, Plan in the
    File menu, and Add New Window in the View menu.

## Domain changes

- **Adds: Map Tab** (from breakdown questions 1, 3, 5, 7, 8, 9, 11)
  - Area: `Workspace`
  - Definition: one view of the open system inside a map window, scoped into a single node (or the
    world view) and named after it, with its own back/forward history, pan and zoom, which an
    architect opens, switches to, reorders, and moves between windows.
  - Invocation: `/mich-docs-init-domain-concept "Map Tab" Workspace`
- **Adds: Map Window** (from breakdown questions 2, 4, 8, 9, 10, 12, 13, 15.5)
  - Area: `Workspace`
  - Definition: a desktop app window onto the open system that holds an ordered row of map tabs
    and its own View choices and per-box view actions, either the primary window (the one with the
    File and Edit menus) or a secondary window split off from another.
  - Invocation: `/mich-docs-init-domain-concept "Map Window" Workspace`
- **Redefines: System** (from breakdown question 10.1)
  - File: `map/system.md`
  - **Concept doc**, **Rules** section: remove "A system remembers whether its build units' code
    is grouped by namespace (the default) or by folder; the choice is saved with it." Code grouping
    is no longer part of a system.
  - **Related concept docs**, `README.md`, `ontology.ttl`: no change. The grouping isn't a related
    concept or a relationship there.
- **Redefines: Namespace** (from breakdown question 10.1)
  - File: `map/code/namespace.md`
  - **Concept doc**, **Rules** section: change "Namespaces are shown only when the system's code is
    grouped by namespace." to "Namespaces are shown only in a map window grouped by namespace. Each
    window has its own grouping, which is never saved." Keep "Switching grouping changes only how
    the code is shown, not what's in the build unit."
  - **Concept doc**, opening paragraph: "shown when the map is grouped by namespace, the default"
    keeps its meaning, but "the default" depends on open question 15.
- **Redefines: Code Folder** (from breakdown question 10.1)
  - File: `map/code/code-folder.md`
  - **Concept doc**, **Rules** section: change "Code folders are shown only when the system's code
    is grouped by folder." to "Code folders are shown only in a map window grouped by folder (View
    → Group Code by Folder, a toggle each window keeps for itself and never saves)."
- **Redefines: Code File** (from breakdown question 10.1)
  - File: `map/code/code-file.md`
  - **Concept doc**, **Rules** section: change "Code files are shown only when the system's code is
    grouped by folder." to "Code files are shown only in a map window grouped by folder."
- **Redefines: Plan** (from breakdown question 10.1)
  - File: `planning/plan.md`
  - **Concept doc**, **Rules** section: in "Generating code, Refresh All, the code grouping and the
    code location always change the actual state", drop "the code grouping". It no longer changes
    the system at all.
- **Redefines: Language Adapter** (from breakdown question 10.1)
  - File: `adapters/language-adapter.md`
  - **Concept doc**, opening paragraph: change "its namespaces or code folders (depending on the
    system's grouping)" to "its namespaces and code folders (each map window shows one grouping or
    the other)".

## Non-functional requirements

- Reordering, detaching and joining tabs animate the way Google Chrome's tab bar does (tabs slide
  aside, the dragged tab follows the pointer), matching the screencast
  `/home/lydian/Videos/Screencasts/Screencast from 2026-12-14 08-54-23.mp4`.
- A drag becomes a detach once the tab is about a few millimeters off the tab bar: a physical
  distance, so it feels the same on any screen.
- The tab bar looks and behaves like the tab bars in Google Chrome or VS Code.
- A change made in any window shows as unsaved in every window's title right away, so an
  architect never sees a window claiming there's nothing to save when there is.

## Open questions

1. (2.2, 4) Ctrl+N means **New System** today. Should Ctrl+N become "new window" (and New System
   get another shortcut or none), or should new window use a different shortcut?
2. (2.1) On the map, a plain click selects and a double-click opens. Is "open in new window"
   **Ctrl+Shift+click** (a single click) or **Ctrl+Shift+double-click**, to match Ctrl+double-click
   for a new tab? In the lists, where a single click already opens, is Ctrl+Shift+click right?
3. (1.1.1, 2) When **several boxes are selected**, should Ctrl+T open one tab per selected node,
   and Ctrl+N one window per node (or one window with a tab per node)? Or only the last-clicked
   node?
4. (1.4, 3) Where does a **new tab go**: right after the current tab or at the end of the tab bar?
   Does it become the active tab right away? (Chrome puts a middle-clicked tab in the background
   and a Ctrl+T tab in front.)
5. (1.6.1) Should **back/forward** (and the back list) always stay in the current tab, like
   breadcrumbs, even when the place it goes to is open in another tab of the window?
6. (1.7) What is the **world view's tab** called: "World", the system's name, or something else?
7. (1.8) When does a **tab** show the unsaved mark: when its own node has unsaved changes, when
   anything inside its node does, or something else?
8. (6) How are **tabs and windows closed**? For example a close button on each tab, middle-click
   on a tab, Ctrl+W, and the window's close button. What happens when a window's last tab is
   closed? Does closing the **primary window** close every secondary window and exit (asking about
   unsaved work first), or can secondary windows stay open?
9. (8.2, 9.2) Can the **primary window's last tab** be dragged out or joined to another window? If
   so, does the primary window close and another window become primary (getting the File and Edit
   menus)?
10. (13.2) When a **plan is opened or closed** from the primary window's File menu, do all windows
    switch to that plan together?
11. (10.2, 14, 14.1) How is the **plan changes panel hidden and shown again**: a button on the
    panel, a View menu item, a shortcut? Is its hidden, collapsed and width state kept per window
    (like other view state), or shared by all windows?
12. (17) What happens to **secondary windows** when the system is closed, another system is opened,
    a new system is started, or the app exits?
13. (18) What does a **tab whose node no longer exists** show: the nearest level above it that
    still exists, or does it close?
14. (19) Should the open **tabs and windows be remembered** and come back the next time the system
    is opened, or does the app always start with one window and one tab?
15. (10.1.1) Now that code grouping isn't saved, what does the **first window start with** when a
    system opens: always by namespace (today's default), or a default that depends on each build
    unit's language (for example, folders for languages that don't have namespaces)? If it depends
    on the language, is the toggle still one per window, or one per build unit in each window?
16. (10.1.3) The **command-line app** can set and save the grouping today, and reports it with the
    system. Should that command and that field go away? And how should the app choose a grouping
    when it shows code: always by namespace, or by an option on each command?

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [ ] C4 every open question has an answer. Open questions 1–16 need the user's answers through
  `/mich-clarify-request`.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:**

- C1: added open questions for things the request doesn't cover but the breakdown raised: closing
  tabs and windows (8), what happens to windows when the system changes (12), tabs whose node goes
  away (13), and remembering tabs (14).
- C3: kept scope, history, View choices and the plan changes panel out of **Domain changes**. They
  already exist in the product; only Map Tab and Map Window are new.
- C3 (after the user changed the Group Code by Folder answer): added the redefinitions of System,
  Namespace, Code Folder, Code File, Plan and Language Adapter, whose docs describe code grouping
  as a saved setting of the system.
