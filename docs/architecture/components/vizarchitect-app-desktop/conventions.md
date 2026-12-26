# Architecture Conventions

## Terminology

Full details: [Domain Logic, Business Logic, Presentation/API Logic, Data Access Logic](https://micollabhub.atlassian.net/wiki/spaces/MiCH/pages/6222053381/Domain+Logic+Business+Logic+Presentation+API+Logic+Data+Access+Logic)

### Domain Logic (and Domain Model)

Logic and models that give the application knowledge of the real world — the "problem space" the application exists in and is solving. Mostly models, plus methods that compute properties on those models. It does not solve business problems itself; it just lets application/business logic understand the real world it's operating in.

Key characteristic: domain logic has no dependencies on other code. A C# assembly containing only domain logic wouldn't depend on any other library. Adding a dependency on something like data access is a red flag that business/application logic has leaked in.

### Application/Business Logic

The logic that determines how the application solves a real-world problem. It uses the domain layer's models and knowledge to carry out workflows, use cases, and operations — user input validation, saving objects via a persistence layer, returning data to the UI/API layer, managing application events.

This layer does state management (e.g. via repositories) but has no idea *how* that state is actually managed, only *that* it is managed and what can be done with it.

Rule of thumb: domain logic defines *what* can be acted upon (entities/concepts available to the app); business logic defines *how* a problem gets solved using those entities/concepts.

**Overlap with Domain Logic**: as systems grow, the line between domain and business logic isn't always sharp — e.g. a method that maintains state between two properties on a domain model could be argued as either (it models real-world behavior a product owner dictates, but it also satisfies a specific business/UAT requirement). There's no formulaic answer; judge these case by case.

### Data Access Logic

Logic concerned with taking data from the application and storing it somewhere — a database, an API, a cache, or another store. Its purpose is to keep the *implementation* of where/how data is stored out of the application; the app just specifies *what* to store.

A common mistake is merging data access with business logic — e.g. business logic calling directly into an ORM/`DbContext`. Instead, wrap the `DbContext` (or equivalent) in a dedicated data-access class, called through an interface so it stays mockable. (This is the Repository pattern referenced in Horizontal Architecture below.)

### Presentation/API/UI Logic

Logic that faces the user or an outside system — the interface the outside world uses to work with the application. It should contain no business logic; it should only orchestrate calls into application/business logic to get work done. Focused on interpreting user input and displaying/returning results.

In an API, this is framework code: Controllers, Views, HTML, etc.

## Interface Design

The interface for the VizArchitect.App.Desktop is designed with the following approach:

The app has no API. Its only interface is the screen a single local user works with, plus the
files it reads and writes through `VizArchitect.Core`.

### The screen

- **One or more windows; the primary one has File and Edit.** Every window is a `MainWindow`. The
  primary (the first) holds the File menu (New system, Open…,
  Save, Save As… (Cmd+Alt+S, only while a plan is open: writes all unsaved work, with the open plan
  to a picked `.vap`; the old file stays), the Plan submenu, Exit), the Edit menu (Edit System, Edit System Code Location, Refresh All Code, Code Editor… (pick the
  editor Open in Editor uses on this machine; works with no system open and while read-only)), the View menu (Fit to
  View, Reset Layout, the checkable Group Code by Folder (screen state, kept per window, never saved; starts at the
  system's starting grouping; it and every other check item, Line
  Labels' too, keep the menu open when clicked, so several can be changed in a row), Architectural Shape View
  (kept per window, copied on split, otherwise on, never saved), Show External Packages, Show Platform
  Libraries and Show Other Build Units (on a build unit's code levels only), the Diffs submenu (shown only while a plan is open): Show Only Diffs (hides, on every level, every box that isn't changed by the plan, joined to a changed box by a line the plan adds, removes or changes, or holding one (in a method flow, every step that isn't changed or holding a changed step); follows plan edits right away; turning it off undoes only its own hiding; turned off when the plan closes, kept when another opens; screen state, never saved), Primarily Nodes (while on, Show Only Diffs also hides an unchanged box that is the target of a changed line from a changed box, with that line; an unchanged source of a changed line into a changed box still shows; starts off, kept across plans, copied to new windows, never saved) and Show Removed (starts on; while off, every level hides every box the plan removes, with everything inside it, and every line whose links are all removed, with or without Show Only Diffs; with Show Only Diffs on, an unchanged box joined to a changed one only by removed lines goes too; kept across plans, copied to new windows, never saved) and Expand Diffs (a one-time action, greyed out except on a component's level and a build unit's code levels: opens every shown diff box with at least one shown box inside it, at every depth down to members, as if opened by hand; never closes a box or brings a hidden one back; then fits the level in view), the Line Labels submenu (Hide All and Show All, then a checkable entry per integration pattern), the Layout submenu (Top to Bottom, the default: groups of boxes go down the map, each in rows, with the boxes looked at at the top; or Left to Right: groups go across the map, each in columns, with the boxes looked at on the left; switching asks first, since every level is laid out again; screen state, never saved), Hide All Connections (Ctrl+': takes every line off the level shown, kept per level while the system is open and never saved) and Show All Connections, Find… (Ctrl+F: finds any component, build unit or code by part of its name, best match first (how much of the name the search covers), and among equal matches this level's items first, then the ones inside it, then, with Search Entire System checked, the rest; picking one opens its level, selects it and centers the view on it), and Show
  Hidden…, Show All Hidden, and Add New Window (Ctrl+Shift+N)) and, once
  a system is open, the map of that system. Secondary windows have only the View menu, but every
  File and Edit shortcut works in them. One system is open at a time, shown in every window.
- **Tabs.** Under the menus, each window has a tab bar like a web browser's (`MapTabBar`): each tab
  shows one level and is named after it (World, the node's name, a flow's member). Opening:
  middle-click (a tab behind), Ctrl plus the opening click, Open in New Tab, or Ctrl+T on one
  selected box (a tab in front, right after the active one); Ctrl+T or + with nothing (or several)
  selected opens the current place again. A node already open in a tab of the window switches to
  that tab (not for breadcrumbs or Back and Forward). Ctrl+Shift plus the opening click, Split to
  New Window or Ctrl+Shift+N opens a new window instead. Closing: ×, middle-click, Ctrl+W, Ctrl+F4,
  Close Tab, Close Other Tabs; the next tab to the right becomes active. Dragging a tab along the
  bar reorders it, the other tabs sliding aside; dragging it about 5 mm off the bar detaches it into
  a new window that follows the pointer; dropping it on another window's bar joins that window. The
  primary window keeps at least one tab. Tabs and windows are never saved.
- **Each window has its own view; each tab its own history.** View choices, hidden, expanded and
  collapsed boxes, hidden connections, box positions and the plan changes panel belong to the
  window (`SystemMapViewModel`, its level objects and its canvas). A new window copies them from the
  window it came from (`MapViewState`, and `MapCanvas.CopyLayoutFrom` for box positions). History,
  selection, zoom and pan belong to the tab (`MapTabViewModel` and its `NavigationHistory`). A tab
  moved to another window takes that window's view.
- **Closing.** A secondary window's close (its X, Ctrl+Shift+W, or closing its last tab) closes
  only it, never asking. The primary's close asks about unsaved work, then closes every window and
  exits (`ShutdownMode.OnMainWindowClose`). Opening another system, or a new one, first closes
  every secondary window; the primary then shows the new map in one tab.
- **The map is driven by the mouse and keyboard.** Drag empty space to pan, scroll to zoom around
  the pointer, drag a box to move it (a box inside an expanded box moves within that box, which
  grows to fit it; it keeps its spot inside the box when the box moves, or is collapsed and
  expanded again). Zoom, pan and box positions are screen state only, except a region's position,
  rotation and size, which are saved with the system for each level (changing them is unsaved work and
  needs the edit lock). The rest are never
  saved, kept per level while the system stays open, reset when another system opens. Boxes are
  laid out with their links, each link's source above its target. View → Fit to View zooms and
  pans so every box on the level shown is in view; View → Reset Layout lays them all out again,
  then fits them, after asking first, since boxes the user moved move back; it also resets the
  level's regions, which is unsaved work, and while read only it leaves them. Fit to View is never
  unsaved work. View model commands ask the level
  (`MapLevelViewModel.ViewRequested`), and the map, which owns the positions and the view, does it.
- **The map has levels.** The world level shows the open system and the external systems it talks
  to; double-clicking the open system's box, or picking Open in its menu, shows the System level,
  which shows components. External systems can't be opened. Double-clicking a component, or
  picking Open in its menu, drills down to its level, which shows its build units. Opening a
  system starts on the System level. Breadcrumbs above the map, starting with World, show where
  you are; clicking one goes back up. Back and Forward, left of the breadcrumbs, move through the
  levels visited, as in a web browser. Back's drop-down lists the earlier places, newest first.
  Alt+Left, Alt+Right and the mouse's back and forward buttons do the same. Every change of level
  is a place, except moves made by Back and Forward. Going back brings back what was selected and
  the zoom and scroll of that visit. The history lasts while the system is open. A place whose
  level the map has already closed is refused; any other place that no longer exists shows for a
  moment, then the map comes back, says so, and drops it. Going down starts at the starting
  view; going back up shows the level as you left it. A level with nothing on it shows a hint
  saying how to add something. Double-clicking a build unit, or picking Open in its menu, drills
  into its code: its top namespaces or folders, depending on the grouping. Any box with contents
  (build unit, external package, namespace, folder, file, type) opens the same way. A method,
  property with code or operator whose build unit has been refreshed since flows were added opens
  its method flow: the member at the top, its steps fanning out in code order (decisions, loops,
  try blocks and exits as their own shapes, used members inside a frame for their type labeled
  "Build unit › Namespace.Type"), each used member's own flow below it, and a dashed arrow back to
  a member already above it on the path. A member or class box of an outside package is gray,
  as on code levels. Dragging a node takes every node below it along, keeping their spots
  relative to it; dragging a class box takes its members and the nodes below them. Selecting any
  node highlights every drawn copy of it.
  It starts with only the member's own steps open: each member it uses starts collapsed, and opens
  like a box. Branches collapse like boxes, and what's open is kept while the system is open.
  Double-clicking a class box of the system's own code goes to its type's level; an external one
  says why it can't. The breadcrumbs end with the member.
  An opened region is a level too. Turning the view off moves its tab to the System level.
  Opening a box of another build unit goes to that build unit's levels. The breadcrumbs grow with
  each step: World › system › component › build unit › namespace › type. A box with contents can
  also be expanded in place (Expand in its menu, its +/− toggle, or Ctrl+E), showing its contents
  inside it; several can be, and inside each other. Expanded boxes are screen state.
  On a code level or a component's level, an expanded box whose only shown box is itself
  expanded, with something shown inside, folds into it: the two (and any more down the run) are drawn as one box whose header
  lists each level on its own line, indented one step per level, with the last level's contents
  inside. Hidden boxes don't count. A box a drawn line starts or ends at never folds, and package
  groups don't. A build unit's label line is taller: its status sits under its name, and it shows
  its link icons on hover; code boxes' lines show none. Each label line takes clicks, right-clicks, double-clicks, toggles, palette drops,
  Find and the selection box as its level's own box; dragging one moves the whole box. Folds are
  worked out again each time the level is laid out, and never saved.
- **Regions.** Drawn with a dashed border, a lighter fill and a darker border of the region's color. A
  placed node is drawn in its region instead of its parent box. A region is dragged to move it, by its
  edges or corners to resize it, and by its anchor to turn it. Core is asked once, on release. A hollow
  region and the one in its middle share an edge and move together. A sub-region is a slice of the
  region around it, or a segment of its band; it's dragged to reorder it and by its borders to resize
  it. A region that grows to fit its contents only grows on screen. A hidden onion layer leaves a gap;
  a hidden sub-region doesn't.
- **Boxes can be hidden to narrow the focus.** Hide in any box's menu, or Ctrl+H (Cmd+H), takes
  the box off its level, with the boxes inside it and every line to any of them. Hide Everything
  Else does the same to every box but the selected ones, the boxes holding them and the boxes
  inside them; the boxes it hides are in Hide's list like any other. View → Show
  Hidden… opens a dialog with a search box (matching any part of a box's name or kind label) over a
  multi-select list of the level's hidden boxes; picking boxes shows them right away. View → Show
  All Hidden shows every one. A box shown again goes back where it was, and the zoom and pan don't
  change. Hidden boxes are kept per level while the system is open, and never saved. Show Only
  Diffs hides boxes Core marks outside the plan's diffs, on top of Hide's list, except boxes the
  user brought back. With Primarily Nodes on, it hides the boxes Core marks outside the plan's
  primary diffs instead. With Show Removed off, a level also hides every removed box and wholly
  removed line, and Show Only Diffs uses Core's answer without removed boxes and lines. A removed
  box brought back stays shown, with its wholly removed lines, while Show Removed stays off;
  turning Show Removed on forgets which were brought back. Show Hidden… lists every kind; Show All
  Hidden shows every one, turns Show Only Diffs off and turns Show Removed on. A level whose boxes are all hidden by Show Only Diffs says "Nothing in this
  plan changes here." Show Connected Nodes in a box's menu (only when a box joined to it by a line
  is hidden by Hide, Show Only Diffs or Show Removed) brings back those boxes, one step out, with or without a plan open; while
  the level's connections are hidden it also brings back the lines between them. Boxes left off by
  a View toggle aren't counted.
- **Code items move with Cut and Paste, or by dropping a box onto another.** Under a plan, Cut (Ctrl+X / Cmd+X) marks a code box to
  move; it's drawn faded with a dashed outline, with the boxes inside it, on every level until it's
  pasted, another is cut, Esc is pressed or the plan closes, and nothing changes yet. Paste
  (Ctrl+V / Cmd+V) moves it into the selected box, opening that box so the item shows inside it, or
  the level's scope when nothing is selected,
  in any build unit or external package. Paste is grayed out in the menu where Core refuses the
  move, and Ctrl+V there shows Core's reason. Where the item may go is worked out in the background
  when it's cut (and again after each change), and Paste's check of the links and the move itself
  run in the background too; only the question runs on the UI thread. When the move would
  leave a saved package reference unused, it asks about each one whether to remove it; any Yes
  removes them all, since the move takes one choice. The cut item is screen state shared by every window
  (`SharedCodeCut`, made by the app session once per system shown). Dragging code items' boxes (one, or every selected one) onto another code
  box does the same move as Paste into that box for each, and opens the box; if Core refuses any,
  none moves; the box it would go into is outlined in blue while it's
  dragged over it; with no plan open, or dropped on empty space, a label
  line or its own parent, the drag only moves the box on screen. The loading bar shows at once
  while a move is checked, and again while it's made.
- **Build units move by dragging them onto a component, or with Move to Component….** On a
  component's level, dragging build units' boxes (one, or every selected one) out of their
  component's box and dropping them on the level's empty space moves them into the component being
  viewed; dropping them into another component's box moves them there. With or without a plan.
  While dragged, the component that would take them is outlined in blue (a frame inside the map's
  edge for the viewed component), or shown with the not-allowed look when Core would refuse; the
  verdicts are read once, aside, when the drag starts (`IOpenSystem.BuildUnitMoveTargetsFor`).
  Dropped anywhere else, the drag only moves boxes. Move to Component… (Ctrl+M) on one or more
  selected build units (on a component's level or a code level; lines in the selection are
  ignored) opens a dialog laid out like Find that lists only components (`FindRequest.Kinds`); its
  Move moves them. Build units already in the target are skipped; any other refusal moves none.
- **Plans have their own submenu, under File.** File → Plan → New Plan…, Open Plan…, Close Plan,
  Edit Plan…, Delete Plan…. The open plan's title shows in the window title and at the top of the change list.
  New Plan… can save the plan to a picked file (Save to…). Open Plan… lists the folder's plans, then
  this machine's recent plans with their paths, and Browse… opens any `.vap` against the open
  system. Opening a `.vap` with no system open asks which system to use: its own (with the path
  shown) or one picked.
- **While a plan is open, the window docks three more parts**: the palette above the map (every
  kind of item the level shown can hold, dragged onto the map), the change list on the left (a
  three-way choice beside its Collapse button picks Structured, Compact or Minimal: Structured is a
  tree that follows the map; Compact is that tree with each run of single entries below the
  components folded onto one line, showing the last entry and the path of the ones above it (`#`
  after a build unit or external package, `/` after a namespace, folder, file or package group, `.`
  between types and members), folding whether or not an entry is open, and never into an entry the
  plan changed itself; Minimal is a flat list, in tree order, of only the entries the plan changed
  itself, each with its path from below the system. The mode is kept per window, copied to a
  split-off window, and the last one picked is kept on this machine (`IMachineSettings`) for the
  next run and any other new window, Minimal until one is picked. Clicking an entry goes to it the
  way a Find result does; each entry has Revert Change;
  types start collapsed, and so do files with no type change inside them, while everything above
  starts open; what the user opens or closes is kept while the same plan stays open, never saved),
  and the details panel on the right (the fields of a palette draft or a selected planned code
  item or package). Under the change list, the comments list shows the open plan's threads,
  oldest first: up to three of the comment's boxes and lines ("+N more" after that), or "Inside X" /
  "World view" for an inside comment, the author, the reply count and who replied last; "No
  comments yet" with none. It has its own Collapse toggle, apart from the change list's; with the
  change list collapsed, it moves up under the plan's title. Clicking a row goes to the level the
  thread shows on (Core's `ListedThreadDto.ShowsIn`), brings back hidden target boxes, selects the
  targets drawn there, centers on them and opens that thread alone at its marker. The change list
  and details panel collapse. Dragging the change list's right
  edge resizes it (screen state, never saved). The panel with the change list and comments list
  hides to a thin strip at the map's edge (its hide button), and clicking the strip brings it back;
  hidden and width are kept per window. All three are hidden with no plan
  open. On a method flow, the palette offers member use, decision, loop, try block and exit;
  dropping one on a node puts it after that node (on the member at the top, first in its flow; on
  a branch's line, first in that branch). A member use opens a draft in the details panel to pick
  the member it uses; the others are added straight away. Dragging a step onto another node of the
  same member's flow moves it there when it's let go. The details panel edits a selected step's
  text (a decision's or loop's condition, an exit's keyword) and the member a member use uses.
- **Boxes and lines show plan changes.** Under a plan, new items are green, removed red, and
  modified, renamed or moved yellow, darker in scope and lighter outside it, instead of blue;
  external systems and packages keep their gray fill and take the color on their border. A
  flagged change shows a warning badge ("⚠ Plan") with its reason. Find results show the same color
  and label.
- **Plans can be commented on.** While a plan is open, every right-click menu has Comment: on a
  box, a line or the selection, it starts a thread on them; on empty space, a thread inside the
  level shown. Comment asks for the text in a small dialog (Markdown). Each item with threads gets
  a marker (a circle with a count) on its first drawn item (a box's top-right corner, or a line's
  label), threads on the same item sharing one; the level's inside threads share one marker in the
  map's top-right corner. Clicking a marker opens its threads beside it (a marker opened from the comments list shows only
  that thread; clicking a marker that's open, fully or partly, closes it): each note's author (an
  agent's marked as such), when it was written and edited, and its text as Markdown, with a reply
  box at the bottom, and Edit and Delete on the user's own notes (deleting a thread's first note
  asks first and deletes the whole thread). An open marker highlights the thread's other boxes.
  Notes save straight away, never as unsaved work, and work while read only. Notes the other app
  writes appear without a reload. Markers and threads show only while a plan is open.
- **Leaving a plan asks to save first.** Opening, starting or closing a plan, including opening
  one from the actual state, asks Save / Discard / Cancel when there's unsaved work (Save /
  Cancel for a system never saved). Delete Plan… deletes only the open plan, after asking, and
  saves straight away; its unsaved changes go with it.
- **Actions on what's under the pointer are in right-click menus.** Right-clicking empty space
  opens the menu for the level shown (World: Add external system; System: Add component; Component: Add build unit), and a new
  box goes where you right-clicked. Right-clicking an item selects it and opens its menu (open system:
  Open; external system: Edit, Rename, Remove; component: Open, Edit, Rename, Remove; build unit:
  Open, Edit, Rename, Edit Code, Generate Code / Refresh Code, Expand / Collapse, Move to
  Component…, Remove (Move to Component… and Remove also on another component's build unit shown
  on a component's level); code
  boxes: Open, Expand / Collapse; build units and the system's own code boxes (not packages,
  package groups, anything inside a package, component boxes or a method flow's boxes) also have
  Expand Diffs From Here right after Expand / Collapse (only while a plan is open: opens the diff
  boxes Expand Diffs would, limited to the box, what's inside it and boxes holding anything on a
  branch from it: links followed one way, down or up, any number of steps, through hidden and
  unchanged boxes, up to the last diff on the branch; a box that isn't a diff finds the diffs
  connected to it the same way; hidden boxes on those branches come back first (out of Hide's
  list, with their other contents hidden in their place, and out of Show Only Diffs and Show
  Removed; not out of Primarily Nodes or the View toggles); then fits the
  level) and Hide Everything Else right after Hide (and Show Connected Nodes) (hides every shown
  box but the selected ones, the boxes holding them and the boxes inside them); Open in Editor (Ctrl+G / Cmd+G) on build units whose code path is
  a file, code files, types and members of owned build units, shown before Hide; not on
  namespaces, folders, packages or components; every box also has Hide, then Show Connected Nodes (when a connected box is hidden; last on a method flow's nodes, which have no Hide), then Show Connections To This and Show
  Connections From This (enabled while the level's connections are hidden), before Remove where
  there is one; a
  hand-made or saved link: Remove; a line with a mismatch: Refresh; a line with rolled-up code
  links: Show Breakdown, which says in a message the saved link it shows, if any, and how many of
  its links follow each pattern, with the found patterns under each pattern they rolled up
  through; flow nodes: Expand / Collapse on a node with steps under it, Open in Editor, and under
  a plan Remove Step and Revert Change on steps). Code levels have no Add, Rename
  or Remove. Each later level follows the same pattern. Under a plan, every changed box or line
  has Revert Change (asking first when it would drop more than one change); code boxes have
  Remove, Cut and Paste, and types and members can be linked.
- **Items are linked by dragging or clicking from a hover icon.** Hovering a build unit, or a
  system in the world level, shows
  its source integration points' icons beside it, each named in a tooltip. Dragging from one, or
  clicking it and moving, draws an arrow. Build units under the pointer show a target look (a
  different color from the selection look) or a not-allowed look with Core's reason. Letting go,
  or clicking again, links them; doing it on empty space adds a build unit (or an external system) first. Escape, a
  right-click, or focus moving away cancels. Links are lines with arrowheads (open, or a hollow triangle,
  as UML draws it, for the patterns Core marks so: inherits and implements), labeled with their
  pattern's name (View → Line Labels hides one pattern's labels on every level, keeping the lines
  and any mismatch marker; screen state, never saved); right-clicking a line opens its menu
  (Remove). On code levels, links between two boxes that are their own nodes get one labeled line
  per pattern; links with an end inside a closed box roll up into one labeled line per pair of
  boxes and the pattern Core picks for them ("references" between code boxes, or a code box and a
  build unit or package; "package reference" between build units and packages), with a count. On a
  component's level, a saved link and the rolled-up "package reference" links between the same
  two build units share one line. Types and members show their
  points' icons on hover too, but code links come only from the code: they can't be drawn or
  removed by hand.
- **Outside boxes show where they are.** Below the system level, a box from outside the scope
  sits in its context: a node from elsewhere in the same build unit inside its namespaces or
  folders and its build unit, and every outside build unit inside its component's box. These
  context boxes start open and collapse like any box (the level sends Core its collapsed boxes as
  well as its expanded ones); Open on a component's box shows that component's level.
- **Boxes show who owns them.** Boxes in the scope looked at (the nodes inside a code level's
  scope, and every owned box on levels above it) are a slightly darker blue; boxes from elsewhere
  in the system (other build units, and nodes at the edge of a code level from elsewhere in the
  same build unit) are light blue; external systems and external packages are gray. An expanded box keeps its color in its header
  (kind label, name, base types), with a thin line under it, and has no fill below it, so the map shows through behind the
  boxes inside it; they keep their own colors. It leaves the same gap under its header as at its
  sides and bottom. In a folded box, each label line keeps its own level's color, plan look and
  marks; the outline takes the last level's. Selection and the linking looks change only the border. The lines going to and from the selected box (or a box inside it) are drawn in the selection color, a little thicker, on top of the others. The colors
  are drawn by the app and never saved.
- **Actions on the open system itself are Edit menu items** (Edit System, Edit System Code
  Location, Refresh All Code).
- **A level holds one `MapSelection`** of boxes and lines; nothing else stores what's selected.
  Click replaces it, CTRL+click toggles an item, CTRL+drag from empty space replaces it with every
  shown box fully inside the rectangle (never lines), and CTRL+SHIFT+drag adds them. Items stay
  selected while hidden; actions use only the shown ones.
- **Delete, Backspace and Remove remove the selection**, as the menu's Remove does. One item asks
  first as before (links never ask); several go without asking, through `IOpenSystem.RemoveItems`.
  Remove is offered only when every selected item can be removed. The open system's box can't be
  removed.
- **A menu with no items isn't opened** (`HasMenuItems`); one whose items are all disabled still
  is. With several items selected, the box menu lists only actions that apply to all of them
  (`SelectionMenuItems`), except Expand Diffs From Here and Hide Everything Else, which show when
  at least one shown selected box takes them and act on those.
- **Dragging moves every shown selected box.** Dropping only external packages onto a package
  group's box moves them into it (and opens it); dropping them outside their group takes them out.
  The drop target is worked out in `Map/PackageDrop`, unit tested.
- **Every change is confirmed with a toast**, in the window whose map made the change.
  `MainWindowViewModel` words each `Changed` summary
  with `ToastWording` (texts in `ToastText`) and shows it through `IToastService`, the toast port
  beside `IDialogService`; `AvaloniaToastService` stacks them and lets them fade. Each window has
  its own `AvaloniaToastService`. `FolderChanged` shows one reload toast, in the active window. View models never word or show toasts themselves. Errors still go to the
  error box.
- **Menu items have shortcuts** using the platform's command key (Ctrl on Windows and Linux,
  Cmd on macOS): New system (N), Open… (O), Save (S), Edit System Code Location (Shift+L), Refresh All Code (R), Fit to View (0), Reset Layout (L), New Tab (T), Close Tab (W, or Ctrl+F4), Add New Window
  (Shift+N), Close Window (Shift+W). Expand / Collapse is Ctrl+E (Cmd+E), Hide is Ctrl+H (Cmd+H), Open in Editor is Ctrl+G
  (Cmd+G) and Move to Component… is Ctrl+M (Cmd+M) on the map, shown in the box menu. Cut is Ctrl+X (Cmd+X), Paste is Ctrl+V (Cmd+V) and
  clearing the cut is Esc; they're bound on the map canvas itself, so they work only while the map
  has focus and text boxes keep their own. The menu shows them, and each runs
  through a window key binding bound to its menu item's command, so it's greyed out when the
  item is. A window without the File and Edit menus binds the same shortcuts to the session's
  commands.
- **Anything that needs input opens a modal dialog owned by the window it was opened from.** OK applies the
  change; if it breaks a domain rule, the dialog stays open and shows the reason under the fields,
  so the user can fix what they typed. Cancel changes nothing. Exception: the planning details
  panel takes input without a modal dialog, docked beside the map (decision D6 of
  [request 012](../../../../specs/012-plans-on-the-map/architecture/decisions/details-panel/question.md)).
  It shows Core's refusal under its fields, as a dialog does.
- **Dialogs that ask for the same fields share one window.** New system, Edit system, Add
  component and Edit component use the ID / name / description dialog. Rename component and Rename
  build unit use the ID / name dialog. Add and Edit build unit use the build unit dialog (ID, name,
  description, code path, and Edit's component picker, with or without a plan); Edit Code uses the code path dialog. Each has its own title and view
  model.
- **Only one app edits a system at a time.** While another app (the command-line app, or another
  desktop) holds the system's edit lock, the app is read only: every command that would change
  the system is off (Edit System, Edit System Code Location, Refresh All Code, every Add / Edit / Rename / Remove / Generate menu item, linking and
  Delete, the palette, Apply, Revert Change, and New, Edit and Delete Plan), and Open Plan, Close
  Plan, opening, expanding, hiding, Find, Open in Editor, Comment (and the comment threads) and the View menu stay on. A banner above the map
  names the app holding the lock and since when; for a command-line session it offers Take Over,
  which asks first. With nothing unsaved, the app reloads what other apps save, keeping the
  user's place.
- **Unsaved work is shown, not hidden.** The first unsaved change takes the edit lock, and Save
  or Discard lets go. Every window's title starts with `* ` while there's unsaved work,
  and Save is enabled only then. Leaving the open system (new, open, exit or closing the primary window)
  first asks Save / Discard / Cancel.
- **Errors the user can act on are shown in a message box**, with the message Core wrote for the
  user. A save that fails keeps the unsaved work.
- **The status bar shows facts about the open system**: when its code was last read, and the code
  location in use. A build unit's box shows when its code was last generated, or "Never
  generated", a "code not found" badge with the reason in its tooltip, and a "new" badge on build
  units added or generated along the way, until the system closes. While code is generating, the
  map shows a busy overlay and editing is disabled. Selecting a mismatched line shows a warning bar
  with the other build unit's last-generated time and a Refresh button. Selecting a rolled-up
  "package reference" line between two build units that no saved link joins shows the same bar,
  saying the code uses a build unit nothing references, without a Refresh button.

### Text the user sees

Every label, title and message the app itself shows is a `const` in a static text class in
`Views/`: `WindowText` for the main window and menus, `MapText` for the map and status bar,
`DialogText` for dialogs, `ToastText` for toasts. XAML reads them with `{x:Static}`. Messages about broken rules or
unreadable folders come from Core's exceptions and are shown as they are.

### Files

The app never reads or writes a file itself. The system folder and the machine settings file are
owned by `VizArchitect.Core` and reached through `VizArchitect.Core.Api`; see the
[VizArchitect.Core](../../modules/VizArchitect.Core.md) and
[VizArchitect.Core.Api](../../modules/VizArchitect.Core.Api.md) module docs.

## Organization

The VizArchitect.App.Desktop architecture is organized with the following approach:

### 1. Horizontal layers (MVVM)

#### Layers:
1. **Startup** (`Program.cs`, `App.axaml.cs`) — starts Avalonia, makes the dependency injection
   container for Core (`AddVizArchitectCore`) and the C# and TypeScript adapters
   (`AddCSharpCodeAdapter` and `AddTypeScriptCodeAdapter`, before `AddVizArchitectCore`), and
   builds every other real object the app uses.
   It's the only place that chooses an implementation (Core, through `AddVizArchitectCore`; the
   Avalonia dialog service). It depends on every other layer.
2. **Views** (`Views/`, plus `Map/` for custom drawing) — Avalonia windows, user controls and
   custom controls. A view binds to its view model and holds no product logic. Code-behind is
   limited to wiring the window: setting the data context, closing a dialog with its result, and
   handling window events that need the view model's answer. Views depend on view models.
3. **View models** (`ViewModels/`) — the screen's state and commands. They call
   `VizArchitect.Core` for every product rule and every file read or write, and ask the user
   things only through `IDialogService`. They never reference a window or control type.
4. **Dialog service** (`Dialogs/`) — the interface view models use to ask the user something in a
   separate window, and its real Avalonia implementation. The interface depends on nothing; the
   implementation depends on views.
5. **Core.Api** (`VizArchitect.Core.Api`, a separate module) — the interfaces and DTOs the app
   calls. Implemented by `VizArchitect.Core` (the domain and everything about saving and loading),
   which the app never calls directly except `AddVizArchitectCore` at startup.
   `VizArchitect.Domain.Common` holds the value types and errors both sides share. Core knows
   nothing about the app.
6. **Launching** (`Launching/`) — starts outside programs the app hands off to:
   `ICodeEditorLauncher` and `ProcessCodeEditorLauncher`, which opens a file at a line in the
   picked code editor (`KnownCodeEditors`) or the OS default app. The interface depends on
   Core.Api DTOs only; view models use it so they can be tested with a fake. `IRunningApp` and
   `PipeRunningApp`: a `.vap` launch hands its file to a running app over a per-user named pipe
   (`VizArchitect-<user>`); the running app guards unsaved work and opens it.
   `GitNoteAuthorFinder` (with `IGitConfig` and `ProcessGitConfig`) is the app's
   `INoteAuthorFinder`: it names a note's author by `git config user.email`, or the login name.

#### Thematic Rules:

- Product logic goes in `VizArchitect.Core`, behind `VizArchitect.Core.Api`. The app uses only
  Core.Api and Domain.Common; its direct uses of Core, `VizArchitect.CodePort.Net` and
  `VizArchitect.CodePort.TypeScript` are `AddVizArchitectCore`, `AddCSharpCodeAdapter` and
  `AddTypeScriptCodeAdapter` in startup. This
  is a convention checked in review: Core's types are public. A view model checks only what a
  screen needs to decide (for example, whether a choice in a dialog makes sense), and leaves domain
  rules to Core, which throws `DomainRuleException`.
- View models don't use Avalonia types. Anything that needs a real window goes behind
  `IDialogService`, so view models can be unit tested with `ScriptedDialogService`.
- View models change the open system only through `IOpenSystem`'s methods, and read it only
  through its DTOs (`Current`, `CodeLocations`). They never see a Core type.
- After a change, screens re-read what they show from `IOpenSystem.Current` when it raises
  `Changed`. A command doesn't patch its own screen state from the result of a change.
- Only Core and the language adapters it reads code with are in the dependency injection container. The app asks it for `ISystemSessions` and `IMachineSettings` at
  startup and passes it down through constructors; the app's own services, view models and windows
  are created with `new` in `App.CreateMainWindow`.
- The app's tests follow the same rule: they fake Core.Api (`FakeSystemSessions`,
  `FakeOpenSystem`) and don't reference Core.
- Files are grouped by technical kind, not by feature. A new screen adds its view to `Views/`, its
  view model to `ViewModels/`, and its text to the matching text class.

## Design Patterns

### Startup

- **Container for Core, hand-wired app.** `App.CreateMainWindow` calls
  `services.AddVizArchitectCore(options => ...)`, builds the provider, gets `ISystemSessions`,
  then builds the app's own objects with `new` and constructor arguments. Add Core collaborators in
  `AddVizArchitectCore`; add app collaborators here with `new`, never with a static instance or a
  service locator. It builds `AppSessionViewModel` (passing it factories for each later window's own
  `AvaloniaDialogService` and `AvaloniaToastService`) and the primary `MainWindow`. The primary
  `MainWindow` shows a `MainWindow` for each `WindowOpened`, and owns the `TabDragCoordinator`.

### Views

- **Window takes its view model in the constructor.** A window or dialog is created with its view
  model (`new <Name>Dialog(viewModel)`), sets `DataContext` itself, and uses compiled bindings
  with `x:DataType`. Runtime XAML loading isn't used.
- **Named controls are exposed as constants.** A control that tests need to find gets an
  `x:Name`, and the code-behind exposes that name as a `public const string <Control>Name`, so
  tests don't repeat the string.
- **Rule-checked dialog window.** A dialog whose OK applies something inherits
  `RuleCheckedDialog`, wires its OK and Cancel buttons to `OnOk` / `OnCancel`, and shows the view
  model's `ErrorMessage` under the fields.
- **Static text classes.** User-facing text is a documented `const` in `WindowText`, `MapText`,
  `DialogText` or `ToastText` (in `Text/`), never a literal in XAML or a view model. View models never reference
  `Views/`.
- **Custom-drawn controls for the map.** The map is drawn by one control that renders the current
  level's boxes itself through one zoom-and-pan transform, and turns pointer input into selection,
  panning, box dragging, zooming, double-click to open, and right-click menus. It also draws the
  level's lines and, while linking, the arrow and the target and not-allowed looks, and hands
  pointer input for linking to the level view model. It keeps a
  `LevelScreenState` (positions and view) per level object, held weakly so a closed system's
  levels go away. The math lives in plain classes in `Map/`, so it can be unit tested: `GroupLayout`
  works out automatic positions, group by group, `BoxPlacements` keeps each box's position, `MapViewport` keeps
  zoom and pan, `LinkGeometry` places icons, line ends, arrowheads and labels and hit-tests lines,
  and `LinkGesture` tells a drag from a click when linking, and a pan from an activation.
  `NestedBoxLayout` places an expanded box's children inside it, keeping each child's spot inside
  its box and laying out new children with `GroupLayout`. `BoxFolding` works out which expanded
  boxes fold into their only child, from the level's shown boxes and lines, each time the canvas
  lays out a level whose `MapLevelViewModel.FoldsBoxes` is true (code and component levels); `NestedBoxLayout`
  lays out each run (`FoldedChain`, with each level's line height: taller for a level with a
  status) as one box, giving the last level the whole box and each level
  above it its label line as its spot, so hit-testing finds a level by its line. View models don't
  know about folds. `FlowTreeLayout` lays out a method flow
  as a tree by its nodes' paths, with room for each class frame. The math for regions is plain classes too:
  `RegionGeometry`, `RegionOutline`, `RegionLayout`, `OnionLayout`, `RegionSlicer`, `RegionSpots`,
  `RegionHandles`, `RegionDrop` and `RegionTones`.
- **Tabs are custom-drawn too.** `MapTabBar` draws a window's tab bar and turns pointer input into
  activating, closing, reordering and dragging tabs off. `TabDragCoordinator`, one for the app,
  carries a tab dragged off one bar to a new window or onto another window's bar. The math lives in
  `Map/`: `TabStripLayout` (where tabs, close buttons and + go), `TabDropSpot` (where a dragged tab
  lands), `TabDetachRule` (when a drag comes off the bar) and `TabSlide` (eases tabs sliding aside,
  stepped by a 16 ms `DispatcherTimer`); see decision D3 of
  [request 024](../../../../specs/024-multiple-windows-tabs/architecture/decisions/tab-drag/question.md).

### View models

- **CommunityToolkit.Mvvm source generators.** A view model is a `partial` class deriving from
  `ObservableObject`. State is a private field with `[ObservableProperty]`; a command is a private
  method with `[RelayCommand]` (async for anything that awaits), with `CanExecute` where the
  button can be disabled. Use `[NotifyPropertyChangedFor]` and `[NotifyCanExecuteChangedFor]`
  for state that other properties or commands depend on.
- **Reload on `Changed`.** A view model that shows the open system subscribes to
  `IOpenSystem.Changed` and re-reads everything it shows from `Current`: it rebuilds its
  collections and raises `PropertyChanged` for computed text. Computed text such as `Title` or
  `StatusText` is a plain getter over `IOpenSystem`, not a stored field.
- **The change list lays itself out.** `PlanChangesViewModel` turns Core's change tree into lines
  with `PlanChangeLayout` (Structured, Compact or Minimal) and `PlanChangePath`, plain classes
  unit tested without Core; Core only marks which entries the plan changed itself
  (`PlanChangeDto.IsOwnChange`). See decision D1 of
  [request 029](../../../../specs/029-change-list-view-modes/architecture/decisions/layout-home/question.md).
  `ChangeListModeMemory`, one per app in `AppSessionViewModel`, loads the last picked mode at
  startup and writes each pick through `IMachineSettings` in the background.
- **Notes don't raise `Changed`.** A level re-reads its threads (`ThreadsOn`) on `NotesChanged`,
  after each reload and when a plan opens, through `MapActivity.RunAside`, which runs off the UI
  thread without making the map busy. The comments list (`PlanCommentsViewModel`) does the same
  with `ThreadList`: `PlanChangesViewModel.Reload` (plan open and every `Changed`) and
  `SystemMapViewModel` on `NotesChanged` both reload it. Comment commands don't check `CanEdit()`, since notes take no
  edit lock.
- **Slow reads in the background, through `MapActivity`.** A map action's slow part (a level's
  reload, working out call targets) runs through the shared `MapActivity`. While it runs, other
  map actions aren't accepted (pan and zoom still work), and after `MapActivity.BarDelay` the
  loading bar shows. A level builds its request on the UI thread, calls `IOpenSystem.CodeMapFor`,
  `MethodFlowFor`, `LinkTargetsFor`, `CodeMoveTargetsFor` or `CodeMoveCheckFor` through `MapActivity.RunInBackground` (which uses `IBackgroundRunner`,
  `Task.Run` in the app), and applies the result back on the UI thread, only if no newer reload
  started meanwhile. Commands check `IsBusy` in their `CanExecute`. Code generation keeps its own
  busy overlay (`IsGenerating`), which shows `GenerationProgressViewModel`: it keeps only the
  latest progress report from Core and posts at most one update at a time to the UI thread.
- **Every write runs in the background, through `MapActivity`.** Do as much work as possible off
  the UI thread, so the UI never blocks. A write to the open system is built on the UI thread from
  what the screen shows (copy the field values first), then run with
  `MapActivity.WriteInBackground`, which keeps the map busy and the loading bar on while it runs.
  Core runs writes one at a time and posts `Changed` back to the UI thread, so the screen updates
  there as before. Dialogs that write get the map's activity (`RuleCheckedDialogViewModel.Activity`)
  and their OK runs `Accept` through it; a refusal still shows in the dialog. Saving (Save and
  Save As) goes through it too, and shows the bar from the start with `MapActivity.ShowBar`. Other
  writes that return `Task` (plan files, notes, code location, generation) already run in the
  background in Core. The only writes left on the UI thread are closing the system as the window closes or
  another system opens.
- **Prefer the background for anything that grows with the system.** Not just Core reads: turning
  a result into boxes and lines, laying out nodes, and any other work whose cost grows with the
  number of nodes, boxes or lines should run off the UI thread too, inside the same
  `MapActivity` busy stretch, so the app never freezes and the loading bar can show. Do that work
  on plain data (DTOs, keys, sizes, `Rect`s), not on controls, and hand the finished result to the
  UI thread in one step. The UI thread only applies results and draws. Small, fixed-size work
  (one box, one menu) can stay on the UI thread. A UI thread blocked by work can't show the
  loading bar, since `MapActivity`'s delay finishes on the UI thread too.
- **Animations that must run during a freeze go through the compositor.** A style animation runs
  on the UI thread and stops while it's busy. The loading bar (`LoadingStrip`) is moved with a
  composition animation instead, which runs on the render thread.
- **One view model per map level.** A level derives from `MapLevelViewModel`: its boxes
  (`MapBoxViewModel`), selection, right-click menus as data (`MapMenuItemViewModel`, text from
  `MapText`), empty hint, depth, and its open and remove commands, plus its lines
  (`MapLineViewModel`), selected line and line menu, and, on levels that link items, its
  `LinkingViewModel`, which holds the verdicts `IOpenSystem.LinkTargetsFor` returned when linking
  started. The linking commands live in `MapLevelViewModel`; a level that links items overrides
  `LinkEndOf(box)` and `AddItemForLink()` (which adds an item on empty space and returns its
  `LinkEndRef`). Any `IOpenSystem.Changed` ends linking. Each level subscribes to
  `IOpenSystem.Changed`, but reloads only while it's shown (`IsShown`, set by
  `SystemMapViewModel`). A hidden level marks itself out of date, keeps the ID changes it missed,
  and reloads when it's shown again. Levels don't work out which boxes Show Only Diffs hides; Core
  marks them (`DiffMarks`, four answers for Primarily Nodes and Show Removed), and a level hides
  the boxes `DiffMarks.IsOutside(IsPrimarilyNodes, IsShowingRemoved)` names while `IsDiffsOnly`
  (all three set on every level by `SystemMapViewModel`), apart from its `shownByHand` set. While
  `!IsShowingRemoved`, it also hides boxes whose plan status is removed and lines Core marks
  `IsWhollyRemoved`, apart from its `shownRemovedByHand` set. Levels don't work out which boxes
  Expand Diffs opens either: they ask `CodeMapFor` with `OpenDiffs`, Core opens the diff boxes
  (tracing links for Expand Diffs From Here) and names them in `OpenedDiffs`, names the boxes on
  the call stack in `CallStack`, which the level brings back first (`HiddenCallStack`), and the
  level keeps
  those its hiding rules show with something shown inside, adding them to its expanded boxes
  (decision D1 of
  [request 026](../../../../specs/026-expand-diffs/architecture/decisions/opening-diffs/question.md)).
  `SystemMapViewModel` calls `Close()` on a level it drops,
  which stops it listening. `SystemMapViewModel`, one per window, holds what's on every level (status
  bar, breadcrumbs), the window's tabs (`MapTabsViewModel`) and the current `Level` (the active tab's), and keeps the world level, the System
  level, and one level object per component visited until the system closes. A new level is a new class.
  `CodeLevelViewModel`, one per code scope visited, shows a `CodeMapDto` from
  `IOpenSystem.CodeMapFor` and keeps its expanded boxes. `RegionLevelViewModel`, a `CodeLevelViewModel` for an opened region, shows
  what's in it. `MethodFlowLevelViewModel`, one per
  member visited, shows a `MethodFlowDto` from `IOpenSystem.MethodFlowFor` (each node a
  `MapBoxViewModel` with its `FlowNode`) and keeps its collapsed paths and the used members it has
  opened (Core starts used members closed); the highlighted copy key is the selected node's. A flow
  that can't show sets `GoneReason`, and the map decides what to say. It also does the flow's plan edits: `DropAt` for palette drops,
  `MoveStep`, Remove Step, and Revert Change through `PlanItemOf`. Levels don't work out
  roll-ups, which nodes show, copies, class boxes or arrows back; Core does. `NavigationHistory`,
  one per tab (`MapTabViewModel`), holds the places visited (`HistoryPlace`): the window's level
  object, its name, the selected box's key and its view (`MapViewSpot`). A tab moved to another
  window gets a copy of its history pointing at that window's own level objects
  (`SystemMapViewModel.TakeIn`). A level is named apart from its level object by a `MapPlace`;
  `SystemMapViewModel.LevelFor(place)` finds or makes the window's level object for a place. The map control notes each level's view on
  `MapLevelViewModel.NoteView` and restores a saved one on `MapViewRequest.RestoreView`.
- **Open with a way.** Every spot that opens a place (a box, a breadcrumb, a Find result, a change
  list entry, a comment row) hands the place and an `OpenWay` (in place, new tab behind, new tab in
  front, new window) to the window's `MapNavigator`. The canvas works out the way from the click
  with `Map/OpenGesture`, and lists use `Views/OpenWayClicks`; see decision D2 of
  [request 024](../../../../specs/024-multiple-windows-tabs/architecture/decisions/open-way/question.md).
- **Shared fields are their own view model.** A field with behavior used by several dialogs (the
  code path with its Browse buttons, `CodePathFieldViewModel`) is a small view model the dialogs
  hold, shown by a matching user control in `Views/` (`CodePathField`). A region's color (`RegionColorFieldViewModel`, `RegionColorField`) is another.
- **Ask what a region change drops, then confirm.** What a drop or move would drop is asked of Core
  first, then confirmed (`RegionMoves`).
- **Read the ID change when a reload needs it.** `IOpenSystem.Changed` carries an `ItemIdChange`
  (`OpenSystemChangedEventArgs.IdChange`, null unless an item's ID changed). A view model may read
  it to keep screen state that a plain reload would lose, such as handing a box's spot to its new
  ID (`MapBoxViewModel.PreviousKey`). It still re-reads everything it shows from `Current`.
- **Rule-checked dialog view model.** A dialog whose OK applies something derives from
  `RuleCheckedDialogViewModel` (or `ItemDetailsDialogViewModel` for ID / name / description) and
  overrides `Accept()` to parse the input and call Core. `Confirm()` turns a
  `DomainRuleException` into `ErrorMessage` and keeps the dialog open. Blank optional fields
  become null through `OptionalText`.
- **Named factories for a dialog's modes.** When one dialog view model serves several actions, it
  has a private constructor and a static factory per action (`ForAdd`, `ForEdit`), each giving its
  own title.
- **Collect, then apply.** When applying a dialog's choices can write a file or fail with an I/O
  error, the dialog view model only collects and checks the choices, and the view model that
  opened it applies them after OK and shows any error.
- **Commands catch only the errors the user can act on.** A command catches
  `SystemFolderException` or `DomainRuleException` (from `VizArchitect.Domain.Common`), and `IOException` /
  `UnauthorizedAccessException` around file work, and shows the message through
  `IDialogService.ShowError`. Anything else is left to crash.
- **Guard before leaving.** Every action that leaves the open system first awaits
  `UnsavedWorkGuard.ConfirmLeave` and stops if it returns false.

### Launching

- **Behind an interface, failures as `IOException`.** A launcher turns a program that can't be
  started into an `IOException` with a message for the user (`MapText.CodeEditorCannotStartFormat`),
  so commands catch it like any file error.
- **One running app per user.** `Program.Main` hands a `.vap` first argument to a running app
  through `PipeRunningApp.HandOver` (one line in, "ok" back, a 1-second timeout) and exits if it
  was taken. `App.CreateMainWindow` calls `Listen`; if another app already owns the pipe, this one
  doesn't listen. `AppSessionViewModel` hears `FileHandedOver` and passes the file to
  `OpenHandedOverFile`, which raises `BringToFrontRequested` and opens the file once any open or
  code generation in progress is done, as File → Open… opens a file.
- **Files macOS sends.** macOS doesn't start the app with the file Finder opens as its argument; it
  sends the running app the file through Avalonia's `IActivatableLifetime.Activated`
  (`FileActivatedEventArgs`), at start-up and later. `App.CreateMainWindow` passes the first such
  file to `AppSessionViewModel.OpenHandedOverFile`, as a handed-over file.

### Dialog service

- **One interface for every separate window.** File and folder pickers, message boxes, the unsaved-work
  question and the app's own dialogs all go through `IDialogService`. A new dialog adds its view
  model, its window, and a branch in `AvaloniaDialogService.CreateDialogFor` that maps the view
  model type to the window. Pickers return null when the user backs out.
