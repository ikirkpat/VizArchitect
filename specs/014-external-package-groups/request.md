# Request: Group external packages into package groups

**Source:** reported directly

> I want to group 1 or more external packages into a new node type called a "package group" so
> that I can reduce noise in the connections on the canvas and reason with groups of packages as 1
> unit.
>
> This is allowed in both plan and normal mode.
>
> The UX for this is as such:
> 1. Select one or more external packages (enable multi-selection using CTRL+CLICK+DRAG to drag a
>    selection box)
> 2. Right click one of the selected nodes to open a context menu for all selected nodes.
> 3. If every node in the selection is an external package, add an item to the context menu titled
>    "Group Packages".
> 4. Selecting this action starts the creation of a Package Group node. It's creation process
>    includes a dialog box to fill in the id, name and description of the package group.
> 5. I can remove a package from an existing package group by simply dragging it out of the group.
> 6. Similarly, I can add a package to an existing package group by simply dragging it into the
>    group.
> 7. I can remove a package group by opening the context menu on the group and selecting the action
>    "Ungroup". This simply ungroups the packages. It does not remove the packages themselves.
> 8. Connections to collapsed package groups roll up following normal roll up rules. A rolled up
>    set of package references will also be called "package reference" and look and act very
>    similarly to the existing package reference connections.
> 9. Package groups render as collapsed by default.
>
> For general multiselect rules since this is a new function:
> * Click and drag selection will not include connections in it's selection but CTRL+CLICK
>   multi-select will.
> * If there is no action to show in the context menu for single-selections or multi-selections,
>   just don't bother showing the context menu.
> * Use the normal selection highlight to show selection but for all nodes in the selection.
> * Nested nodes can be selected even if their parent isn't. The inverse is true also - Selecting a
>   parent doesn't automatically make the nested nodes selected.
> * For click and drag selection, the node must be fully enclosed in the selection box to be
>   considered in the selection.
> * If you select an expanded node via click and drag that has children in it, those children will
>   be selected because they would, by implication, also be enclosed by the selection box. However,
>   only children shown be be selected this way. If a child is expanded as well, it's children will
>   end up selected like this. But if a child is collapsed, it's children will not be selected.
> * Only items shown may be selected. If you select a parent that is closed (children not
>   showing), those children are not selected regardless of how you selected the parent.

**Feedback** (added 2026-12-03):

> When you drag an external package out of a package group, show a message in the app that alerts
> the user of that change (maybe a toast?) Follow this pattern for all changes in the app (plan
> changes and normal mode changes). This way the user gets positive feedback when an action
> secceeds and clarity if the action they just took was unclear. This way, the user knows that by
> dragging an external package out of a group, they just removed it from the group and they didn't
> just re-arrange it's layout.

**Terms used below**

- **Package group**: the request's new kind of box. A named group of external packages that the
  architect makes by hand, so the map can treat them as one unit. A package belongs to a group by
  its name, so every version of that package is in the group (OQ18).
- **Box / node**: an item drawn on the map (system, component, build unit, external system,
  external package, package group, namespace, code folder, code file, type or member).
- **Line / connection**: a link drawn between two boxes, including rolled-up lines.
- **Selection**: the boxes and lines the architect has picked on the map. Today it holds at most
  one box or one line; this request lets it hold many.
