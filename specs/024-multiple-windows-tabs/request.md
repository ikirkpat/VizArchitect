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

**Changes to the request agreed while clarifying**

- The new-window shortcut is **Ctrl+Shift+N**, not Ctrl+N. Ctrl+N stays **New System**.
- **Ctrl+W** closes the current tab.
- **Ctrl+Shift+W** closes the current window.
- **Tabs show no unsaved mark.** Only the system-wide mark in every window's title shows unsaved
  work (agreed while designing).
- Closing a secondary window, by any means (the window's own X button included), closes only that
  window. The system stays open in the other windows, and the app keeps running. Closing the
  primary window closes every window with it.
- On the map, opening in a new window is **Ctrl+Shift+double-click**. Everywhere else, it's
  Ctrl+Shift with whatever click already opens in that place.
- **Group Code by Folder** stops being a saved setting of the system. It becomes a temporary toggle
  kept by each window, which starts from the language's natural grouping. The command-line app
  loses its grouping command and field.

**Terms used below**

- **Node**: a box on the map you can scope into: a system, external system, component, build
  unit, external package, package group, namespace, code folder, code file, type, or member with a
  method flow.
- **Scope**: the map level a node opens onto (its inside, or a member's method flow), or the world
  view. Scoping into a node is "opening" it.
- **Primary window**: the window the app opens with, the only one with the File and Edit menus.
  **Secondary window**: any other window.
- **Tab bar**: the row of tabs right below a window's menus.
- **View choices**: the View menu toggles and options: layout direction, Group Code by Folder, Show
  External Packages, Show Platform Libraries, Show Other Build Units, Diffs Only, line labels, and
  so on.
- **Per-box view actions**: things done to boxes only to change what's shown: Hide / Show Hidden /
  Show All Hidden, Expand / Collapse, hiding and showing connections, moving boxes, Reset Layout.
- **Plan changes panel**: the drawer at the side of the map, shown while a plan is open, holding
  the plan's title, its change list and its comments list. (The request calls it the "diff/comment
  list drawer".)
- **Opening click**: the click that opens a node in place in a given spot: a double-click on the
  map and in Find results, a single click in the change list and the comments list's "Show", a
  single click on the back/forward buttons and back list.
- **Natural grouping**: how a language's code is normally organized: by namespace for C# (the only
  language today), by folder for a language without namespaces.

**Absolute terms**

- "**anywhere** clicking would open a node's scope" (A, B): every place except breadcrumbs.
  Clicking a breadcrumb always opens in the current tab. Each breadcrumb gets a context menu with
  "Open in New Tab" and "Split to New Window" instead.
- "**All** windows will show the same indicator": every window, primary and secondary, without
  exception.
- "**Each** window has its own copy of the View selections and per-node view actions": all of
  them, with no exceptions, Group Code by Folder included. It becomes a temporary toggle like the
  others: kept per window, never saved, never counted as unsaved work. (Systems with more than one
  language want different groupings for different code, so it was never really a system-wide
  choice.)
- "Windows that aren't the primary window **won't** have the File or Edit nav menu items": only
  those two menus are gone. Everything else, including editing on the map, comments, and shortcuts
  like Ctrl+S, still works in a secondary window.
- "**Each** tab maintains its own back/forward history": yes. A tab opened from another tab (or a
  window opened from one) starts with a copy of that tab's history, as Chrome does when it
  duplicates a tab. A tab that's moved, detached, or joined to another window keeps its history.

## Breakdown

1. **How will an architect open a node in a new tab?**
   With middle-click, Ctrl plus the opening click, the "Open in New Tab" context menu item, or
   Ctrl+T while the node is the only thing selected. **(C)**
   1. **How will they do it on the map?**
      Middle-click a box, Ctrl+double-click it, right-click it and pick "Open in New Tab", or
      select only it and press Ctrl+T. Today a box opens in place by double-click or by its context
      menu's "Open". **(C)**
      1. **How will Ctrl+T behave when several boxes are selected?**
         As if nothing were selected: it opens a new tab on the current scope (see 3). **(C)**
      2. **How will Ctrl+double-click get along with Ctrl+click, which today adds or removes a box
         from the selection?**
         Assumed: the double-click opens the node in a new tab, and the selection is left as it
         was before the first click. **(C)**
   2. **How will they do it from the lists that open a node: Find results, the change list, the
      comments list, and the back/forward buttons and back list?**
      Middle-click a row or button, Ctrl plus that spot's opening click (Ctrl+double-click in Find,
      Ctrl+click in the change list, comments list and back/forward), or an "Open in New Tab" item
      in the row's context menu. Ctrl+T on the selected row works the same way. Today those lists
      only open in place. (Ctrl plus the opening click is the new-window rule from open question 2,
      applied to new tabs too.) **(C)**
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
      Right after the current tab, as in Chrome. A middle-clicked node opens in a background tab
      and the current tab stays active. Ctrl plus the opening click, the context menu item and
      Ctrl+T bring the new tab to the front. **(C)**
   5. **What will the new tab start with?**
      The node's scope, a copy of the back/forward history of the tab it was opened from, and the
      window's View choices and per-box view actions (they belong to the window). **(C)**
      1. **What pan and zoom will it start with?**
         If it opens on the same scope as the tab it came from, the same pan and zoom (as for
         windows). Otherwise the level's usual starting view, as today. **(C)**
   6. **What if the node is already open in a tab of this window?**
      The window switches to that tab instead of opening another one. **(C)**
      1. **When doesn't that rule apply?**
         Breadcrumbs and back/forward (buttons, back list, Alt+Left / Alt+Right), which always
         navigate in the current tab. Ctrl+T or the "new tab" button with nothing selected, which
         always make a new tab on the current scope (see 3). **(C)**
   7. **What will the tab be called?**
      The name of the node it's scoped into, name only (no kind or path). A method flow's tab is
      its member's name. The world view's tab is "World", like the first breadcrumb. **(C)**
   8. **How will a tab show that it has unsaved changes?**
      It won't. Tabs show only their name. Unsaved work is shown by the system-wide mark in every
      window's title (13). **(C)**

