# Request: Show the open system in a world view with the external systems it talks to

**Source:** reported directly

> Add a view of the world. This shows the system opened but then will also show the 3rd party
> systems that interract with the current system.
>
> A. I can add, remove and edit 3rd party systems.
> B. Add a built in integration pattern called "calls out to"
>   * Allows a source integration point called "system dependency"
>     - arrow icon
>     - can be added to systems
>     - Goes to a target integration point called "system dependency target"
>       - arrow icon
>       - can be added to systems
>
> Every node in the current system should be colored a color to represent system ownership (let's
> do a very light blue for right now). This is not a Core concept, just an app concept.
> The 3rd party systems will be colored gray.
> 3rd party systems cannot be drilled down into.

**Clarified (2026-11-25):** the request's "3rd party systems" are called **external systems**, and
cover both outside services and systems owned by other teams in the same company (OQ1).

**Absolute terms:**

- "**Every** node in the current system should be colored": every box that belongs to the open
  system, at every level of the map, with no exceptions: the open system's own box in the world
  view, every component and every build unit. Only external systems are gray.
- "3rd party systems **cannot** be drilled down into": not for now. An external system has no level
  below it in this request, but a later request may let users drill into one (for example, to see
  its integration points).

**Scope:** a new world view at the top of the map showing the open system and its external
systems; adding, editing and removing external systems; the built-in "calls out to" pattern and its
two built-in integration points with an arrow icon; linking any two systems in the world view; the
light-blue and gray ownership colors, with the selected, target and not-allowed looks shown as a
border. Not in scope: drilling into an external system, linking a component or build unit to an
external system (OQ11), user-defined patterns or points, adding points to an item by hand, other
teams' system folders, finding external systems or their links from the code, and plans.

**Words used here:**

- **World view**: a new level of the map, above the System level. It shows the open system as one
  box, next to the external systems it interacts with, and the "calls out to" links between them.
  It's called "World" in the path above the map.
- **Open system**: the system open in the app, which the user owns and maps. The request calls it
  "the current system".
- **External system**: a system the open system doesn't own but interacts with, such as a payment
  provider or another team's shipping system. The open system's team describes it by hand; it has
  nothing below it. The request calls it a "3rd party system"; the product notes call it an
  "abstract system" (Q29).
- **Ownership color**: the fill color of a box that shows who owns it. Very light blue for the open
  system and everything in it; gray for external systems. It's only how the app draws boxes. It
  isn't one of a system's details and isn't saved.
- **Calls out to**: a new built-in integration pattern. "A calls out to B" means A calls B.
- **System dependency** / **system dependency target**: its built-in source and target integration
  points, both with an arrow icon, on every system.

**Built-in setup (added to what request 005 built):**

| Kind | Name | Icon | On | Automatic | Blocks loops |
|---|---|---|---|---|---|
| Source point | system dependency | arrow | systems (open and external) | yes | no |
| Target point | system dependency target | arrow | systems (open and external) | yes | — |
| Pattern | calls out to: system dependency → system dependency target | — | — | — | no |

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet.

## Breakdown

1. **How will users see the world view?**
   As a new level at the top of the map, above the System level. It shows the open system as one
   box, every external system as a box, and the "calls out to" links between them. Components and
   build units aren't shown here. — **C**
   1. **How will users get to the world view?**
      Through the path above the map, which now starts with "World": World › system › component.
      Clicking "World" shows the world view. Opening or creating a system still lands on the System
      level, as today (OQ3). — **B**
   2. **How will users go from the world view into the open system?**
      By double-clicking its box, or picking Open in its right-click menu, which shows the System
      level with its components. These are the same gestures users already use to drill into a
      component. — **C**
   3. **How will users arrange the world view?**
      The same way as other levels: dragging boxes, linked boxes laid out in layers, and View →
      Fit to View and Reset Layout. Positions aren't saved. Today this works on the System and
      component levels only. — **B**
   4. **How will users change the open system's details?**
      As today, through Edit system. The open system's box can't be removed from the world view.
      — **A**