- **Selection box**: the rectangle drawn by holding CTRL and dragging from empty map space
  ("CTRL+CLICK+DRAG" in the request; the request's "click and drag selection"). Holding SHIFT too
  (CTRL+SHIFT+drag) adds to the selection instead of replacing it (OQ2).
- **CTRL+click**: holding CTRL and clicking a box or line to add it to the selection, or take it
  out if it's already selected (OQ3).
- **Shown**: drawn on the map right now. A box inside a closed (collapsed) box isn't shown, and
  neither is a platform library while View → Show Platform Libraries is off.
- **Plan mode / normal mode**: working with a plan open (changes go into the plan) or with no plan
  open (changes go into the actual state).
- **Roll up**: when a line's end is hidden inside a closed box, the line is drawn to that closed
  box instead, under the pattern its roll-up chain picks.
- **Home level**: the build unit's map a package group was made on, or last held a shown package
  on. An empty group is drawn there (from OQ12).
- **Toast**: a short message in a corner of the desktop window saying what a change just did. It
  fades after a few seconds, can be closed early, and stacks with other recent toasts (OQ22).

**Absolute terms** (clarified with the user):

- "If **every** node in the selection is an external package": every selected **box** must be an
  external package. Selected lines don't count, so a CTRL+click selection holding packages and
  lines still offers Group Packages.
- "a context menu for **all** selected nodes": right-clicking a selected box opens one menu that
  acts on the whole selection. Right-clicking a box that isn't selected first makes it the only
  selected item, and the menu acts on it alone.
- "If there is **no** action to show … just don't bother showing the context menu": this applies to
  every right-click, including empty map space. "No action" means none at all. If there are actions
  but every one is disabled (grayed out), the menu still shows.
- "Click and drag selection will **not** include connections": strict. A selection box never selects
  a line, even when both its ends are inside the box. Lines join a selection only by CTRL+click.
- "**Only** items shown may be selected": an item can only be picked while it's shown. An item that
  is already selected and then stops being shown (its parent is closed, or Show Platform Libraries
  is turned off) **stays selected**, and shows as selected again once it's shown. Actions apply
  only to the selected items that are shown.
- "Selecting a parent **doesn't** automatically make the nested nodes selected": strict for clicks.
  A click or CTRL+click on a parent selects only the parent. Only a selection box picks up shown
  children, because they're inside the box too.
- "Follow this pattern for **all** changes in the app": every change to the system or the open
  plan made in the **desktop** app, in either mode, gets a toast: adding, editing, renaming,
  removing, moving, linking, grouping, ungrouping, moving packages in and out of groups, reverting,
  generating and refreshing, starting, editing and deleting a plan, and saving. View-only actions
  (panning, opening and closing boxes, selecting, dragging boxes to rearrange them, hiding, view
  options) don't. The command-line app is left as it is (OQ21, OQ24).

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will an architect select several items on the map?**
   1. **How will they draw a selection box?** By holding CTRL and dragging from empty map space.
      Every shown box fully inside the rectangle when they let go is selected. Lines are never
      selected this way. A plain drag on empty space still pans the map, as today. **C**
      1. **What if the CTRL+drag starts on top of a box?** It moves the box (and every other
         selected box, see 1.8.1), as a plain drag does. A selection box only starts on empty
         space (OQ1). **C**
      2. **Does a selection box replace the selection or add to it?** It replaces it. Holding SHIFT
         as well before pressing the mouse (CTRL+SHIFT+drag) adds the box's items to the current
         selection instead (OQ2). **C**
   2. **How will they add single items?** CTRL+click on a box or a line adds it to the selection.
      **C**
      1. **What does CTRL+click on an item that's already selected do?** Takes it out of the
         selection (OQ3). **C**
   3. **What does a plain click do?** It selects only the clicked box or line, replacing the
      selection, as it does today. Clicking empty map space clears the selection. **B** (today the
      selection is only ever one item)
   4. **Which items can be selected?** Only shown items. A nested box can be selected without its
      parent, and a parent without its nested boxes. A selection box selects the shown boxes inside
      it at every depth: an open box's shown children, an open child's shown children, and so on. A
      closed box's children are never selected, however the closed box was selected. **C**
   5. **What happens to a selected item that stops being shown?** It stays selected, and shows as
      selected again once it's shown. Actions apply only to the selected items that are shown. **C**
   6. **How will the architect see what's selected?** Every selected box and line gets the normal
      selection highlight. **B** (today only one item is highlighted)
   7. **On which map levels does multi-selection work?** Every level: the world view, the System
      level, a component's level and the code levels (OQ4). **C**
   8. **What do today's single-item actions do when several items are selected?** (OQ5) **B**
      1. **Dragging a selected box** moves every shown selected box together. Positions still
         aren't saved.
      2. **Delete, Backspace and Remove** remove every shown selected item, without asking first.
         Following 2.3, Remove is offered only when every selected item can be removed (for
         example, code items only in a plan). Removing a single item asks first as it does today.
      3. **Line highlighting**: lines joined to any selected box are highlighted.
      4. **Center on selection** centers the map on the whole selection.
2. **How will the right-click menu work with a selection?**
   1. **What does right-clicking a selected box do?** Opens one menu for the whole selection. **C**
   2. **What does right-clicking a box that isn't selected do?** Selects only that box, and opens
      its menu. **A** (right-click already selects the pressed box)
   3. **Which actions does a menu for several items offer?** Only actions that apply to every
      selected item: Group Packages (3.1) and Remove (1.8.2). **C**
   4. **What if a menu would have no actions?** It isn't shown at all, on boxes, lines and empty
      map space alike. A menu whose actions are all disabled still shows. **B** (today a menu can
      open with nothing useful in it)
3. **How will a package group get into the system?**
   1. **How does the architect start one in the desktop app?** With the **Group Packages** item in
      the right-click menu. It's offered when every selected box is a shown external package
      (selected lines are ignored), whether one package or many is selected. A selected package
      that's already in a group is moved out of that group into the new one; the old group stays,
      even if that empties it (OQ6, OQ12). **C**
   2. **What does the architect give it?** A dialog asks for an ID, a name and a description. **C**
      1. **Which are required, and what rules do they follow?** ID and name are required; the
         description is optional. The ID follows the product's usual ID rules (lowercase letters,
         digits and hyphens, starting with a letter). No two package groups in the system share an
         ID, or a name ignoring capital letters (OQ7). **C**
      2. **What if the details break a rule?** The group isn't made, and the dialog says why, as
         other add dialogs do. **C**
      3. **What if the architect cancels?** Nothing changes; the packages stay where they were.
         **C**
   3. **What's the result?** A new package group box holding the selected packages, closed. **C**
   4. **Where does it go: actual state or plan?** With no plan open, the group is part of the
      actual state, and is unsaved work until File → Save in the desktop app (the command-line app
      saves straight away). With a plan open, it's a plan change: the group is "new" (green) and
      goes into the plan. **C**
   5. **Who may make one?** Only the app holding the system's edit lock, as for any change. **A**
      (the edit lock applies to every change)
   6. **What does a package group belong to, and where is it shown?** It's part of the open
      system. It's shown on every code level where at least one of its packages is shown, holding
      only the packages shown there. An empty group is shown only on its home level (OQ8, and the
      empty-group follow-up). **C**
   7. **Can a package be in more than one group, and can groups hold other groups?** No: a package
      is in at most one group, and a group holds only packages (OQ9). Membership is by package
      name, so every version of a package is in the same group (OQ18). **C**
   8. **Can the command-line app make one too?** Yes. The command-line app gets full support:
      making, editing, renaming and removing groups, adding and taking out packages, and showing
      groups in its reads, with or without a plan, in its usual answer shape (OQ10). **C**
      1. **How will an agent make one?** With a command that takes the group's ID, name, optional
         description and the packages to put in it, refused with a reason when a rule is broken.
         The exact command is settled in design. **C**
      2. **How will an agent see groups?** Through the command-line app's reads: a list of the
         system's package groups with their packages, and each package showing its group. The
         exact shape is settled in design. **C**
