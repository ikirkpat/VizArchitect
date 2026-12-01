# Request: Start, open and change plans on the map

**Source:** reported directly

> As an agent, I want to start a plan and manipulate (add/remove/edit) the code visualizations so
> that I can have my plan reviewed by the architect.
> As an architect, I want to start a plan and manipulate (add/remove/edit) the code visualizations
> so that I can have my plan reviewed by another architect.
> As an architect, I want to open an existing plan and manipulate (add/remove/edit) the code
> visualizations so that I can adjust the architecture plan.
> As an agent, I want to inspect an existing plan and manipulate (add/remove/edit) the code
> visualizations so that I can adjust the architecture plan.
>
> **UX**
>
> A. I should be able to see a list of changes
> * In the desktop view, this shows up in a collapsible side panel listing each change down to the
>   class level (no further for business sake). From here I can click on each listed change to
>   jump to that in the desktop app.
>
> B. I should also be able to see those changes in their proper place dispersed throughout the
> system view as if the exist in the system but with annotations to denote how they're changed.
> * In the desktop view, all nodes that are changed are colored to clearly depict their change
>   (dark for current scope, light for outside scope):
>   - added nodes: green
>   - removed nodes: red
>   - modified nodes: yellow
>   - For external systems/packages/etc, use the boarder for color (same rules as owned nodes) but
>     keep the fill gray.
> * In the CLI, add a whole command grouping to interract with changes (like
>   `vizarchitect plan {planId} ...`). The changes will also show up throughout the rest of the
>   system to be shown as if it exists (so for example, `vizarchitect component list` will show
>   existing components and changed components) but their node should be given a "planStatus"
>   property with "new", "removed" or "modified".
>
> The planStatus labelling/coloring in B should also be applied to the change list items in A.

**Terms used below**

- **Plan**: a named set of proposed changes to one system, kept as a difference from its actual
  state (product notes Q18, Q26).
- **Plan change**: one thing a plan adds, removes, modifies, renames or moves: a box or a line.
- **Plan status**: the request's `planStatus`. A changed item is "new", "removed", "modified",
  "renamed" or "moved" (OQ6), or more than one of the last three at once (OQ20). In the
  command-line app, an unchanged item under a plan is "unchanged" (OQ14). The desktop shows it as a color: green for new, red for removed, yellow for
  modified, renamed and moved.
- **Flagged change**: a plan change that no longer lines up with the actual state, because the
  item it depends on was changed or removed outside the plan (OQ15).
- **Planner**: the person or agent building the plan. **Reviewer**: the person or agent looking at
  it. The request's architect and agent can each be either (product notes Q1).
- **Box / node**: an item drawn on the map: the open system, a component, build unit, external
  system, external package, namespace, code folder, code file, type or member.
- **Line**: a link (integration) drawn between two boxes, including rolled-up lines.
- **Owned / not owned**: owned boxes belong to the open system and are drawn blue today; external
  systems and external packages aren't owned and are drawn gray.
- **In scope / outside scope**: the boxes inside the map level being looked at are "in scope";
  owned boxes from elsewhere shown at the edge of a code level are "outside scope". Today in-scope
  owned boxes are a darker blue and outside-scope ones a lighter blue.
- **Plan option**: the command-line app's `--plan <planId>` option, which every command takes to
  run under a plan. Left out, it falls back to an environment variable (such as
  `VIZARCHITECT_PLAN`), the way `--session` falls back to `VIZARCHITECT_SESSION`; `--no-plan`
  ignores the variable for one command (OQ3, OQ22).
- **Palette**: a toolbar of item kinds the architect drags onto the map while planning (OQ5,
  OQ18).

**Absolute terms** (clarified with the user):

- "listing **each** change down to the class level": **every** change in the plan is listed,
  including changes to lines, external systems and external packages, not only owned boxes. A
  change to a member is never listed on its own; it shows as its type being "modified".
- "**all** nodes that are changed are colored": **every** changed box at every level, and
  **every** changed line, gets its plan-status color.
- "show up **throughout** the rest of the system": **every** command-line read shows the plan's
  changes, but only when the command is run under a plan (given with the plan option; without one, it shows the actual state
  as it does today), and only the changes that belong in what that read shows. A read of one scope
  shows only the changed items that would show in that scope's view; a change elsewhere in the
  system that doesn't touch that scope isn't included.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will a planner start a plan?**
   1. **How will an architect start one in the desktop app?** From a new menu item (such as
      **Plan → New Plan…**), giving the plan its ID and details (see 1.3). The new plan opens
      straight away, so the architect's next changes go into it. Starting one first asks to save
      unsaved work, as leaving a plan does (see 2.7) (OQ24, OQ25). **C**
   2. **How will an agent start one in the command-line app?** With an option on an existing
      command, not a new command group, giving its ID and details; the exact option is settled in
      design (OQ21). It's saved straight away, like every command-line change. **C**
   3. **What does a plan have?** (OQ1) **C**
      - An ID, required, following the product's usual ID rules (lowercase letters, digits and
        hyphens, starting with a letter), unique among the folder's plans.
      - A title, required.
      - A description, optional.
      - Links to related things (tickets, docs, pull requests), optional.
      - Created and updated dates, set automatically.
      - No author.
      - Its changes.
   4. **How will its details be changed later?** In the desktop, from a menu item (such as
      **Plan → Edit Plan…**); in the command-line app, with an option on an existing command, the plan picked with the plan
      option (OQ21). Everything can be
      changed except the dates, which the product keeps (OQ1). **C**
   5. **Where is it kept?** In the system folder, next to the actual state, as a difference from
      it: only what the plan changes. A folder can hold many plans, and plans don't know about each
      other. **C** (decided in the product notes, not built)
   6. **Who may start one?** Anyone running either app. Starting a plan changes the system, so it
      needs the edit lock, like any other change. **A** (the edit lock exists and applies)