2. **How will an architect open a node in a new window?**
   With Ctrl+Shift plus the opening click, the "Split to New Window" context menu item, or
   Ctrl+Shift+N while the node is the only thing selected, in every place from 1.1–1.3
   (breadcrumbs only through their context menu). **(C)**
   1. **Which click is it in each place?**
      Ctrl+Shift plus that spot's opening click: Ctrl+Shift+double-click on the map and in Find
      results, Ctrl+Shift+click in the change list, comments list and back/forward. **(C)**
   2. **Which shortcut is it, given that Ctrl+N means New System today?**
      Ctrl+Shift+N. Ctrl+N stays New System. **(C)**
   3. **How will Ctrl+Shift+N behave when several boxes are selected?**
      As if nothing were selected: it opens a new window on the current scope (see 4). **(C)**
   4. **What will the new window start with?**
      One tab on the node, with a copy of the history of the tab it was opened from. It also gets
      a copy of the View choices and per-box view actions of the window it was opened from, and
      their pan and zoom if it opens on the same scope. It's a secondary window: no File or Edit
      menu. **(C)**
   5. **What if the node is already open in another window?**
      That's ignored. It opens as if it weren't open anywhere. If it's open in a tab of the
      current window, opening it in a new window still makes the new window (the switch-to-tab
      rule is only for opening in a tab). **(C)**

3. **How will an architect open a new tab with nothing selected?**
   Press Ctrl+T with nothing (or several things) selected, or click the small "new tab" button at
   the end of the tab bar. The new tab opens right after the current tab and becomes active, on the
   current tab's scope, with its pan, zoom and a copy of its history. **(C)**

4. **How will an architect open a new window with nothing selected?**
   Press Ctrl+Shift+N with nothing (or several things) selected, or pick "Add New Window" from the
   View menu. The View menu is in every window, so this works from secondary windows too. The new
   window opens on the current scope, with copies of the current window's View choices, per-box
   view actions, pan and zoom, and of the current tab's history. **(C)**

5. **How will an architect switch between tabs?**
   Click a tab in the tab bar. Only the active tab's scope is shown in the window. **(C)**

6. **How will an architect close a tab?**
   With the × button on the tab, middle-click on the tab, Ctrl+W or Ctrl+F4 for the active tab, or
   "Close Tab" in the tab's context menu. That menu also has "Close Other Tabs", which closes every
   other tab in the window. **(C)**
   1. **Does closing a tab ask about unsaved work?**
      No. Unsaved work belongs to the system, not to a tab, so it's still there in the other tabs
      and windows. (The one exception is in 6.2.) **(C)**
   2. **What happens when a window's last tab is closed?**
      In a secondary window, the window closes, as in Chrome. In the primary window, the app exits,
      as in 7. **(C)**
   3. **Which tab becomes active after the active tab closes?**
      Assumed: the one next to it, as in Chrome (the tab to its right, or to its left if it was
      last). **(C)**