4. **How will an architect change which packages are in a group?**
   1. **How do they add a package?** By dragging the package's box and dropping it onto the group's
      box, open or closed. A closed group opens when a package is dropped onto it (OQ11). A package
      that was in another group leaves it (OQ9). In a plan, the group becomes "modified". **C**
      1. **What if the dragged selection holds other boxes too?** Nothing joins the group unless
         every dragged box is an external package; the boxes just move (mixed-drop follow-up).
         **C**
   2. **How do they take a package out?** By dragging the package's box out of the group's box and
      dropping it on the level. The package stays on the map, ungrouped. In a plan, the group
      becomes "modified". **C**
      1. **What if they take out the last package?** The group stays, empty, until it's ungrouped
         or gets packages again. It's shown on its home level (OQ12). **C**
   3. **Does dragging change anything else?** Positions on the map still aren't saved; only
      membership in a group is. **A** (box positions aren't saved today)
   4. **Can a group's ID, name and description be changed later?** Yes. Its right-click menu offers
      **Edit** (all details) and **Rename**, like a build unit's, with the same rules as making one
      (OQ13). In a plan, an edit marks the group "modified" and a rename "renamed". **C**
   5. **How will an agent change a group?** With command-line commands to edit, rename, and add or
      take out packages, by package name (OQ10). **C**
5. **How will an architect remove a package group?**
   1. **How?** With **Ungroup** in the group's right-click menu. The group goes away and its
      packages go back on the level, ungrouped. The packages themselves aren't removed. **C**
   2. **Does it ask first?** No, it happens straight away (OQ14). **C**
   3. **Where does it go: actual state or plan?** With no plan open, it removes the group from the
      actual state (unsaved until File → Save in the desktop app). With a plan open, it's a plan
      change: the group is "removed" (red) in the plan, and stays drawn while the plan is open.
      **C**
   4. **How is a plan's group change taken back?** With Revert Change, like any other plan
      change. **B** (Revert Change exists for every plan change; it needs to cover groups)
   5. **How will an agent remove one?** With a command-line command that ungroups it, keeping its
      packages (OQ10). **C**
6. **How will package groups look on the map?**
   1. **Open or closed?** A package group starts closed. The architect opens and closes it like
      other boxes, and it opens on its own when a package is dropped onto it (4.1). Whether it's
      open isn't saved. **C**
   2. **What color is it?** Gray, like the external packages it holds, because the system doesn't
      own them (OQ15). **C**
   3. **How does it look while a plan is open?** Like an external package: it keeps its gray fill
      and takes green, yellow or red on its border (OQ15). **C**
   4. **What if every package in it is a hidden platform library?** The group is hidden too, with
      its lines, until Show Platform Libraries is turned on (OQ16). **C**
   5. **Does a group show in the plan's change list?** Yes, as its own entry when a plan adds,
      changes, renames or removes it, following the change list's usual order. **C**
7. **How will lines to grouped packages show?**
   1. **When the group is closed?** Every line that ends at a package inside it, or at a type or
      member inside one of those packages, rolls up to the group's box, following the normal
      roll-up rules. Lines from build units roll up into one "package reference" line, drawn and
      behaving like today's "package reference" lines into a package. Lines from code items roll up
      into a "references" line, as they would into a closed package. **C**
   2. **When the group is open?** Lines end at the packages inside it, as they do today. **A**
   3. **What can a line end on at a group?** A group has the same automatic points as an external
      package ("referrer" to start from; "referenced" and "package" to end at), used only when
      lines roll up. No saved link ends at a group. **C**
   4. **Does a rolled-up "package reference" line into a group warn?** No, just as one into an
      external package doesn't, since no saved link can end there. **C**
   5. **What does the line's breakdown show?** The patterns its links climbed through, with counts,
      as for any rolled-up line. **A**
   6. **How are rolled-up lines colored in a plan?** By today's rule: green only if every change in
      it is new, red only if every change is removed, yellow otherwise. **A**
8. **How will package groups behave when the code changes?**
   1. **What if a refresh finds a grouped package is no longer used by the code?** The package goes
      away as today, leaving the group. If that leaves the group empty, the refresh removes the
      group too. (A group emptied by hand stays; see 4.2.1.) (OQ17) **C**
   2. **What if the code moves to a new version of a grouped package?** The new version is in the
      same group, because membership is by package name (OQ18). The old version leaves when the
      code stops using it (8.1). **C**
   3. **What if a plan adds a package whose name is in a group?** It's in that group, by name. A
      plan can also drag a new package into a group like any other. **C**
   4. **What if a plan's group change names a package, or a group, that's gone from the actual
      state?** The change is flagged, like other plan changes that no longer line up, for the
      planner to fix by editing or reverting it. **C**
9. **How will the architect know a change worked?** (feedback)
   1. **What do they see?** A toast saying, in plain words, what the change just did, for example
      "Serilog removed from group Logging". It appears after the change succeeds, fades after a
      few seconds, can be closed early, and stacks with other recent toasts (OQ22). **C**
   2. **Which changes show one?** Every change to the system or the open plan made in the desktop
      app, in normal mode and plan mode (see the absolute terms; OQ21). **C**
   3. **What does dragging a package out of its group show?** A toast saying the package was
      removed from the group, so the architect knows it wasn't only moved on the map. Dragging into
      a group says it was added. Dragging boxes only to rearrange them shows nothing. **C**
   4. **What does an action that changes several things show?** One toast summing it up, such as
      "3 items removed" or "Serilog, NLog and log4net grouped into Logging" (OQ23). **C**
   5. **What does a change under a plan show?** The same toast, naming the plan that took the
      change, such as "Serilog removed from group Logging in plan Add payments" (OQ25). **C**
   6. **What if an action partly fails?** A toast for what succeeded, and the usual error message
      box for what a rule refused (OQ26). An action that fails completely shows only the error
      box, as today. **B** (errors are shown today; success isn't)
   7. **What about changes another app makes?** When the desktop reloads because another app
      (such as the command-line app) saved the system, one toast says the system was changed by
      another app and reloaded (OQ27). **C**
   8. **Does the command-line app change?** No. It already answers every command with what it
      did (OQ24). **A**

## Domain model

### Concepts

| Concept | Status |
|---|---|
| Architect (desktop user) | documented as the product's user |
| Agent (command-line user) | documented as a user of the command-line app |
| Package Group | **new** |
| External Package | documented |
| Selection | not a concept: how the map lets the architect pick boxes and lines to act on |
| Selection box | not a concept: one way to make a selection |
| Right-click menu | not a concept: where actions are offered |
| Home level | not a concept: a detail of Package Group (where an empty one is drawn) |
| Toast | not a concept: how the desktop app confirms a change |
| System | documented |
| Actual State | documented |
| Plan | documented |
| Plan Change | documented |
| Edit Lock | documented |
| Build Unit | documented |
| Type | documented |
| Member | documented |
| Integration (line) | documented |
| Integration Pattern | documented ("package reference" and "references" are reused) |
| Source / Target Integration Point | documented ("referrer", "referenced" and "package" are reused) |

### Behavior

**Select items on the map** (1)
- Relationships: an Architect selects boxes and lines on the map, on every level.
- Policies: **only** shown items can be picked. A selection box starts **only** on empty space,
  selects **only** boxes fully inside it, at every shown depth, and **never** lines. It replaces
  the selection **unless** SHIFT is held as well. CTRL+click adds a box or line, or takes it out
  **if** it's already selected. A click on a parent **never** selects its children. A closed box's
  children are **never** selected. A selected item that stops being shown stays selected, but
  actions apply **only** to shown selected items.
- Events: **when** an item is shown again, it shows as selected again.

**Act on several items** (1.8)
- Relationships: an Architect moves, removes, highlights or centers on the whole Selection.
- Policies: dragging any selected box moves every shown selected box. Remove is offered **only
  if** every selected item can be removed, and removes several items **without** asking.

**Offer actions on the selection** (2)
- Relationships: the right-click menu offers actions for the whole Selection.
- Policies: right-clicking an unselected box **first** makes it the only selection. **Only**
  actions that apply to every selected item are offered. **If** there are no actions, enabled or
  disabled, no menu shows.

**Make a package group** (3)
- Relationships: an Architect or Agent makes a Package Group in the open System from one or more
  External Packages. Outside a plan, it joins the Actual State; inside one, it's a Plan Change
  ("new").
- Policies: Group Packages is offered **only if** every selected box is an External Package
  (lines ignored). The group needs an ID (usual ID rules) and a name, both unique among the
  system's package groups (names ignoring capitals); the description is optional. A package is in
  **at most** one group, by name, and groups hold **only** packages. **Only** the app holding the
  Edit Lock can make one.
- Events: **when** it's made, it starts closed and holds the selected packages, which leave any
  group they were in. **When** made outside a plan in the desktop, it's unsaved work until
  File → Save; the command-line app saves straight away.

**Change a group** (4)
- Relationships: an Architect or Agent moves an External Package into or out of a Package Group,
  or edits or renames the group.
- Policies: dropping onto the group adds the package, **only if** every dragged box is an External
  Package. Dragging out takes it out. Positions are **never** saved; membership is. A group
  emptied by hand stays. Edit and Rename follow the same rules as making one.
- Events: **when** a package is dropped onto a closed group, the group opens. **When** a plan is
  open, a group whose packages or details change is "modified", or "renamed".

**Ungroup** (5)
- Relationships: an Architect or Agent removes a Package Group; its External Packages stay.
- Policies: Ungroup **never** removes the packages, and **doesn't** ask first. In a plan, the group
  is "removed" and can be reverted.

**Show a group and its lines** (6, 7)
- Relationships: a Package Group holds External Packages; Integrations that end inside it roll up
  to it, following Integration Patterns, through its automatic Source and Target Integration Points.
- Policies: a group is shown on a code level **only if** one of its packages is shown there, and
  holds **only** those; an empty group is shown **only** on its home level. It's gray, taking plan
  colors on its border. **If** the group is closed, lines into its packages and their types and
  members roll up to it: from build units as "package reference", from code items as "references".
  A rolled-up "package reference" into a group **never** warns. No saved link ends at a group.
- Events: **when** the group is opened, lines go back to the packages inside it.

**Keep groups in line with the code** (8)
- Relationships: a refresh changes the Actual State's External Packages, which changes a Package
  Group's members.
- Policies: membership is by package name, so every version of a grouped package is in its group.
  A plan's group change that names something that's gone is flagged.
- Events: **when** a refresh drops a grouped package, it leaves the group; **if** that empties the
  group, the refresh removes the group.

**Confirm a change** (9)
- Relationships: the desktop app tells the Architect what a change did to the System or the open
  Plan.
- Policies: **only** changes to the system or the open plan show a toast, never view-only actions.
  One action shows **one** toast, summing up everything it changed. **If** a plan is open, the
  toast names it. **If** part of an action is refused, the toast covers **only** what succeeded,
  and the error box shows the rest. The command-line app **doesn't** change.
- Events: **when** a change succeeds, its toast appears; **after** a few seconds it fades. **When**
  the desktop reloads because another app saved the system, one toast says so.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Package Group (`Map`): a named group of external packages, by package name, that an architect or agent makes by hand, shown as one gray box (closed at first) on every code level where one of its packages is shown, that lines into its packages roll up to, so the map can treat those packages as one unit. | 3, 4, 5, 6, 7, 8 | `/mich-docs-init-domain-concept "Package Group" Map` |
| Redefines | External Package | 3, 4, 5, 8 | See below. |
| Redefines | Actual State | 3.4, 5.3, 8.1 | See below. |
| Redefines | Integration | 7.1, 7.4 | See below. |
| Redefines | Integration Pattern | 7.1 | See below. |
| Redefines | Source Integration Point, Target Integration Point | 7.3 | See below. |
| Redefines | Plan, Plan Change | 3.4, 4.4, 5.3, 5.4, 6.3, 6.5, 8.4 | See below. |

**External Package** (`map/external-package.md`):
- **Concept doc**: the definition adds: "An architect or agent can put it in a
  [Package Group](package-group.md), which the map shows as one box." Rules add: "A package is in
  at most one package group. Membership is by the package's name, so every version of it is in the
  same group." and "Putting it in a package group, or taking it out, is allowed with or without a
  plan open; it doesn't change the package." and "When a refresh finds the code no longer uses
  it, it leaves its group."
- **Related concept docs**: Package Group's doc gets "**has many** External Package" (written by
  its init).
- **Related** (this doc): add "**can be in** [Package Group](package-group.md) — at most one, by
  name".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow from Package Group is added with its init.

**Actual State** (`map/actual-state.md`):
- **Concept doc**: the definition's list adds "the package groups made by hand"; rules add
  "Package groups made outside a plan are part of the actual state. A refresh that empties a
  package group removes it."
- **Related**: add "**has many** [Package Group](package-group.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: add `:actualStateHasPackageGroups` (domain `:ActualState`, range
  `:PackageGroup`), per the "Changing the file" rules.