2. **How will a planner or reviewer open an existing plan?**
   1. **In the desktop app?** From a new menu item (such as **Plan → Open Plan…**), which lists the
      folder's plans to pick from. One plan is open at a time. The architect can close it (such as
      **Plan → Close Plan**) to go back to the actual state. Opening and closing first ask to save
      unsaved work (see 2.7) (OQ24, OQ25). **C**
   2. **How does the architect know which plan is open?** Its title shows in the window title and
      at the top of the change panel (OQ2). **C**
   3. **In the command-line app?** There's no plan command group. Every existing command takes the
      plan option, `--plan <planId>`; left out, it falls back to an environment variable (such as
      `VIZARCHITECT_PLAN`), the way `--session` does today. Setting the variable is the agent's way
      of "opening" a plan for a run of commands. `--no-plan` ignores the variable for one command,
      so it works on the actual state (OQ3, OQ22). **C**
      1. **How will an agent list the folder's plans and see one plan's details?** Through existing
         reads (such as `system show` listing the plans, and showing a plan's details when run
         under it); the exact shape is settled in design (OQ21). **C**
      2. **What if the plan option names a plan that doesn't exist?** The command is refused and
         says why, in the command-line app's usual failure shape. **C**
      3. **How will an agent notice it's working under a plan?** Every answer given under a plan,
         success or failure, carries a `planId` at its root naming the plan, whether the plan came
         from the plan option or the environment variable. So an agent that forgot the variable is
         set sees it in the next answer. Answers given without a plan (or with `--no-plan`) don't
         carry it. The one exception is `man` without `--json`, which prints only its page text
         today; its failures are still answers and carry `planId` (OQ23). **C**
   4. **How does the reviewer get the plan?** The team shares the system folder as it does today
      (for example, by committing it); the plan travels inside it. **A**
   5. **What does opening a plan do to the map?** The map shows the system as if the plan were
      built: the actual state plus the plan's changes, each marked with its plan status (see 5).
      **C**
   6. **Can the actual state still be changed by hand?** Yes. With no plan open, changes go to the
      actual state, as today (OQ2). **A**
   7. **What happens to unsaved work when the architect leaves a plan, or the actual state, in the
      desktop?** Whenever the plan being looked at is about to change (closing it, opening another,
      starting a new one, or opening or starting one while looking at the actual state), and there's
      unsaved work, the app first asks Save / Discard / Cancel, the same question it asks before
      leaving the system today. Save saves everything, then goes on; Discard throws the unsaved work
      away, then goes on; Cancel stays where it is. So unsaved work always belongs to the plan (or
      the actual state) on screen, and never sits unseen in a closed plan. Deleting a plan is the
      exception (see 8) (OQ24, OQ25). **B** (the question exists for leaving the system)