2. **How will external systems get into the system?**
   The user adds each one by hand in the world view, from its right-click menu on empty space
   ("Add external system"), or by finishing a link on empty space (6.4). — **C**
   1. **What will the user enter for an external system?**
      An ID, a name and, if they like, a description, like a component (OQ2). — **C**
   2. **How will the product keep external systems valid?**
      The ID follows the same format as a component's: only lowercase letters, digits and hyphens,
      starting with a letter. No two external systems can have the same ID, or the same name
      ignoring capital letters, and none can share the open system's ID or name. The name can't be
      blank. Adding or editing an external system that breaks a rule is refused, and the user is
      told why (OQ2). — **C**
   3. **How will external systems be kept?**
      With the open system, in its system folder, as part of its actual state. They're unsaved
      work until the next File → Save. An external system is the open system's own description of
      it; system folders never refer to each other, so nothing links it to another team's folder.
      — **C**

3. **How will users edit external systems?**
   From its box's right-click menu: Edit (ID, name, description) and Rename, like a component. The
   same rules apply as when adding. Changing its ID or name keeps its links. — **C**

4. **How will users remove external systems?**
   From its box's right-click menu: Remove. It asks first, and the question lists, by pattern, the
   links it will remove. Removing it removes its links, both ways, like removing a build unit
   (OQ10). — **C**

5. **How will systems get the "system dependency" and "system dependency target" points?**
   They come built in to the product, both with an arrow icon. Every system has both automatically,
   the open system and every external system, from the moment it exists, and they can't be removed
   (OQ4). Like the other built-in points, they can't be changed. — **C**
   1. **How will the arrow icon get into the product?**
      It's a new built-in icon, next to the package icon. — **C**
   2. **How will the user know what a system's source point icon is?**
      Hovering over the icon shows its name, as it does for build units today. — **B**

6. **How will the "calls out to" pattern get into the system?**
   It comes built in to the product, pairing "system dependency" → "system dependency target". It
   isn't kept in the system folder and can't be changed, like "package reference". — **C**
   1. **How will the user make a "calls out to" link?**
      By hovering over a system's box in the world view, then dragging or clicking from its
      "system dependency" icon to another system's box: the same gestures as linking build units
      today, with the selected, target and not-allowed looks (8.3). — **B**
   2. **Which systems can be linked to which?**
      Any two different systems: the open system to an external one, an external one to the open
      system, and one external system to another (OQ5). A system can't be linked to itself. — **C**
   3. **Does "calls out to" block loops?**
      No. Neither the pattern nor the "system dependency" point blocks loops, so A → B and B → A
      can both exist, as when a payment provider calls back (OQ6). — **C**
   4. **What happens if the user finishes the link on empty space?**
      "Add external system" opens. When the user finishes it, the new external system is added and
      the link is made to it. Cancelling cancels the link too. This is how linking to empty space
      works for build units today (OQ7). — **C**
   5. **Can the same two systems have the same link twice?**
      No. As today, there's at most one link per source point → target point pair from one item to
      another. A link each way is allowed. — **B**

7. **How will users see "calls out to" links?**
   As a line with an arrowhead from the calling system's box to the box of the system it calls,
   labeled "calls out to", like build unit links today (OQ9). — **B**
   1. **How will users remove a link?**
      As today: from the line's menu, or by selecting it and pressing Delete or Backspace. It doesn't
      ask first. — **B**

8. **How will users tell what the open system owns from what it doesn't?**
   By the ownership color of each box. — **C**
   1. **Which boxes are very light blue?**
      Every box that belongs to the open system, at every level: its box in the world view, every
      component and every build unit. Today component and build unit boxes have no ownership color.
      — **B**
   2. **Which boxes are gray?**
      Every external system's box. — **C**
   3. **How will the selected, target and not-allowed looks show on these colors?**
      As a colored border. The box keeps its ownership color, and the look is drawn around it
      (OQ8). Today these looks change the whole box. — **B**
   4. **Is the ownership color one of a system's details?**
      No. It's only how the app draws boxes. It isn't saved in the system folder and the user can't
      set it. The light blue is for now and may change. — **C**