**Integration** (`integration/integration.md`):
- **Concept doc**: the rule "A rolled-up "package reference" line … one into an external package,
  and any "references" line, doesn't." becomes "… one into an external package or a package group,
  and any "references" line, doesn't." Add: "A line whose end is inside a closed package group is
  drawn to the group, following the normal roll-up rules; no saved link ends at a group."
- **Related**: no change (rolled-up lines aren't saved links).
- **`README.md`**: no change.
- **`ontology.ttl`**: no change.

**Integration Pattern** (`integration/integration-pattern.md`):
- **Concept doc**: "references" pairs "referrer" → "referenced" "between code items, or a code item
  and a build unit, external package or package group". "Package reference" lines can also end at
  a package group when they roll up.
- **Related**: no change.
- **`README.md`**: no change.
- **`ontology.ttl`**: no change.

**Source Integration Point** (`integration/source-integration-point.md`) and **Target Integration
Point** (`integration/target-integration-point.md`):
- **Concept doc**: "referrer" is on every code item, build unit, external package, **package
  group** and component; "referenced" likewise; "package" is on every build unit, external package
  and **package group**. All are used only when lines roll up.
- **Related concept docs**: Package Group's doc gets "**has many** Source Integration Point" and
  "**has many** Target Integration Point" (written by its init).
- **`README.md`**: the two entries add "package group" to the items "referrer" and "referenced"
  are on.
- **`ontology.ttl`**: arrows from Package Group are added with its init.

**Plan** (`planning/plan.md`) and **Plan Change** (`planning/plan-change.md`):
- **Concept doc**: Plan's list of what a planner sketches adds "package groups". Plan Change's list
  of boxes adds "package group", and its rule "A box the system doesn't own (an external system or
  external package) keeps its gray fill …" adds "or package group". Plan Change adds: "A package
  group whose packages change in a plan is modified."