7. **How will an architect close a window?**
   With the window's own close button (the X in its title bar), Ctrl+Shift+W, or by closing its
   last tab. Today the only window's close button exits the app, and there's no Ctrl+Shift+W.
   **(B)**
   1. **What does closing a secondary window do?**
      It closes only that window, however it's closed, the X button included. It never asks about
      unsaved work. The system stays open and unchanged in every other window, and the app keeps
      running. **(C)**
   2. **What does closing the primary window do?**
      Every window closes with it and the app exits. It asks about unsaved work first, as it does
      today. Choosing to cancel leaves every window open. **(B)**

8. **How will an architect reorder tabs?**
   Drag a tab along the tab bar. The other tabs slide out of the way as in Chrome, and the tab
   lands where it's dropped. **(C)**

9. **How will an architect detach a tab into a new window?**
   Right-click the tab and pick "Split to New Window", or drag the tab more than a few millimeters
   off the tab bar. The tab follows the pointer as in Chrome, and when dropped away from any tab
   bar it becomes a new secondary window there. **(C)**
   1. **What does the detached tab keep?**
      Its history, scope, pan and zoom. Its new window starts with copies of the View choices and
      per-box view actions of the window it left. **(C)**
   2. **What happens to the window it left?**
      It keeps its other tabs. If it was a secondary window's only tab, dragging it simply moves
      that window, as in Chrome. **(C)**
   3. **Can the primary window's last tab be detached?**
      No. The primary window always keeps at least one tab. Its last tab can't be dragged off or
      split to a new window. Its other tabs can. **(C)**

10. **How will an architect join a tab to another window?**
    Drag it over that window's tab bar and drop it. Dropped on the first half of a tab, it goes
    before that tab; on the second half, after it. The other tabs slide aside as in Chrome. **(C)**
    1. **What does the joined tab keep?**
       Its history, scope, pan and zoom. It takes on the receiving window's View choices and
       per-box view actions, because those belong to the window. **(C)**
    2. **What happens to the window it left?**
       A secondary window with no tabs left closes. The primary window's last tab can't be joined
       anywhere (9.3). **(C)**

11. **How will each window keep its own View choices and per-box view actions?**
    Every View choice and per-box view action is kept per window and applies to all of that
    window's tabs. Changing one in one window doesn't touch the others. Today there's only one
    window. **(B)**
    1. **How will Group Code by Folder behave?**
       Like every other View choice: a temporary toggle kept per window, copied into a new window
       from the window it was split from, never saved with the system, and never counted as
       unsaved work. Today it's one shared setting of the system, saved with it, and switching it
       is an unsaved change to the actual state. **(B)**
       1. **What grouping will the first window start with when a system is opened?**
          Its build units' language's natural grouping. If the system's build units use languages
          with different natural groupings, it starts grouped by namespace. Today that's C# only,
          so by namespace. **(B)**
       2. **How will a language's natural grouping be known?**
          Each language the product reads code in has one: by namespace for C#. **(C)**
       3. **What happens to the grouping already saved in existing systems?**
          Assumed: it's no longer read or written. A system saved with "by folder" opens with the
          starting grouping from 11.1.1. **(B)**
    2. **How will the plan changes panel's state behave?**
       Its hidden, collapsed and width state is kept per window, like other view state. A new
       window copies it from the window it came from. **(C)**

12. **How will each tab keep its own back/forward history?**
    Back, Forward, the back list and Alt+Left / Alt+Right work on the active tab's history only,
    and always stay in that tab. Today there's one history for the whole window. **(B)**

13. **How will an architect see that the system has unsaved changes?**
    Every window's title shows the same `*` mark whenever the system has unsaved work, no matter
    which window made the change. Today that's only the one window. **(B)**