9. **How will users drill into an external system?**
   They can't, for now. Double-clicking its box does nothing, and its right-click menu has no
   Open. A later request may allow it. — **C**

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| System | documented | The open system. No longer the top of the map: it's one box in the world view, drilled into to see its components. Has the two "system dependency" points and can be the source or target of "calls out to" links. Its boxes are light blue. |
| External System | new (in product notes as "abstract system", not documented) | A system the open system doesn't own but interacts with: an outside service or another team's system. Added, edited and removed by hand in the world view. Has the two "system dependency" points. No levels below it, for now. Gray. |
| Component | documented | Its boxes are light blue. Otherwise unchanged. |
| Build Unit | documented | Its boxes are light blue. Otherwise unchanged. |
| Actual State | documented | Now also holds external systems and the links between systems. |
| System Folder | documented | Where external systems and links between systems are kept. Its rules don't change. |
| Integration | documented | Can now join two systems in the world view, not only two build units in a component. |
| Integration Pattern | documented | Gains a second built-in pattern, "calls out to", which doesn't block loops. |
| Source Integration Point | documented | Gains a built-in point "system dependency", with an arrow icon, on every system, not blocking loops. |
| Target Integration Point | documented | Gains a built-in point "system dependency target", with an arrow icon, on every system. |
| World view | not a concept (a level of the map) | Where systems are shown. Like the System level and a component's level, it's a way of looking at the system, not something the user creates. |
| Ownership color, arrow icon, path above the map, looks | not concepts (display only) | How the app draws things. Never saved. |

**Watch out:** the product notes call these "abstract systems" (Q29), and the request calls them
"3rd party systems". Both mean External System here. It covers other teams' systems in the same
company (J6, "Shipping"), not only outside vendors.

### Behavior

**See the world (1)**
- Relationships: the world view shows the open System and its External Systems, with the
  Integrations between them. The open System's box leads to the System level.
- Policies: External Systems have **no** level below them, for now. The open System's box **can't**
  be removed.
- Events: **when** the user double-clicks the open system's box or picks Open, the System level is
  shown. **When** the user clicks "World" in the path above the map, the world view is shown.
  **When** a system opens or is created, the user lands on the System level.

**Add, edit and remove external systems (2, 3, 4)**
- Relationships: an External System belongs to the open System and is part of its Actual State,
  kept in its System Folder.
- Policies: an External System **needs** an ID and a name. Its ID and name **can't** match another
  External System's or the open System's; it's refused **if** it breaks a rule. Removing one asks
  first, lists its Integrations by pattern, and removes them, both ways. An ID or name change keeps
  its Integrations.
- Events: **when** added, edited or removed, it's unsaved work until the next File → Save.

**Set up the "calls out to" pattern and its points (5, 6)**
- Relationships: "calls out to" pairs the "system dependency" Source Integration Point with the
  "system dependency target" Target Integration Point. Both points are on every System and External
  System.
- Policies: built-in patterns and points **can't** be changed. The points are on **every** system
  automatically and **can't** be removed. "Calls out to" **doesn't** block loops.
- Events: **when** an External System is added, it gets both points.

**Link systems (6, 7)**
- Relationships: an Integration starts from the "system dependency" point on the calling system and
  ends at the "system dependency target" point on the system it calls, following "calls out to".
  Either end can be the open System or an External System.
- Policies: a system **can't** be linked to itself. At most one link per pair from one system to
  another; a link each way is allowed.
- Events: **when** the user activates on another system, the link is made. **When** the user
  activates on empty space, "Add external system" opens; **once** it's finished, the link is made
  to the new system, and **if** it's cancelled, the link is too.

**Show ownership (8)**
- Relationships: every box of the open System, its Components and its Build Units is light blue;
  every External System is gray.
- Policies: the ownership color is **only** how the app draws boxes; it's **not** saved or set by
  the user. The selected, target and not-allowed looks are a border, so the ownership color stays.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | External System (`Map`): a system the open system doesn't own but interacts with, such as an outside service or another team's system, added by hand in the world view and kept with the open system, with nothing below it. | 2, 3, 4, 9 | `/mich-docs-init-domain-concept "External System" Map` |
| Redefines | System | 1, 5, 6, 8 | See below. |
| Redefines | Actual State | 2.3, 6 | See below. |
| Redefines | Integration | 6, 7 | See below. |
| Redefines | Integration Pattern | 6 | See below. |
| Redefines | Source Integration Point | 5, 6.1, 6.3 | See below. |
| Redefines | Target Integration Point | 5 | See below. |

Component and Build Unit only change how their boxes are drawn (light blue, with a border for the
looks), not what they mean, so they aren't domain changes.