3. **How will a planner add, remove and edit things within a plan?**
   1. **What can a plan change?** (OQ4) **C**
      - Components, build units and external systems.
      - Lines drawn by hand, and lines of the kinds found in the code ("calls", "inherits",
        "implements").
      - The code inside build units: namespaces, code folders, code files, types and members.
      - External packages, with the types and members of them the code will touch.
      - Not integration patterns or integration points.
   2. **How will an architect make a change in the desktop app?**
      1. **Adding** an item: from a toolbar palette of item kinds, shown **only** while a plan is
         open. It holds every kind of item the current map level can hold (such as components on
         the System level, build units on a component's level, or namespaces, folders, files, types
         and members on a code level, plus external systems and external packages). The architect
         drags a kind onto the map, then fills in its details in a side panel (OQ5, OQ18). **C**
      2. **Which details?** Only a name is required. Other details are optional and depend on the
         item: the ones it has today (such as a description, or a build unit's code path), and, for
         code items, the extra details its language has, such as a type's kind or a member's
         parameters and return type (product notes G5, Q9). **C**
      3. **Editing, renaming, moving and removing** an item: while a plan is open, today's edit and
         remove gestures change the plan instead of the actual state. The same gestures work on
         code items and external packages, which today can't be changed by hand. **B**
      4. **Drawing and removing lines**: while a plan is open, today's line gestures change the
         plan, and also work for "calls", "inherits" and "implements" lines between types and
         members. **B**
      5. **Outside a plan**: the palette isn't shown, and components, build units, external
         systems and lines are added with today's gestures, into the actual state (OQ18). **A**
   3. **How will an agent make a change in the command-line app?** With the existing change
      commands run under the plan (such as `component add --plan p1`, `link add --plan p1`), plus
      new change commands for the items that can't be changed by hand today (code items and
      external packages). Those new commands work **only** under a plan, and are refused without
      one (OQ3). **B** (the existing commands gain the plan option)
   4. **What status does each change get?**
      - **New**: the item isn't in the actual state; the plan adds it. Editing, renaming or moving a
        new item keeps it new. Removing a new item takes it out of the plan. **C**
      - **Removed**: the item exists in the actual state; the plan removes it. It stays on the map,
        drawn red. **C**
      - **Renamed**: the plan changes an existing item's name or ID. The change entry says what
        changed, such as "OrderService renamed to OrdersService" (OQ6). **C**
      - **Moved**: the plan puts an existing item somewhere else (such as a type into another
        namespace). It's drawn in its new place, and its entry says where it moved from and to
        (OQ6). **C**
      - **Modified**: the plan changes an existing item's other details (such as a description or a
        build unit's code path), or something inside it changes (OQ7). **C**
      1. **What if an item is both renamed and moved, or renamed and modified?** It has every
         status that applies, such as "renamed" and "moved". "New" and "removed" are always on
         their own. In the desktop it's yellow either way, and its entry says each thing that
         changed (OQ20). **C**
      2. **Is a box whose contents change itself "modified"?** Yes. Every box that holds a change,
         at any depth, is "modified", up to the open system: it's colored, listed and carries
         `planStatus` (OQ7). This is how a type whose members change becomes "modified". **C**
      3. **What happens to the contents of a removed box?** They're removed with it, drawn red too,
         and carry `planStatus` "removed" in command-line reads. Only the box itself gets an entry
         in the change list (OQ8). **C**
   5. **How can a planner take back a change?** With **Revert Change**, on the change-list entry, on
      the box's or line's right-click menu, and in the command-line app as an option on an
      existing command, run under the plan (OQ21). It drops that change from the plan, putting the item back to how it is in
      the actual state (OQ9). **C**
      1. **What about a box that's "modified" because of changes inside it?** Reverting it reverts
         its own changes and every change inside it. The desktop asks first, saying how many changes
         will be dropped (OQ17). **C**
   6. **How is a plan change saved?** As today: in the desktop app at the next File → Save, with
      unsaved work shown in the window title; in the command-line app straight away. **A**
   7. **Who may change a plan?** Whichever app holds the system's edit lock, as for any change.
      Reading a plan never needs the lock. **A**
4. **How will a planner or reviewer see the list of a plan's changes?**
   1. **Where does it show in the desktop app?** In a side panel shown while a plan is open, which
      the architect can collapse and expand. Its top shows the plan's title (OQ2). **C**
   2. **What does it list?** Every change in the plan, down to types: boxes, lines, external
      systems and external packages, including boxes "modified" because of changes inside them.
      Members are never listed on their own; their type shows as "modified". A removed box's
      contents aren't listed (OQ8). **C**
   3. **How is it arranged?** As a tree that follows the map: the system, then components, build
      units, namespaces or folders, and types. Lines, external systems and external packages sit
      under the level they're drawn on (OQ10). **C**
   4. **How is each entry marked?** With its plan status as a label, in the same color as on the
      map. Renamed and moved entries say what changed. A flagged entry also shows a warning and its
      reason (see 7). **C**
   5. **How will the architect jump from an entry to the change?** Clicking an entry goes to the
      map level that holds the item, with it highlighted, the way picking a View → Find result does
      today. A removed item can be jumped to, since it's still drawn. For a line, the jump goes the
      same way to the line's source item, highlighting it (OQ11). **B** (the jump exists for Find)
   6. **How will an agent see the list?** With an existing read run under the plan (OQ21), which
      lists the same entries in the same tree, each with its `planStatus`, what changed, and any flag. **C**
5. **How will the plan's changes show on the desktop map?**
   1. **Where?** In their proper place at every level, as if they already existed. Removed items
      stay on the map; moved items show in their new place. **C**
   2. **What colors?** New boxes green, removed red, and modified, renamed and moved yellow (OQ6).
      In-scope boxes use a darker shade and outside-scope boxes a lighter shade, the same way owned
      boxes use dark and light blue today. Unchanged boxes keep their usual color. **B** (box
      coloring exists)
   3. **And boxes the system doesn't own (external systems, external packages)?** Their fill stays
      gray and their border takes the plan-status color, with the same dark and light rule. **B**
   4. **And lines?** A changed line takes its plan-status color too. A rolled-up line is green if
      every change in it is new, red if every change is removed, and yellow for any other mix that
      includes a change; its breakdown shows each link's status (OQ12). **B**
   5. **What about the open system's own box in the world view?** It's a box like any other: it's
      "modified" whenever the plan changes anything inside it (OQ7). **B**
   6. **Will Find include planned items?** Yes; new items can be found, and each result shows its
      plan status as a color and label (OQ13). **B**
   7. **How are flagged changes shown?** See 7. **C**