- **Related**: Plan Change adds "**changes** [Package Group](../map/package-group.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: add `:changesPackageGroup` (domain `:PlanChange`, range `:PackageGroup`).

## Non-functional requirements

- **Less noise on the map**: the whole point of a closed group is fewer lines. Lines into a closed
  group must merge into one line per pattern and source, never one per package (stated in the
  request).
- **Who may change groups**: only the app holding the system's edit lock, as for any change
  (implied by the existing edit-lock rules).
- **Nothing lost by accident**: Ungroup must never remove the packages themselves (stated in the
  request).
- **Same rules in both modes**: grouping, regrouping and ungrouping work the same with a plan open
  or not; only where the change goes differs (stated in the request).
- **Agent-readable answers**: command-line commands and reads for package groups keep the
  command-line app's fixed answer shape, including `planId` and `planStatus` under a plan (implied
  by OQ10 and the command-line app's existing rules).
- **Every change is confirmed**: after any change in the desktop app, the architect can tell
  what it did, including whether a drag changed a group or only the layout (from the feedback).
- **Confirmations don't get in the way**: toasts never block work or need a click; they fade on
  their own (from OQ22).

## Open questions

- **OQ1** (1.1.1): If a CTRL+drag starts on top of a box, does it draw a selection box, or does it
  move the box (or do something else)?
  - **Answer:** It moves the box, as a plain drag does. A selection box only starts on empty space.