**System** (`map/system.md`):
- **Concept doc**: the description's "the top level of the map, made up of components" becomes
  "shown as one box in the world view, the top level of the map, next to the external systems it
  interacts with; drilling into that box shows the System level, made up of components". **Rules**
  add: "A system has the "system dependency" and "system dependency target" points automatically,
  and they can't be removed.", "A system can be the source or target of "calls out to" links.",
  "The open system's box can't be removed from the world view.", "A system's ID and name can't be
  the same as one of its external systems'." and "The open system's box, and every box inside it at
  every level, is drawn light blue to show it's owned by the open system. The color isn't one of
  the system's details and isn't saved." **Watch out**: replace the sentence about abstract systems
  with "Don't confuse the open system with an [External System](external-system.md): an external
  system is the open system's own description of another system it talks to, with nothing below
  it. The product notes call these abstract systems."
- **Related**: add "**has many** [External System](external-system.md) — the systems it interacts
  with", "**has many** [Source Integration Point](../integration/source-integration-point.md) —
  system dependency, automatically", "**has many**
  [Target Integration Point](../integration/target-integration-point.md) — system dependency
  target, automatically", "**is the source of** [Integration](../integration/integration.md) — the
  systems it calls out to" and "**is the target of** [Integration](../integration/integration.md) —
  the systems that call out to it".
- **`README.md`**: "a user-defined system, the top level of the map, set up by hand to plan changes
  against" becomes "a user-defined system, set up by hand to plan changes against, shown as a box in
  the world view and drilled into to see its components".
- **`ontology.ttl`**: update System's `rdfs:comment` to match the new description. Add arrows from
  System to Source Integration Point and to Target Integration Point labeled "has many", and from
  Integration to System labeled "starts at" and "ends at". The arrows to External System are added
  with its init.

**Actual State** (`map/actual-state.md`):
- **Concept doc**: the description's "Today it's made up of the system's components, … and the
  integrations between those build units" adds "its external systems, and the integrations
  between systems". **Rules** add: "External systems added outside a plan are part of the actual
  state."
- **Related**: add "**has many** [External System](external-system.md) — the ones added outside a
  plan".
- **`README.md`**: no change.
- **`ontology.ttl`**: the arrow from Actual State to External System is added with its init.

**Integration** (`integration/integration.md`):
- **Concept doc**: the description becomes "a link the user makes by hand from a source integration
  point on one item to a target integration point on another, following a pattern that pairs the
  two points: between two build units on a component's level, or between two systems (the open
  system or external systems) in the world view". It adds: "A "calls out to" link means the source
  system calls the target system." **Rules**: "Both ends are build units in the same component, and
  they're different build units" becomes "Both ends are build units in the same component, or both
  are systems in the world view, and they're different items." "Removing either build unit, or
  their component, removes the link" adds "or removing either external system".
- **Related**: add "**starts at** [System](../map/system.md)", "**ends at**
  [System](../map/system.md)", "**starts at** [External System](../map/external-system.md)" and
  "**ends at** [External System](../map/external-system.md)".
- **`README.md`**: "from a source integration point on one build unit to a target integration point
  on another" becomes "from a source integration point on one build unit or system to a target
  integration point on another".
- **`ontology.ttl`**: update its `rdfs:comment` to match. The arrows to System are listed under
  System; those to External System are added with its init.

**Integration Pattern** (`integration/integration-pattern.md`):
- **Concept doc**: "Today the only pattern is "package reference"" becomes "Two patterns come built
  in: "package reference", which pairs "package manager" → "package" and "source reference" →
  "source code", and "calls out to", which pairs "system dependency" → "system dependency target"."
  **Rules**: "\"Package reference\" blocks loops." adds "\"Calls out to\" doesn't, so two systems may
  call each other."
- **Related**: no change.
- **`README.md`**: '"package reference" comes built in' becomes '"package reference" and "calls
  out to" come built in'.
- **`ontology.ttl`**: no change.

**Source Integration Point** (`integration/source-integration-point.md`):
- **Concept doc**: the description adds "and "system dependency", with the arrow icon, on every
  system (the open system and every external system) automatically". **Rules**: "Both built-in ones
  are for build units only" becomes ""package manager" and "source reference" are for build units
  only; "system dependency" is for systems." "Both built-in ones block loops" becomes ""package
  manager" and "source reference" block loops; "system dependency" doesn't."
- **Related**: add "**is on** [System](../map/system.md) — system dependency, automatically" and
  "**is on** [External System](../map/external-system.md) — system dependency, automatically".
- **`README.md`**: '"package manager" and "source reference" are on every build unit' adds
  '; "system dependency" is on every system'.
- **`ontology.ttl`**: update its `rdfs:comment` to mention systems. The arrows are listed under
  System and added with External System's init.