6. **How will an agent see the plan's changes in the rest of the command-line app?**
   1. **Which commands?** Every command that reads the system (such as `system show`,
      `component list`, `build-unit list`, `external-system list`, `link list`, `map show`, `find`)
      takes the plan option, and then shows the plan's changes (OQ3). Without a plan (no option,
      no environment variable, or `--no-plan`), it shows the actual state as today. **B**
   2. **Which changes does a read include?** Only those that belong in what that read shows. A read
      of one scope includes only the changed items that would show in that scope's view; changes
      elsewhere that don't touch it are left out. **B**
   3. **How is each item marked?** Every item under a plan, box or line, carries `planStatus`: a
      list of its statuses, such as `["new"]`, `["removed"]`, `["unchanged"]`, or
      `["renamed", "moved"]` (OQ6, OQ14, OQ20). `"new"`, `"removed"` and `"unchanged"` are always
      on their own; `"modified"`, `"renamed"` and `"moved"` can come together.
      Removed items are still listed. A flagged item also carries a `planProblem` saying what's
      wrong (OQ19). **B**
   4. **Is this written up for agents?** Yes: the command-line app's own help (`describe`, `man`)
      and its command reference cover the plan option and its environment variable, `--no-plan`,
      `planId`, `planStatus` and `planProblem`. **B**
7. **What happens when the actual state changes under a plan?** A plan change that no longer lines
   up with the actual state is **flagged**, for the planner to fix by hand (OQ15). For example: an
   item the plan modifies, renames, moves or removes was removed outside the plan, or the box a new
   item was added into is gone. **C**
   1. **How is it shown?** A warning icon and a reason on its change-list entry, and on its box or
      line on the map when it can still be drawn. In the command-line app, the item carries
      `planProblem` with the reason (OQ19). **C**
   2. **How is it fixed?** The planner edits the change so it lines up again, or reverts it (see
      3.5). Nothing in a plan changes on its own. **C**
   3. **When is it checked?** Whenever a plan is opened or read, so it reflects the actual state
      at that moment. **C**
