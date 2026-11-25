# Request: Add, edit and remove build units in a component

**Source:** reported directly

> I want to add, edit and remove a build unit. The fields I can set for this request are name, id,
> and the code path to the build unit.
>
> When I double click on a component, it drills down into that component and i can see all the
> build units (or an empty canvas if none exist. This action also comes with an item in the
> component's context menu.
> The canvas of a component will operate with a similar pattern to that of the system's canvas.
>
> The context menu for a build unit will have similar actions to the component's context menu but
> will also contain the action to edit the code (call the context menu action "Edit Code" since in
> later requests it will also cover the adapter).

**Absolute terms:**

- "I can see **all** the build units": means every build unit added to that component, without
  exception. Build units shared by several components (shown outside them as modules, U5) are a
  later request.
- "an empty canvas if **none** exist": the component's level shows no boxes, but shows a short hint
  telling the architect how to add a build unit.

**Scope:** adding, editing, renaming, changing the code path of, and removing build units by hand
inside a component; drilling down from the System level into a component and back up with
breadcrumbs; the Component level of the map, which works like the System level (right-click menus,
select then Delete or Backspace, drag to move, pan, zoom); and an empty-map hint on both levels. Not
in scope: choosing an adapter, reading a build unit's code into the levels below it, "add from
entry point", modules, search, and refreshing.

**Words used here:**

- **Component level**: the level of the map shown after drilling into a component. It shows that
  component's build units. The request calls it "the canvas of a component".
- **Drill down**: open a component's level from the System level (G3: "double-click an item to
  drill down into it").
- **Breadcrumbs**: a clickable path above the map, such as "Orders system › Billing", showing where
  the architect is and letting them go back up (G3).
- **Code path**: where a build unit's code is, such as a project file or a folder. It's kept as a
  path inside the system's code location (U3).
- **Right-click menu**, **map view**, **box position**, **remove**: as in request 002.

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet.

## Breakdown

1. **How will the architect get into a component to see its build units?**
   By double-clicking the component's box on the System level, or by choosing **Open** in the
   component's right-click menu (OQ7). Either one shows the Component level for that component.
   — **C**
   1. **What does the architect see on the Component level?**
      Every build unit in that component, each as a box (the "all" answer). — **C**
   2. **What does the architect see if the component has no build units?**
      No boxes, and a short hint saying how to add one, such as "Right-click to add a build unit"
      (the "none" answer). — **C**
      1. **Does the empty System level get the same hint?**
         Yes, such as "Right-click to add a component", so both levels match (OQ9). Today the empty
         System level shows nothing. With no system open there's no map, so no hint. — **B**
   3. **How will the architect know which component they're in?**
      Breadcrumbs above the map show the path, such as "Orders system › Billing" (OQ1). On the
      System level they show just the system. They follow renames of the system or component.
      — **C**
   4. **How will the architect get back to the System level?**
      By clicking the system in the breadcrumbs (OQ1). Clicking the level already shown does
      nothing. — **C**
   5. **What does a double-click on a component do today?**
      Nothing beyond selecting it. — **B**
   6. **Where is the map view when the architect drills in, and when they come back out?**
      Drilling into a component starts at the starting view. Coming back to the System level puts
      the view back where it was before drilling in (OQ8). — **C**
   7. **What happens to the level shown when the architect opens another system or starts a new
      one?**
      The new system opens on its System level at the starting view, as in request 002. — **B**
   8. **Does drilling down or coming back up count as unsaved work?**
      No. It changes only what's on screen, not the system, like panning and zooming. — **C**
   9. **What does a double-click on a build unit do?**
      Nothing in this request. The levels below a build unit come from its adapter, which is a
      later request. — **C** (nothing to build)

2. **How will the architect act on the Component level they're looking at?**
   By right-clicking empty space, which opens the right-click menu for that level, as on the System
   level (request 002). It has only **Add build unit**, following the same pattern as the System
   level's menu (request 002, OQ5). — **C**
   1. **How will the architect add a build unit?**
      **Add build unit** opens a dialog for the build unit's ID, name, optional description and
      optional code path. The new box appears where they right-clicked, and stays there while the
      system is open; its position isn't saved (request 002). — **C**
   2. **What happens to the selected build unit when the architect right-clicks empty space?**
      The selection clears, the same as on the System level. — **C**
   3. **Do pan, zoom, dragging boxes and the File shortcuts work on the Component level?**
      Yes, the same as on the System level (the request: "a similar pattern to that of the
      system's canvas"; request 002's "throughout" answer). — **C**

3. **How will a build unit get its ID, name, description and code path?**
   The architect enters them when adding it. — **C**
   1. **Which of them are required?**
      The ID and name are required. The description is optional (OQ3), and so is the code path,
      which can be set later with Edit Code (OQ4). — **C**
   2. **What rules apply to the ID and name?**
      The ID follows the same format as a component's: lowercase letters, digits and hyphens,
      starting with a letter. The ID and name are each unique among the build units of the same
      component; build units in different components may share them (OQ2). As with components,
      names match ignoring capital letters and can't be blank. — **C**
      1. **How will the architect find out an ID or name is taken or not allowed?**
         Adding or editing a build unit that breaks a rule is refused, and the architect is told
         why, as with components. — **C**
   3. **How will the architect set the code path?**
      By typing it or browsing for it. It can point to a file (such as a project file) or a folder
      (OQ4). — **C**
      1. **Where may the code path point?**
         Only inside the system's code location. A path outside it is refused, and the architect
         is told why. It's kept relative to the code location (OQ4, U3). — **C**
      2. **What if the system has no code location yet?**
         The code path can't be set until one is, and the architect is told why. The build unit
         can still be added without a code path (OQ4). — **C**
      3. **Must the file or folder exist?**
         No. Any path inside the code location is accepted. Missing code is flagged later, by
         refresh (OQ4, U6). — **C**
      4. **Can two build units have the same code path?**
         Yes, anywhere in the system (OQ5). — **C**
      5. **How will the code path work on another machine?**
         It's kept relative to the code location, so it works for anyone whose code location
         points at the same code (U3, Q24). With no code location set there, the code path is kept
         as it is. — **C**

4. **How will the architect act on one build unit?**
   By right-clicking its box, which selects it and opens its right-click menu: **Edit**,
   **Rename**, **Edit Code** and **Remove**. — **C**
   1. **How will the architect edit the build unit?**
      **Edit** opens a dialog with all of the build unit's details: ID, name, description and code
      path (OQ6). The same rules as adding apply. — **C**
   2. **How will the architect rename the build unit?**
      **Rename** opens a small dialog with the ID and name, as for a component (request 002). The
      same rules as adding apply. — **C**
   3. **How will the architect change where the build unit's code is?**
      **Edit Code** opens a dialog with just the code path, under the same rules as adding (OQ6).
      The name "Edit Code" is chosen because a later request adds the build unit's adapter to it.
      — **C**
   4. **How will the architect remove the build unit?**
      **Remove** asks first, naming the build unit. Cancel keeps it. — **C**
   5. **Do these changes count as unsaved work?**
      Yes. Adding, editing, renaming, changing the code of, or removing a build unit is unsaved
      work until File → Save, like every change to a system. — **C**

5. **How will the architect remove a build unit with the keyboard?**
   They select it, then press Delete or Backspace, which asks first, as for a component (request
   002). Nothing happens with nothing selected or a dialog open. — **C**

6. **How will build units be kept?**
   As part of the system's actual state in the system folder, with the component they belong to,
   written at File → Save. Opening the system later brings them back. — **C**

7. **What happens to a component's build units when the component changes?**
   1. **When the component is removed?**
      They're removed with it. The question already warns that anything the component owns is
      removed too; build units are now what it owns. — **B**
   2. **When the component's ID changes?**
      Its build units stay with it. — **C**

8. **How will the architect still reach the system's details and code location while in a
   component?**
   The Edit system and Code location buttons stay available; they act on the whole system.
   — **A**

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| Build Unit | new | A part of a component that stands for one unit of code the language builds, such as a .NET project. Added by hand with an ID and name unique in its component, an optional description, and an optional code path. Shown as a box on its component's level. |
| Component | documented | Now holds build units and has its own level of the map, reached by drilling down. |
| System | documented | Holds the components. Shown first in the breadcrumbs. |
| Code Location | documented | Where the system's code is. A build unit's code path must be inside it, and is kept relative to it. |
| Actual State | documented | Build units added outside a plan are part of it. |
| System Folder | documented | Where build units are saved. |
| Code path | part of Build Unit (not its own concept) | Where one build unit's code is, kept relative to the code location. |
| Adapter | mentioned only | Reads a build unit's code. Edit Code will cover it in a later request (U2). Not added here. |
| Module | mentioned only | A build unit shared by several components (U5). Later request. |
| Component level, breadcrumbs, empty-map hint, map view, box position, selection | not concepts (working state) | What's on screen. Never saved. |

**Watch out:** "Edit Code" changes where the build unit's code *is*. It never edits the code
itself. "Drill down" changes the level shown; zooming never does (G3). A build unit's ID and name
are unique only within its component, unlike a component's, which are unique within the system.

### Behavior

**Drill into a component and back (1)**
- Relationships: the architect opens one Component's level from the System level; it shows that
  Component's Build Units. The breadcrumbs show the System, then the Component.
- Policies: **every** Build Unit in the Component is shown. **If** a level has nothing on it, a
  hint shows how to add something. Drilling in or out **never** changes the System.
- Events: when the architect double-clicks a Component's box, or picks **Open** in its menu, its
  level opens at the starting view. When they click the System in the breadcrumbs, the System level
  comes back with the view where it was. When another System opens or a new one starts, its System
  level shows at the starting view.

**Add a build unit (2, 3)**
- Relationships: the architect adds a Build Unit to the Component being viewed; its code path, if
  any, points inside the System's Code Location.
- Policies: ID and name required, each unique **only** within the Component, the ID in the
  component ID format. Description and code path optional. A code path is allowed **only** inside
  the Code Location, and can be set **only if** a Code Location is set. It need not exist, and
  several Build Units may share it. A rule broken is refused and the architect is told why. Added
  outside a plan, it's Actual State.
- Events: when added, its box appears where the architect right-clicked, and the change joins the
  unsaved work.

**Edit, rename, edit code, remove a build unit (4, 5)**
- Relationships: each action acts on the Build Unit right-clicked or selected.
- Policies: the same rules as adding. Edit covers every detail; Rename only ID and name; Edit Code
  only the code path. Remove **always** asks first; Delete and Backspace act **only if** a Build
  Unit is selected and no dialog is open.
- Events: each change joins the unsaved work and reaches the System Folder at the next save.

**Component changes (7)**
- Relationships: a Component owns its Build Units.
- Policies: removing a Component removes its Build Units.
- Events: when the Component is removed, its Build Units go with it; when its ID changes, they
  follow it.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Build Unit (`Map`): a part of a component that stands for one unit of code the language builds, such as a .NET project, added by hand with an ID and name unique in its component, an optional description, and an optional path to its code inside the system's code location. | 3 | `/mich-docs-init-domain-concept "Build Unit" Map` |
| Redefines | Component | 1, 7 | See below. |
| Redefines | Code Location | 3.3 | See below. |

**Component** (`map/component.md`):
- **Concept doc**: the description drops "For now a component is an empty box: build units are
  added to components by a later request" and says instead that a component holds build units,
  and the user double-clicks its box (or picks Open in its right-click menu) to drill down to its
  own level of the map, where its build units are shown. **Rules** add: "Removing a component
  removes its build units." The "anything the component owns" rule stays. **In code** is updated
  by the builder.
- **Related**: "**has many** Build Unit — added by a later request; until then components are
  empty boxes" becomes "**has many** [Build Unit](build-unit.md) — added by hand on the
  component's level of the map; their IDs and names are unique within the component".
- **`README.md`**: "a deployable part of a system, added by hand and shown as a box on the System
  level of the map" becomes "a deployable part of a system, added by hand on the System level of
  the map and drilled into to see its build units".
- **`ontology.ttl`**: the Component → Build Unit arrow is added by the Build Unit init. Update
  Component's `rdfs:comment` to match the new README phrase.

**Code Location** (`storage/code-location.md`):
- **Concept doc**: **Rules** add: "A build unit's code path must be inside the code location, and
  is kept relative to it, so it works on every machine whose code location points at the same
  code. A code path can't be set until the system has a code location."
- **Related**: add "**contains** [Build Unit](../map/build-unit.md) code — each build unit's code
  path is inside it".
- **`README.md`**: no change.
- **`ontology.ttl`**: added with the Build Unit init (an arrow from Build Unit to Code Location),
  so no separate change.

## Non-functional requirements

None are stated outright. These follow clearly from the request and from product decisions already
in context:

- **Same pattern on every level:** the Component level must work like the System level (right-click
  menus, select then Delete or Backspace, drag, pan, zoom, empty-map hint), so the architect learns
  it once. Stated in the request.
- **Shareable folder:** build units saved in the system folder must work on any team member's
  machine, so nothing machine-specific may be saved with them; the code path is kept relative to
  the code location (Q24, U3).
- **Removing is never silent:** every way to remove a build unit asks first (request 002 pattern).
- **Smooth to drill, pan, zoom and drag:** as on the System level (design notes).
- **Runs everywhere:** works the same on Windows, macOS and Linux (D3.3).

## Open questions

- **OQ1** (breakdown 1.3, 1.4): How does the architect see which component they're in, and get
  back to the System level? The product notes plan breadcrumbs (G3). Breadcrumbs in this request,
  or something simpler (a Back item in the right-click menu, Escape, a toolbar button)?
  **Answer:** Breadcrumbs above the map, such as "Orders system › Billing". Clicking the system
  goes back.
- **OQ2** (breakdown 3.2): Does a build unit's ID follow the same format as a component's? Are its
  ID and name unique within its component, or within the whole system?
  **Answer:** Same ID format as a component's. ID and name are each unique within the component
  only.
- **OQ3** (breakdown 3.1): The request lists only ID, name and code path. Confirm a build unit has
  no description.
  **Answer:** It has an optional description, like systems and components.
- **OQ4** (breakdown 3.1, 3.3, 4.3): About the code path:
  - Is it required when adding a build unit, or can it be set later with Edit Code?
    **Answer:** Optional; it can be set later.
  - Does the architect pick it by browsing, typing, or both? Can it be a file, a folder, or either?
    **Answer:** Browse or type; a file or a folder.
  - Must it be inside the system's code location? What happens if no code location is set yet?
    **Answer:** It must be inside the code location and is kept relative to it. With no code
    location set, the code path can't be set; the build unit can still be added without one.
  - Must the file or folder exist when it's set?
    **Answer:** No check. Missing code is flagged later, by refresh.
- **OQ5** (breakdown 3.3.4): Can two build units in the system have the same code path?
  **Answer:** Yes.
- **OQ6** (breakdown 4.1, 4.3): A build unit has no description, so Edit and Rename would hold the
  same fields. Should Edit hold the ID, name and code path (with Edit Code holding just the code
  path), or should the build unit's menu drop Edit and keep Rename, Edit Code and Remove?
  **Answer:** (A description was added by OQ3.) Edit holds everything: ID, name, description and
  code path. Edit Code holds just the code path.
- **OQ7** (breakdown 1): What's the component's right-click menu item for drilling down called (for
  example, "Open", "Show build units", "Drill down")?
  **Answer:** "Open".
- **OQ8** (breakdown 1.6): When the architect drills into a component, does the map view start at
  the starting view? When they come back to the System level, does the view go back to where it
  was before drilling in?
  **Answer:** Yes to both.
- **OQ9** (breakdown 1.2.1): Should the empty System level also show a hint about how to add a
  component, so both levels match?
  **Answer:** Yes.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking (OQ1 to OQ9 answers, 2026-11-25):** The answers added these actions, each
answered by the rules above:
- what the breadcrumbs show on each level and how they follow renames (1.3);
- what level shows when another system opens or a new one starts (1.7);
- where a code path may point, what happens with no code location, whether it must exist, and
  whether two build units may share it (3.3.1 to 3.3.4);
- what the code path looks like on a machine with no code location set (3.3.5).

The answers also brought these updates:
- a description added to the build unit (3, 3.1, 4.1, Build Unit definition);
- the empty System level hint (1.2.1, marked B);
- uniqueness within the component (3.2, Watch out, Component's Related entry);
- the code path rules (Code Location's Rules).

No new open questions came up.

**Fixed while checking (first pass):** Added Code Location to **Domain changes** (C3), since build
units' code paths now sit inside it. Added breakdown 8 so it's clear the system's own buttons still
work while inside a component. Adapter and Module are only mentioned, so they're in the **Domain
model** but not in **Domain changes**.