**Target Integration Point** (`integration/target-integration-point.md`):
- **Concept doc**: the description adds "and "system dependency target", with the arrow icon, on
  every system automatically". **Rules**: "Both built-in ones are for build units only" becomes
  ""package" and "source code" are for build units only; "system dependency target" is for
  systems." "Its icon shows only while a link is being drawn, on a build unit that can be the
  target" becomes "… on an item that can be the target".
- **Related**: add "**is on** [System](../map/system.md) — system dependency target,
  automatically" and "**is on** [External System](../map/external-system.md) — system dependency
  target, automatically".
- **`README.md`**: '"package" and "source code" are on every build unit' adds '; "system dependency
  target" is on every system'.
- **`ontology.ttl`**: update its `rdfs:comment` to mention systems. The arrows are listed under
  System and added with External System's init.

## Non-functional requirements

None are stated outright. These follow clearly from the request and from product decisions already
in context:

- **Easy to tell apart:** light-blue and gray boxes must be clearly different at a glance, and the
  selected, target and not-allowed borders (request 005) must stay clearly different on both
  colors.
- **Color can change:** the light blue is "for right now", so changing it later must not affect any
  saved system.
- **Shareable folder:** external systems and links between systems saved in the system folder must
  work on any team member's machine.
- **Opening stays fast:** showing the world view doesn't read the code.
- **Runs everywhere:** works the same on Windows, macOS and Linux (D3.3).

## Open questions

- **OQ1** (breakdown 2; domain model): Is "third-party system" the right name? The product notes
  call these "abstract systems" and include systems owned by another team in the same company
  (J6, "Shipping"). Should those be added the same way, under the same name?
  **Answer:** Call it **External System**. It covers both outside services and other teams'
  systems.
- **OQ2** (breakdown 2.1, 2.2, 3): What does an external system have, and what rules apply?
  **Answer:** Like a component: an ID, a name and an optional description. The ID uses the usual
  format. IDs, and names ignoring capital letters, are unique among external systems, and none may
  match the open system's ID or name.
- **OQ3** (breakdown 1, 1.1): When a system is opened (or created), does the user land on the world
  view or on the System level? What is the first step in the path above the map called?
  **Answer:** The System level, as today. The path starts with "World": World › system ›
  component.
- **OQ4** (breakdown 5): Are "system dependency" and "system dependency target" on every system
  automatically, or does the user add them by hand?
  **Answer:** Automatic on every system, the open system and every external system, and they can't
  be removed.
- **OQ5** (breakdown 6.2): Which links are allowed: open system → external, external → open system,
  and external → external?
  **Answer:** Any two different systems.
- **OQ6** (breakdown 6.3): Does "calls out to" block loops?
  **Answer:** No. Loops are allowed.
- **OQ7** (breakdown 6.4): If the user finishes a link on empty space in the world view, what
  happens?
  **Answer:** "Add external system" opens; when finished, the link is made to the new system.
  Cancelling cancels the link. Same as build units today.
- **OQ8** (breakdown 8.3): How do the selected, target and not-allowed looks show on light-blue and
  gray boxes?
  **Answer:** As a border. The box keeps its ownership color.
- **OQ9** (breakdown 7): Does "A calls out to B" mean A calls B, so the arrow points from the caller
  to the system it calls?
  **Answer:** Yes, caller → called.
- **OQ10** (breakdown 4): Does removing an external system ask first and list the links it will
  remove, as removing a build unit does?
  **Answer:** Yes, like a build unit.
- **OQ11** (scope): Linking a component or build unit inside the open system directly to an
  external system is left out. Is that right for this request?
  **Answer:** Yes, leave it out.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking (OQ1 to OQ11, 2026-11-25):**
- Renamed "third-party system" to **External System** everywhere, including the domain change's
  init, and widened it to cover other teams' systems (OQ1).
- Filled in the external system's details and rules (2.1, 2.2), and added that an ID or name change
  keeps its links (3).
- Breakdown 1.1 is now **B**: the path above the map gains a "World" step; opening still lands on
  the System level.
- The two "system dependency" points are automatic on every system (5), and "calls out to" doesn't
  block loops (6.3). Updated **Built-in setup** and the Source Integration Point loop rule to match.
- Linking to empty space adds a new external system (2, 6.4).
- The looks are now a border, so 8.3 is **B** (today they change the whole box).
- Added to System's rules that its ID and name can't match an external system's, the other side of
  OQ2's rule.
- No new open questions came up.