8. **How will a plan be deleted?** In the desktop, from a menu item (such as **Plan → Delete
   Plan…**), which deletes the **open** plan (it's off with no plan open), after asking. Once
   confirmed, the plan is deleted from the system folder straight away, without waiting for File →
   Save, and its unsaved changes go with it; it doesn't ask to save them first (OQ26). In the
   command-line app, with an option on an existing command (OQ21). Deleting a plan needs the edit
   lock and doesn't touch the actual state or other plans (OQ16). **C**

## Domain model

### Concepts

| Concept | Status |
|---|---|
| Architect (desktop user, planner or reviewer) | documented as the product's user |
| Agent (command-line user, planner or reviewer) | documented as a user of the command-line app (request 009) |
| Plan | **new** |
| Plan Change (with its plan status and flag) | **new** |
| Change list | not a concept: the desktop's side panel and the command-line read of a plan's changes |
| Plan option | not a concept: how a command-line command says which plan it runs under |
| Palette | not a concept: the desktop's way to add items while planning |
| System | documented |
| Actual State | documented |
| System Folder | documented |
| Edit Lock | documented |
| Component | documented |
| Build Unit | documented |
| External System | documented |
| External Package | documented |
| Namespace | documented |
| Code Folder | documented |
| Code File | documented |
| Type | documented |
| Member | documented |
| Integration (line) | documented |
| Integration Pattern | documented (not changed by plans) |
| Source / Target Integration Point | documented (not changed by plans) |
| Language Adapter | documented (supplies the extra details a code item can have) |

### Behavior

**Start, edit and delete a plan** (1, 8)
- Relationships: a planner creates a Plan for the open System; the Plan is kept in the System
  Folder as a difference from the Actual State.
- Policies: a plan needs an ID (usual ID rules, unique among the folder's plans) and a title; a
  description and links are optional; created and updated dates are set by the product and can't
  be changed by hand. There's no author. Starting, editing or deleting a plan changes the system,
  so **only** the app holding the Edit Lock can do it. Plans are independent; one can't build on
  another. Deleting a plan **never** touches the Actual State or other plans. The desktop asks
  before deleting, deletes **only** the open plan, and deletes it from the folder straight away,
  dropping its unsaved changes without asking to save them.
- Events: **when** an architect starts a plan in the desktop, it opens straight away. **When** an
  agent starts one, it's saved straight away. **When** a plan changes, its updated date changes.

**Open a plan** (2)
- Relationships: an architect opens one Plan of the System; an agent runs each command under one
  Plan, named by the plan option or, failing that, the environment variable.
- Policies: **at most one** plan is open in the desktop at a time. **Whenever** the plan on screen
  is about to change (open, start, close), and there's unsaved work, the desktop first asks Save /
  Discard / Cancel. Opening or reading a plan never needs the Edit Lock. **If** no plan is open, changes go to the Actual State as today. In the
  command-line app, the plan option wins over the environment variable, and `--no-plan` ignores
  the variable. **Every** answer given under a plan, success or failure, carries the plan's
  `planId` at its root; answers given without a plan don't. **If** the named plan doesn't exist,
  the command is refused. Plan-level actions are options on existing commands; there's **no** plan
  command group.
- Events: **when** a plan is opened, the map shows the Actual State with the plan's changes in
  place, and the plan's title shows in the window title and the change panel. **When** it's
  closed, the map shows the Actual State again.

**Change things within a plan** (3)
- Relationships: a Plan has many Plan Changes. Each Plan Change adds, removes, modifies, renames
  or moves one Component, Build Unit, External System, External Package, Integration, Namespace,
  Code Folder, Code File, Type or Member. The Language Adapter says which extra details a code
  item can have.
- Policies: **while** a plan is open, changes go into the plan, not the Actual State. Integration
  Patterns and Integration Points **can't** be planned. Code items, external packages and lines
  found in the code, which **only** come from the code in the Actual State, **can** be changed by
  hand in a plan. A planned item needs **only** a name. The palette is shown **only** while a plan
  is open. An item not in the Actual State is "new", and stays new however it's edited; removing a
  new item takes it out of the plan. An existing item the plan takes away is "removed", with
  everything inside it. An existing item whose name or ID changes is "renamed"; one put somewhere
  else is "moved"; one whose other details change, or that holds a change at any depth, is
  "modified". An existing item can be renamed, moved and modified at once, and then has each of
  those statuses; "new" and "removed" are always on their own.
- Events: **when** the desktop saves, plan changes reach the System Folder; the command-line app
  saves each change straight away.

**Revert a change** (3.5)
- Relationships: a planner drops a Plan Change from its Plan.
- Policies: the item goes back to how it is in the Actual State. **If** the box is "modified"
  because of changes inside it, every change inside it is reverted too; the desktop asks first,
  saying how many changes will be dropped. **Only** the app holding the Edit Lock can revert.

**List a plan's changes** (4)
- Relationships: a Plan lists its Plan Changes as a tree that follows the map.
- Policies: **every** change is listed, down to types; member changes **never** show on their own,
  only as their type being "modified"; a removed box's contents aren't listed. Each entry shows
  its plan status as a label and color, what changed for a rename or move, and any flag.
- Events: **when** an architect clicks an entry, the map jumps to the level holding the item (for a
  line, its source item), with it highlighted.

**Show the plan on the map** (5)
- Relationships: each box or line with a Plan Change is drawn in its place, colored by its plan
  status.
- Policies: green for new, red for removed, yellow for modified, renamed and moved; darker in
  scope, lighter outside scope. **If** the box isn't owned (External System, External Package),
  the fill stays gray and only the border is colored. A rolled-up line is green **only if** every
  change in it is new, red **only if** every change is removed, and yellow otherwise. Unchanged
  items keep their usual look. Removed items stay drawn; moved items show in their new place. Find
  includes planned items and shows their status.

**Show the plan in command-line reads** (6)
- Relationships: every read of the System, **when** run under a Plan, includes that plan's changes
  that belong in what it shows.
- Policies: **every** item under a plan carries `planStatus`, a list of its statuses ("new",
  "removed", "modified", "renamed", "moved" or "unchanged"; only the last three changes can come
  together); a flagged one also carries `planProblem`. **If** no plan is
  given (no option, no environment variable, or `--no-plan`), the read shows the Actual State as today. Changes that don't touch the scope being read
  are left out.

**Flag changes that no longer line up** (7)
- Relationships: a Plan Change depends on items in the Actual State (the item it changes, or the
  box a new item goes into).
- Policies: **if** an item a change depends on was changed or removed outside the plan so the
  change no longer lines up, the change is flagged with a reason. The planner fixes it by editing
  or reverting; nothing in a plan changes on its own.
- Events: **whenever** a plan is opened or read, its changes are checked against the Actual State.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Plan (`Planning`): a named set of proposed changes to one system, with an ID, a title, an optional description and links, and created and updated dates, kept in its system folder as a difference from its actual state, which a planner starts, changes and deletes and a reviewer opens to see the system as if the changes were built. | 1, 2, 8 | `/mich-docs-init-domain-concept "Plan" Planning` |
| Adds | Plan Change (`Planning`): one thing a plan adds, removes, modifies, renames or moves on the map (a box or a line), marked by its plan status ("new" or "removed", or any of "modified", "renamed" and "moved" together), shown in that status's color on the map and in the plan's change list, and flagged when it no longer lines up with the actual state. | 3, 4, 5, 6, 7 | `/mich-docs-init-domain-concept "Plan Change" Planning` |
| Redefines | Actual State | 2.6, 3.1, 7 | See below. |
| Redefines | System | 5.2, 5.5 | See below. |
| Redefines | System Folder | 1.5 | See below. |
| Redefines | Component | 3.2, 5.2 | See below. |
| Redefines | Build Unit | 3.2, 5.2 | See below. |
| Redefines | External System | 3.2, 5.3 | See below. |
| Redefines | External Package | 3.1, 5.3 | See below. |
| Redefines | Integration | 3.1, 3.2.4, 5.4 | See below. |
| Redefines | Namespace, Code Folder, Code File, Type, Member | 3.1, 3.2, 3.4, 5.2 | See below. |

`Planning` is a new domain area; the first init creates its folder and its entry in `README.md`.
Plan status and flags are part of Plan Change, not their own concepts.

**Actual State** (`map/actual-state.md`):
- **Concept doc**: the rule "Generated contents come only from the code and can't be changed by
  hand in the actual state." adds "; a plan can add, change and remove them". The rule "After a
  refresh, plan changes that no longer line up … (Product decision; refreshing and plans aren't
  built yet.)" becomes "After a refresh, or a change made by hand outside a plan, plan changes
  that no longer line up with the actual state are flagged for the user to fix by hand. After a
  refresh, plan changes the code now matches are marked "built". (Product decision; refreshing
  isn't built yet.)". Add: "While a plan is open, changes go into the plan, not the actual state;
  with no plan open, they go into the actual state."
- **Related**: "**is the base of** Plan — … plans come in a later request" becomes "**is the base
  of** [Plan](../planning/plan.md) — each plan is stored as a difference from the actual state".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow to Plan is added with its init.

**System** (`map/system.md`):
- **Concept doc**: the color rule adds: "While a plan is open, a box the plan changes is drawn
  green (new), red (removed) or yellow (modified, renamed or moved) instead, darker in scope and
  lighter outside it. The open system's box is modified whenever the plan changes anything inside
  it."
- **Related**: "**has many** Plan — … added by a later request" becomes "**has many**
  [Plan](../planning/plan.md) — planned changes, kept as a difference from the actual state".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow to Plan is added with its init.

**System Folder** (`storage/system-folder.md`):
- **Concept doc**: no change to the description (it already holds plans).
- **Related**: "**holds many** Plan — … plans come in a later request" becomes "**holds many**
  [Plan](../planning/plan.md) — each as a difference from the actual state".
- **`README.md`**: no change.
- **`ontology.ttl`**: no change to the class; the arrow to Plan is added with its init.

**Component** (`map/component.md`) and **Build Unit** (`map/build-unit.md`):
- **Concept doc**: **Rules** add: "A plan can add, change, rename, move or remove one; while the
  plan is open, it's drawn green, yellow or red instead of blue, and it's modified whenever the
  plan changes anything inside it." Build Unit's rule "A build unit's contents come only from its
  code; they can't be added, changed or removed by hand." adds "outside a plan".
- **Related**: add "**is part of** [Plan](../planning/plan.md) — when added in a plan" and
  "**is changed by** [Plan Change](../planning/plan-change.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: the arrows are added with the Plan Change init.

**External System** (`map/external-system.md`):
- **Concept doc**: **Rules** add: "A plan can add, change, rename or remove one. While the plan is
  open, one the plan changes keeps its gray fill and takes a green, yellow or red border."
- **Related**: add "**is part of** [Plan](../planning/plan.md) — when added in a plan" and
  "**is changed by** [Plan Change](../planning/plan-change.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: the arrows are added with the Plan Change init.

**External Package** (`map/external-package.md`):
- **Concept doc**: the rule "An external package comes only from the code; it can't be added,
  changed or removed by hand." adds "outside a plan. A plan can add, change or remove one, with the
  types and members of it the code will touch." **Rules** add: "While a plan is open, one the plan
  changes keeps its gray fill and takes a green, yellow or red border."
- **Related**: add "**is part of** [Plan](../planning/plan.md) — when added in a plan" and
  "**is changed by** [Plan Change](../planning/plan-change.md)".
- **`README.md`**: the entry becomes "… one per package and version, shown in gray with only the
  types and members the system's code touches, or a plan says it will."
- **`ontology.ttl`**: the arrows are added with the Plan Change init.

**Integration** (`integration/integration.md`):
- **Concept doc**: **Rules** add: "A plan can add or remove a link, including a "calls",
  "inherits" or "implements" link; while the plan is open, a changed line is drawn green, yellow
  or red, and a rolled-up line is green only if every change in it is new, red only if every change
  is removed, and yellow otherwise." The rule "Links found in the code come only from the code,
  can't be made or removed by hand…" adds "outside a plan".
- **Related**: add "**is part of** [Plan](../planning/plan.md) — when made in a plan" and "**is
  changed by** [Plan Change](../planning/plan-change.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: the arrows are added with the Plan Change init.

**Namespace, Code Folder, Code File, Type, Member** (`map/code/*.md`):
- **Concept doc**: each rule "… comes only from the code; it can't be added, (changed/renamed) or
  removed by hand." adds "outside a plan. A plan can add, change, rename, move or remove one,
  needing only a name, plus any extra details its language has." Namespace, Code Folder, Code File
  and Type add: "It's modified in a plan whenever the plan changes anything inside it." Member
  adds: "A member's changes are never listed on their own; its type is listed as modified."
- **Related**: add "**is changed by** [Plan Change](../../planning/plan-change.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: the arrows are added with the Plan Change init.

## Non-functional requirements

- **Who may change a plan**: only the app holding the system's edit lock, as for any change
  (starting, editing, reverting and deleting included); reading a plan never needs it (implied by
  the existing edit-lock rules).
- **Changes must stand out**: a reviewer must be able to tell new, removed and changed items apart
  from unchanged ones at a glance, on the map and in the change list, at every level (stated in the
  request, and in the product notes' "what's new or changed must stand out clearly").
- **Review needs only the folder**: a reviewer can open and read a plan from the shared system
  folder alone, without the code (product notes Q22).
- **Agent-readable answers**: command-line answers under a plan keep the command-line app's fixed
  answer shape, adding only `planId` at the root of every answer given under a plan (successes
  and failures), and the `planStatus` and `planProblem` fields on items (from the request's
  `planStatus` property, OQ23 and request 009).
- **No silent work under a plan**: an agent must be able to tell from any single answer whether it
  ran under a plan, and which one, so a forgotten environment variable is noticed quickly
  (OQ23).
- **Nothing lost by accident**: reverting a box with changes inside it, and deleting a plan, ask
  first in the desktop (from OQ16 and OQ17); leaving a plan, or the actual state, with unsaved work
  asks to save first, so no unsaved work sits in a plan that isn't on screen (OQ24, OQ25).

## Open questions

- **OQ1** (1.1, 1.2, 1.3, 1.4): Which plan details come with this request: only an ID, or also the
  title, description, created/updated dates and links from the product notes (G4)? Which are
  required? Can they be edited later?
  - **Answer:** ID and all the product-note (G4) details: ID and title required; description and
    links optional; created and updated dates set automatically. All editable later except the
    dates.
- **OQ2** (2.1, 2.2, 2.6): In the desktop app, how does the architect see which plan is open, and
  can they change the actual state directly while no plan is open?
  - **Answer:** The open plan's title shows in the window title and at the top of the change panel.
    With no plan open, changes go to the actual state as today.
- **OQ3** (2.3, 3.3, 6.1): How does a command-line command say which plan to use: under a
  `plan <planId>` group, or with a plan option on the existing commands?
  - **Answer:** ~~Under `plan <planId>`: change and read commands repeat under the plan group.~~
    Changed by later feedback, to keep the command-line app small: a `--plan <planId>` option on
    the existing commands instead of a plan command group. Left out, it falls back to an
    environment variable (see OQ21 and OQ22).
- **OQ4** (3.1, 3.2.4): Can a plan add, change or remove external packages, integration patterns,
  or integration points? Can it add or remove lines of the kinds found in the code?
  - **Answer:** A plan can also add, change or remove external packages, and add or remove lines of
    the kinds found in the code ("calls", "inherits", "implements"). Integration patterns and
    integration points can't be planned.
- **OQ5** (3.2.1, 3.2.2): How will an architect add, edit and remove code-level items on the map,
  and which details can they give?
  - **Answer:** A toolbar palette of item kinds to drag onto the map, with details edited in a side
    panel (see OQ18).
- **OQ6** (3.4): Is a rename or move shown as "modified", or as its own status?
  - **Answer:** Rename and move get their own plan statuses ("renamed", "moved"), but use the same
    yellow as "modified" in the desktop app. The change entry says what changed, such as
    "OrderService renamed to OrdersService".
- **OQ7** (3.4.2, 5.5): Is a box whose contents change itself marked "modified"?
  - **Answer:** Yes: every box holding a change is "modified" (yellow, listed, and carries
    `planStatus`). Changes ripple up to the system.
- **OQ8** (3.4.3, 4.2): When a plan removes a box, does the change list show only that box, or also
  each item inside it?
  - **Answer:** Only the box gets an entry. Its contents are drawn red on the map and carry
    `planStatus` "removed" in reads, but aren't listed separately.
- **OQ9** (3.5): Can a planner take back a "removed" or "modified" change?
  - **Answer:** Yes: a "Revert change" action on the change-list entry, on the box's menu, and as a
    command-line command drops that change from the plan.
- **OQ10** (4.3): How is the change list arranged?
  - **Answer:** A nested tree that follows the map: system, components, build units, namespaces or
    folders, types; lines and external systems sit under the level they're drawn on.
- **OQ11** (4.5): For a line change, which level does clicking its entry jump to, and what's
  highlighted?
  - **Answer:** It jumps the way Find does for the line's source item, highlighting the source.
- **OQ12** (5.4): How is a rolled-up line drawn when it holds a mix of changed and unchanged links?
  - **Answer:** All new: green; all removed: red; any other mix that includes a change: yellow. Its
    breakdown shows each link's status.
- **OQ13** (5.6): Do Find results show each item's plan status?
  - **Answer:** Yes: desktop results show the status color and label; command-line results carry
    `planStatus`.
- **OQ14** (6.3): Should unchanged items in command-line answers leave out `planStatus`, or carry
  "unchanged"?
  - **Answer:** Every item under a plan carries `planStatus`; unchanged ones say "unchanged".
- **OQ15** (7): What happens to a plan change when the actual state changes under it by hand?
  - **Answer:** Flag it now: such changes are flagged for the planner to fix by hand, as the product
    notes (Q23) say for refreshes.
- **OQ16** (8): Should deleting a plan be part of this request?
  - **Answer:** Yes: Delete Plan in the desktop (after asking) and, in the command-line app, an
    option on an existing command (updated by OQ21).
- **OQ17** (3.5.1, from OQ7 and OQ9): A box can be "modified" only because something inside it
  changed. What does "Revert change" do on such a box?
  - **Answer:** It reverts the box's own changes and every change inside it, after asking, with a
    count of the changes that will be dropped.
- **OQ18** (3.2.1, 3.2.5, from OQ5): What does the toolbar palette hold, and when is it available?
  - **Answer:** Every item kind the current level can hold, including components and build units,
    but only while a plan is open. Outside a plan, components, build units and external systems
    are still added with today's gestures.
- **OQ19** (6.3, 7.1, from OQ15): How is a flagged plan change shown?
  - **Answer:** A warning icon and a reason on the change-list entry, and on the map box or line
    when it can still be drawn. Command-line items carry a `planProblem` text. The planner fixes it
    by editing or reverting.
- **OQ20** (3.4.1, new from OQ6): An existing item can be changed in more than one way in the same
  plan, such as renamed and moved, or renamed and given a new description. What is its one
  `planStatus` then, and what does its change entry say?
  - **Answer:** `planStatus` is a list holding every status that applies, such as
    `["renamed", "moved"]`. The desktop shows yellow either way, and the entry says each thing that
    changed.
- **OQ21** (1.2, 1.4, 2.3.1, 3.5, 4.6, 8, from the new OQ3 answer): With a plan option on the
  existing commands, where do plan-level actions (start, list, show, edit, delete, list changes,
  revert a change) go?
  - **Answer:** Folded into the existing commands; no `plan` command group at all. For example,
    `system show --plan p1` shows the plan's details, `find` and `map show` show its changes, and
    starting, deleting and reverting become options on existing commands. The exact options are
    settled in design.
- **OQ22** (2.3, 6.1, from the environment-variable fallback): When the plan environment variable
  is set, how does an agent run one command against the actual state?
  - **Answer:** With a `--no-plan` option, which ignores the variable for that one command.
- **OQ23** (2.3.3, from feedback): How will an agent notice it's working under a plan, for example
  because it forgot the environment variable is set?
  - **Answer:** Every answer given under a plan carries a `planId` at its root. "Every" includes
    failure answers (such as a change refused by the edit lock, or an unknown plan).
- **OQ24** (2.1, 2.7, from feedback): What happens to unsaved work when the architect leaves a
  plan in the desktop?
  - **Answer:** Any time the architect is about to leave a plan (closing it, opening another,
    starting a new one), the app first asks to save. Deleting is the exception: once confirmed, the
    plan is deleted straight away and its unsaved work goes with it.
- **OQ25** (1.1, 2.1, 2.7, from OQ24): Should opening or starting a plan while looking at the actual
  state, with unsaved changes to it, also ask to save first?
  - **Answer:** Yes, the same question.
- **OQ26** (8, from OQ24): Which plan does Delete Plan… delete?
  - **Answer:** Only the open plan; it's off with no plan open.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** added the Language Adapter to the domain model (3.2.2 relies on it for a
code item's extra details); moved External Package from "only its border changes" to a full
redefine, since plans can now add it (OQ4); took integration points out of the change list (OQ4);
added breakdown 1.4 (editing plan details), 3.5 (revert), 7 (flagging) and 8 (delete) from the
answers; added OQ20, which the "renamed" and "moved" statuses raised, and made `planStatus` a list
everywhere it's described once OQ20 was answered. After the plan-option feedback: replaced every
`plan <planId> …` command with the plan option or an option on an existing command, marked 3.3 as
**B**, added 2.3.1 and 2.3.2 (listing plans, unknown plan), and added OQ21 and OQ22. After the `planId`
feedback: added 2.3.3 and OQ23 (with "all responses" clarified to include failures), and the
matching policy, help coverage and non-functional requirements. After the leaving-a-plan feedback:
added 2.7 and OQ24 to OQ26, and changed 1.1, 2.1, 8, the plan behaviors and "Nothing lost by
accident" to match.