- **OQ2** (1.1.2): Does a new selection box replace the current selection, or add to it?
  - **Answer:** It replaces it. Holding SHIFT too before pressing the mouse (CTRL+SHIFT+drag) adds
    to the selection instead. A plain drag on empty space still pans.
- **OQ3** (1.2.1): Does CTRL+click on an item that's already selected take it out of the selection
  (toggle), or leave it selected?
  - **Answer:** It takes it out (toggle).
- **OQ4** (1.7): Does multi-selection work on every map level (world view, System level, a
  component's level, code levels), or only where package groups can be made?
  - **Answer:** Every level.
- **OQ5** (1.8, 2.3): What do today's single-item actions do when several items are selected:
  Delete/Backspace and Remove, dragging a box (move all selected boxes, or just the one dragged),
  highlighting lines joined to the selected box, and Center on selection?
  - **Answer:** Dragging moves every selected box. Delete, Backspace and Remove remove every
    selected item, with no confirmation. Lines joined to any selected box are highlighted, and
    Center on selection centers on the whole selection.
- **OQ6** (3.1): Is Group Packages offered when a selected package is already in a group? If so,
  does it move the package into the new group?
  - **Answer:** Yes; the package moves out of its old group into the new one.
- **OQ7** (3.2.1): Are ID and name required and the description optional? Must the ID and name be
  unique among the system's package groups, among all boxes, or only on the level?
  - **Answer:** ID and name required, description optional. No two package groups in the system
    share an ID, or a name ignoring capitals.
- **OQ8** (3.6): Which code levels show a package group? For example: every level where at least
  one of its packages is shown (with only the shown packages inside it), or only where all of them
  are.
  - **Answer:** Every level where at least one of its packages is shown, holding only the packages
    shown there.
- **OQ9** (3.7, 4.1.2): Can a package be in more than one group? Can a group hold other groups?
  - **Answer:** A package is in at most one group. Groups hold only packages; no nesting.
- **OQ10** (3.8): Can the command-line app make, change and remove package groups, and show them in
  its reads, or is this desktop-only for now?
  - **Answer:** Full support in the command-line app: make, change, remove, and show in reads.
- **OQ11** (4.1.1): Can a package be dropped onto a closed group to add it, or must the group be
  open?
  - **Answer:** Yes, and the group opens when a package is added this way.
- **OQ12** (4.2.1): What happens when the last package is dragged out of a group: the group is
  removed, the drag is refused, or an empty group stays?
  - **Answer:** The empty group stays.
- **OQ13** (4.4): Can a group's ID, name and description be edited later (for example Edit and
  Rename in its menu)?
  - **Answer:** Yes: Edit and Rename in its menu.