14. **How will an architect change and save the system from a secondary window?**
    The same way as in the primary window, except through the File and Edit menus: editing on the
    map, comments, palette drafts, Revert Change, and shortcuts like Ctrl+S and Ctrl+R all work.
    **(C)**
    1. **How will a change made in one window show in the others?**
       Right away. Every window shows the same open system and the same unsaved work. **(C)**
    2. **How will opening or closing a plan affect the windows?**
       All windows switch together. One plan is open for the whole system, and every window shows
       it (or the actual state when none is open). **(B)**
    3. **Which window confirms a change with a toast?**
       The window the change was made in. The "reloaded" toast, for another app's save, shows in
       the active window. Today there's only one window to show them in. **(B)**
    4. **How will Cut and Paste work across windows?**
       There's one cut item for the whole app, like a clipboard. It's drawn faded in every window,
       and Paste moves it from any window. Cutting another item, Esc in any window, or closing the
       plan clears it everywhere. Today the one window keeps it. **(B)**

15. **How will an architect hide the plan changes panel?**
    It collapses to a thin strip along the map's edge. Clicking the strip brings the panel back.
    This is separate from collapsing the change list or comments list inside the panel, which
    still works as today. Today the panel can be resized but not hidden while a plan is open.
    **(C)**

16. **How will the menus change?**
    1. **Edit System**: moves from a button above the map into the Edit menu. **(B)**
    2. **Refresh All Code**: its button above the map goes away. The Edit menu item stays. **(B)**
    3. **Plan**: the Plan submenu (New, Open, Close, Edit, Delete Plan) moves from the Edit menu
       to the File menu. **(B)**
    4. **Add New Window**: a new View menu item, Ctrl+Shift+N (see 4). **(C)**
    5. **Secondary windows**: have no File or Edit menu. **(C)**

17. **How will Find work with several tabs and windows?**
    Find opens from a window and searches from that window's active tab's level, as today.
    Opening a result in place uses the active tab. The gestures in 1.2 and 2 open it in a new tab
    or window. **(B)**

18. **What will happen to the windows when the system is closed, another system is opened, or a
    new system is started?**
    After the usual unsaved-work prompt, every secondary window closes. The primary window is left
    with one World tab of the newly opened system (or of the new system). **(C)**

19. **What will happen to a tab whose node no longer exists (removed, gone after a refresh, or gone
    because a plan was closed or its changes were discarded)?**
    It moves to the nearest level above it that still exists and is renamed to match. Its history
    is kept. **(C)**

20. **Will the open tabs and windows be remembered the next time the system is opened?**
    No. A system always opens with one window and one World tab. **(A)**

21. **How will the command-line app handle code grouping, now that there's no saved setting?**
    Its `code grouping` command, which sets and saves the grouping, goes away, and the system's
    details no longer report a grouping. Commands that show code take an optional grouping choice
    instead, defaulting to the language's natural grouping. **(B)**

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
| Code grouping (by namespace or by folder) | documented as a rule of [System](../../docs/domain/map/system.md) and in [Namespace](../../docs/domain/map/code/namespace.md) / [Code Folder](../../docs/domain/map/code/code-folder.md); **redefined**: no longer a saved setting of the system, now a View choice of each map window, starting from the language's natural grouping |
| Language Adapter | documented ([Language Adapter](../../docs/domain/adapters/language-adapter.md)); **redefined**: each language now has a natural grouping |
| Command-line app | mentioned throughout the domain docs; loses its grouping command and gains a grouping choice on commands that show code |
| **Map Tab** | **new** |
| **Map Window** (primary, secondary) | **new** |
| Scope, breadcrumbs, back/forward history, View choices, per-box view actions, pan and zoom, selection, Find, plan changes panel, unsaved work | already in the product and only mentioned in passing in the domain docs; this request uses them without making them separate concepts |

**Behavior**

- **Open a node in a new tab** (1, 3)
  - Relationships: an architect opens a *node* from a *map window* into a new *map tab* of that
    window, placed right after the current tab. The tab is *scoped into* the node and *copies the
    history of* the tab it came from.
  - Policies: if the node is already open in a tab of the same window, switch to that tab instead
    (except for breadcrumbs, back/forward, and Ctrl+T or the "new tab" button with nothing
    selected). Tabs in other windows are ignored. With nothing, or several things, selected, the
    new tab uses the current scope. Middle-click opens it in the background; every other way
    brings it to the front. Breadcrumbs open in a new tab only through their context menu.
  - Events: when the tab opens on the same scope as its origin tab, it starts with that tab's pan
    and zoom.
- **Open a node in a new window** (2, 4)
  - Relationships: an architect *splits* a node from a *map window* into a new secondary *map
    window* with one tab. The window *copies the View choices and per-box view actions of* the
    window it came from.
  - Policies: open tabs in other windows are ignored. A new window is never primary. With nothing,
    or several things, selected, it opens on the current scope.
  - Events: when the window opens on the same scope, it starts with the same pan and zoom.
- **Name tabs** (1.7, 1.8)
  - Policies: a tab is named after its node, name only. The world view's tab is "World". A tab
    never shows an unsaved mark; only window titles do.
- **Close tabs and windows** (6, 7)
  - Relationships: closing removes a *map tab* from its *map window*. Closing the primary *map
    window* closes the app.
  - Policies: closing a tab or a secondary window never asks about unsaved work, because the work
    belongs to the *system*. Closing a secondary window, by any means, closes only that window: the
    *system* stays open and the app keeps running. Closing the primary window closes every window,
    after asking about unsaved work first, as today. Ctrl+Shift+W closes the current window.
  - Events: when a secondary window's last tab closes, the window closes. When the primary
    window's last tab closes, the app exits.
- **Switch, reorder, detach and join tabs** (5, 8, 9, 10)
  - Relationships: a *map window* *holds* an ordered list of *map tabs*, one of them active. A
    tab *moves* between windows.
  - Policies: a drop on the first half of a tab goes before it, on the second half after it. A
    drag becomes a detach only after it leaves the tab bar by a few millimeters. A moved tab keeps
    its history, scope, pan and zoom, and takes on the receiving window's view choices. A secondary
    window with no tabs left closes. The primary window always keeps at least one tab: its last
    tab can't be detached or joined elsewhere.
  - Events: when the drag leaves the tab bar, the tab comes off. When it's dropped away from any
    tab bar, a new window is made there.
- **Keep view state per window and history per tab** (11, 12)
  - Relationships: a *map window* *has its own* View choices (code grouping included), per-box
    view actions and plan changes panel state. A *map tab* *has its own* history, scope, pan and
    zoom.
  - Policies: code grouping is never saved with the *system*, so switching it isn't unsaved work
    and doesn't change the *actual state*. The first window starts with the *language adapter*'s
    natural grouping, or by namespace when the system's languages differ.
- **Show unsaved work** (13)
  - Relationships: every *map window*'s title shows the *system*'s unsaved mark.
  - Policies: the window mark is system-wide, never per window.
  - Events: when any window makes a change, every window's title shows the mark at once.
- **Change and save from any window** (14)
  - Relationships: every *map window* shows the same open *system* and the same open *plan*.
  - Policies: only the primary window has the File and Edit menus. Every other way to change or
    save works in every window.
  - Policies: a change's toast shows in the window it was made in; the "reloaded" toast shows in
    the active window. One cut item is shared by every window.
  - Events: when a plan is opened or closed, every window switches with it. When an item is cut,
    or the cut is cleared, every window shows it.
- **Hide the plan changes panel** (15)
  - Policies: an architect may collapse it to an edge strip while a plan is open, per window.
  - Events: when the strip is clicked, the panel comes back.
- **Open another system** (18)
  - Events: when the system is closed, another one is opened, or a new one is started, every
    secondary window closes and the primary window resets to one World tab.
  - Policies: tabs and windows are never remembered between openings (20).
- **Lose a tab's node** (19)
  - Events: when a tab's node stops existing, the tab moves to the nearest level above it that
    still exists.
- **Menu moves** (16)
  - Policies: Edit System is in the Edit menu, Refresh All Code only in the Edit menu, Plan in the
    File menu, and Add New Window in the View menu.
- **Group code from the command line** (21)
  - Policies: the command-line app never saves a grouping. Commands that show code use the
    language's natural grouping unless told otherwise.

## Domain changes

- **Adds: Map Tab** (from breakdown questions 1, 3, 5, 6, 8, 9, 10, 12, 19)
  - Area: `Workspace`
  - Definition: one view of the open system inside a map window, scoped into a single node (or the
    world view, named "World") and named after it, with its own back/forward history, pan and zoom,
    which an architect opens, switches to, reorders, closes, and moves between windows.
  - Invocation: `/mich-docs-init-domain-concept "Map Tab" Workspace`
- **Adds: Map Window** (from breakdown questions 2, 4, 7, 9, 10, 11, 13, 14, 16.5, 18)
  - Area: `Workspace`
  - Definition: a desktop app window onto the open system that holds an ordered row of map tabs
    and its own View choices, per-box view actions and plan changes panel state, either the primary
    window (the one with the File and Edit menus, whose closing exits the app) or a secondary window
    split off from another.
  - Invocation: `/mich-docs-init-domain-concept "Map Window" Workspace`