- **OQ14** (5.2): Does Ungroup ask first, or happen straight away?
  - **Answer:** Straight away.
- **OQ15** (6.2): How does a package group look: gray like external packages (not owned), or a look
  of its own? While a plan is open, does it keep its fill and take the plan color on its border?
  - **Answer:** Gray like external packages; in a plan it keeps the gray fill and takes the plan
    color on its border.
- **OQ16** (6.4): Is a group shown when every package in it is a hidden platform library?
  - **Answer:** No; it's hidden too, with its lines.
- **OQ17** (8.1, 8.3): When a refresh finds a grouped package is no longer used, does it leave the
  group? If that leaves the group empty, what happens to the group?
  - **Answer:** It leaves the group. If a refresh empties the group this way, the group is removed
    entirely (unlike a group emptied by hand, which stays).
- **OQ18** (8.2): When the code moves to a new version of a grouped package, should the new version
  join the old one's group (membership by package name), or start ungrouped (membership by name and
  version)?
  - **Answer:** Yes: membership is by package name.
- **OQ19** (4.2.1, 3.6, from OQ8 and OQ12): An empty group has no packages to decide which levels
  show it. Where is an empty group shown?
  - **Answer:** On the level where it was made, or last held packages (its home level), until it's
    ungrouped or gets packages again.