- **Redefines: System** (from breakdown question 11.1)
  - File: `map/system.md`
  - **Concept doc**, **Rules** section: remove "A system remembers whether its build units' code
    is grouped by namespace (the default) or by folder; the choice is saved with it." Code grouping
    is no longer part of a system.
  - **Related concept docs**, `README.md`, `ontology.ttl`: no change. The grouping isn't a related
    concept or a relationship there.
- **Redefines: Namespace** (from breakdown question 11.1)
  - File: `map/code/namespace.md`
  - **Concept doc**, opening paragraph: change "shown when the map is grouped by namespace, the
    default," to "shown when a map window is grouped by namespace, the natural grouping for C#,".
  - **Concept doc**, **Rules** section: change "Namespaces are shown only when the system's code is
    grouped by namespace." to "Namespaces are shown only in a map window grouped by namespace. Each
    window has its own grouping, which is never saved." Keep "Switching grouping changes only how
    the code is shown, not what's in the build unit."
- **Redefines: Code Folder** (from breakdown question 11.1)
  - File: `map/code/code-folder.md`
  - **Concept doc**, **Rules** section: change "Code folders are shown only when the system's code
    is grouped by folder." to "Code folders are shown only in a map window grouped by folder (View
    → Group Code by Folder, a toggle each window keeps for itself and never saves)."
- **Redefines: Code File** (from breakdown question 11.1)
  - File: `map/code/code-file.md`
  - **Concept doc**, **Rules** section: change "Code files are shown only when the system's code is
    grouped by folder." to "Code files are shown only in a map window grouped by folder."
- **Redefines: Plan** (from breakdown questions 11.1 and 14.2)
  - File: `planning/plan.md`
  - **Concept doc**, **Rules** section: in "Generating code, Refresh All, the code grouping and the
    code location always change the actual state", drop "the code grouping". It no longer changes
    the system at all.
  - **Concept doc**, **Rules** section, add: "In the desktop app, one plan at a time is open for the
    whole system: every map window shows it, and opening or closing a plan switches every window."
- **Redefines: Language Adapter** (from breakdown questions 11.1.1, 11.1.2 and 21)
  - File: `adapters/language-adapter.md`
  - **Concept doc**, opening paragraph: change "its namespaces or code folders (depending on the
    system's grouping)" to "its namespaces and code folders (each map window shows one grouping or
    the other)".
  - **Concept doc**, **Rules** section, add: "Each language has a natural grouping, by namespace for
    C#. A map window starts grouped that way when every build unit's language agrees, and by
    namespace otherwise. The command-line app shows code that way unless a command asks for the
    other."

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
   - **Answer:** Keep Ctrl+N as New System. New window is **Ctrl+Shift+N** (first agreed as Ctrl+W,
     then moved so Ctrl+W can close the current tab).
2. (2.1) On the map, a plain click selects and a double-click opens. Is "open in new window"
   **Ctrl+Shift+click** (a single click) or **Ctrl+Shift+double-click**, to match Ctrl+double-click
   for a new tab? In the lists, where a single click already opens, is Ctrl+Shift+click right?
   - **Answer:** Match each place: Ctrl+Shift plus whatever click already opens in that spot
     (double-click on the map and in Find, a single click in the change and comments lists).
3. (1.1.1, 2.3) When **several boxes are selected**, should Ctrl+T open one tab per selected node,
   and Ctrl+N one window per node (or one window with a tab per node)? Or only the last-clicked
   node?
   - **Answer:** Treat it as having no selection: the new tab or window opens on the current scope.
4. (1.4, 3) Where does a **new tab go**: right after the current tab or at the end of the tab bar?
   Does it become the active tab right away?
   - **Answer:** Chrome style. Right after the current tab. Middle-click opens it in the
     background; Ctrl plus the opening click, the context menu item, Ctrl+T and the "new tab"
     button bring it to the front.
5. (1.6.1) Should **back/forward** (and the back list) always stay in the current tab, like
   breadcrumbs, even when the place it goes to is open in another tab of the window?
   - **Answer:** Yes, it always stays in the current tab.
6. (1.7) What is the **world view's tab** called: "World", the system's name, or something else?
   - **Answer:** "World".