- **OQ20** (4.1.1, from OQ5): If a dragged selection holds packages and other boxes and is dropped
  onto a group, what happens?
  - **Answer:** The drop is refused: nothing joins the group unless every dragged box is an
    external package. The boxes just move.
- **OQ21** (9.2, feedback): Which actions show a confirmation message?
  - **Answer:** Every change to the system or the open plan (add, edit, rename, remove, move, link,
    group, ungroup, join/leave a group, revert, generate/refresh, start/edit/delete a plan, save).
    Not view-only actions (pan, open/close a box, select, layout drags).
- **OQ22** (9.1, feedback): How does the message look and behave?
  - **Answer:** A toast that fades after a few seconds and can be closed early; several recent
    toasts stack until each fades.
- **OQ23** (9.4, feedback): When one action changes several things, what does the message say?
  - **Answer:** One message summing up the action.
- **OQ24** (9.8, feedback): Does the command-line app need anything new?
  - **Answer:** No; desktop only.
- **OQ25** (9.5, from OQ21): With a plan open, does the message name the plan?
  - **Answer:** Yes.
- **OQ26** (9.6, from OQ21): When an action partly fails, what shows?
  - **Answer:** A toast for what succeeded and the usual error box for what was refused.
- **OQ27** (9.7, from OQ21): Do changes made by another app show a toast?
  - **Answer:** Yes, one summary toast when the desktop reloads them.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** in the first pass, added Plan and Plan Change to the domain changes
(groups are new plan change targets), added Source and Target Integration Point (groups need the
roll-up points), and added breakdown 8 and OQ17–OQ18, which the "one package per name and version"
rule raised. After clarifying: added OQ19 (where an empty group shows) from OQ8 and OQ12, and OQ20
(mixed drop) from OQ5; added the Agent and the command-line breakdown items (3.8.1, 3.8.2, 4.5,
5.5) from OQ10, and the "Agent-readable answers" requirement; added 1.8.1–1.8.4 and Remove to the
multi-selection menu from OQ5, limited to selections where every item can be removed (from the
rule in 2.3); added Edit and Rename (4.4) and the "renamed" status from OQ13; added the refresh
removal rule to Actual State and the by-name membership rule to External Package from OQ17 and
OQ18; added the home level to the terms.
After the toast feedback: added breakdown 9, the toast term and the "all changes" absolute term,
the "Confirm a change" behavior, Toast to the concepts (not a domain concept, so no domain change),
two non-functional requirements, and OQ21–OQ27.