7. (1.8) When does a **tab** show the unsaved mark: when its own node has unsaved changes, when
   anything inside its node does, or something else?
   - **Answer:** When its node or anything inside it has unsaved changes. The World tab shows it
     whenever the system has any.
8. (6, 7) How are **tabs and windows closed**? What happens when a window's last tab is closed?
   Does closing the **primary window** close every secondary window and exit?
   - **Answer:** Tabs close with a × button on each tab, middle-click on the tab, Ctrl+W, Ctrl+F4,
     and "Close Tab" / "Close Other Tabs" in the tab's context menu. Closing a secondary window's
     last tab closes that window. Closing the primary window, or its last tab, exits the app and
     closes every window, asking about unsaved work first.
9. (9.3, 10.2) Can the **primary window's last tab** be dragged out or joined to another window?
   - **Answer:** No. The primary window always keeps at least one tab.
10. (14.2) When a **plan is opened or closed** from the primary window's File menu, do all windows
    switch to that plan together?
    - **Answer:** Yes, all windows together.
11. (11.2, 15) How is the **plan changes panel hidden and shown again**? Is its state kept per
    window?
    - **Answer:** It collapses to a thin strip at the map's edge that you click to bring it back.
      Its state is kept per window.
12. (18) What happens to **secondary windows** when the system is closed, another system is opened,
    or a new system is started?
    - **Answer:** After the unsaved-work prompt, every secondary window closes. The primary window
      keeps one World tab of the newly opened system.
13. (19) What does a **tab whose node no longer exists** show?
    - **Answer:** The nearest level above it that still exists, renamed to match, with its history
      kept.
14. (20) Should the open **tabs and windows be remembered** the next time the system is opened?
    - **Answer:** No. A system always opens with one window and one World tab.
15. (11.1.1) Now that code grouping isn't saved, what does the **first window start with** when a
    system opens?
    - **Answer:** One toggle per window, starting from the language's natural grouping (for
      example, folders for a language without namespaces). With mixed languages, it starts at
      namespace.
16. (21) What should the **command-line app** do with its grouping command and field?
    - **Answer:** Remove the `code grouping` command and the grouping field. Commands that show code
      take an optional grouping choice, defaulting to the language's natural grouping.
17. (7.2) Only the primary window has the File and Edit menus. If the **primary window is closed**
    (X button or Ctrl+Shift+W) while other windows are still open, what happens?
    - **Answer:** All windows close with it.
18. (14.1) Every change is confirmed with a **toast**, and another app's save shows a "reloaded"
    toast. With several windows open, which window shows them: the window the change was made in
    (and the reload toast in the active window), only the active window, or every window?
    - **Answer:** The window the change was made in. The "reloaded" toast shows in the active
      window.
19. (14) **Cut** marks a code item to move, and **Paste** moves it into the selected box. Can an
    item cut in one window be pasted in another window, or does each window keep its own cut item?
    - **Answer:** It works across windows. There's one cut item for the whole app, like a
      clipboard: it shows faded in every window and can be pasted in any of them.
20. (1.8) Should a **tab show the unsaved mark** when its own node has unsaved changes, as the
    request's UI design says? (Raised by `/mich-architect`: Core knows only whether the system
    has unsaved work, not where.)
    - **Answer:** No. Don't show unsaved changes per tab. Only the system-wide mark in the window
      titles shows unsaved work.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:**

- C1: open question 20 (no per-tab unsaved mark) was answered while designing and folded into
  1.8 and the "Name tabs" behavior.
- C1: open questions 18 (toasts) and 19 (cut and paste), raised by `/mich-architect`, were
  answered and folded into 14.3, 14.4 and the "Change and save from any window" behavior.
- C1: Ctrl+Shift+W (close window) and "a secondary window's X closes only that window" were folded
  into 7 as 7.1 and 7.2. Open question 17 (what closing the primary window does to the others)
  was raised and answered.

- C1: added open questions for things the request didn't cover but the breakdown raised (closing
  tabs and windows, switching systems, tabs whose node goes away, remembering tabs), all now
  answered.
- C3: kept scope, history, View choices and the plan changes panel out of **Domain changes**. They
  already exist in the product; only Map Tab and Map Window are new. Added the redefinitions of
  System, Namespace, Code Folder, Code File, Plan and Language Adapter once code grouping stopped
  being a saved system setting, and Plan's one-plan-for-all-windows rule from open question 10.
- C5: the command-line `code grouping` command is named as users type it, which is the product's
  own wording, not a code reference.
