# Request: Organize the map by architectural shape, with regions

**Source:** reported directly

> As an architect, I want to organize and view nodes through a shape that represents my architecture
> such as an onion in onion architecture or a hexagon in hexagonal architecure or layers in layered
> architecture.
>
> * Follow the UX pattern set fourth in the app already as it comes to interraction with nodes
>   (click+drag, context menus, short cuts, nav menus, highlight for synaptic feedback, loading
>   states, etc.)
>
> **Separate Layer**
>
> * Regions are considered part of a separate layer called the "Architectural Shape View". Toggle
>   this view in the view navigation menu. The state of this toggle is per window, defaulting to the
>   state in the window from which this window gets split (or on otherwise).
>
> **Nuances**
>
> * I can change the organization outside of or as part of a plan.
> * I can can add organizational units called regions that represent the organizational parts of the
>   system (such as a particular layer in layered architecture).
> * regions can be nested inside eachother.
> * I can make connections between regions called "dependends on" and "results in calls to". The
>   depends on connection cannot be recursive.
> * I can place a node (code level, build unit or component) in a region via context menu actions and
>   click and drag.
>   * Moving a parent node into a region effectively moves it's children into the region implicitly.
>   * A region looks similar to a parent node but with a dashed border.
>   * I can set the color of a region which colors the background of the colored part and the border
>     (lighter background, darker foreground).
>     * By default, regions pick a random color, trying to be unique in the current view (just pick
>       random if can't find a unique color).
>     * Color choices are common pastel colors but allow custom color picking via a color wheel and
>       brightness slider.
> * I can move regions around.
> * I can rotate the orientation of a region by an anchor I click and drag (rotating around the
>   center of the region).
> * The position and rotation of regions are saved.
> * Regions can be collapsed and expanded.
> * Nodes inside regions can also be collapsed and expanded.
>
> **CLI**
>
> * The CLI can view and edit regions and their connections to eachother similar to the desktop along
>   with their rotation and position.

**Terms used below**

- **Region**: a named part of the system's architecture, such as the "Domain" layer, that holds
  nodes and other regions.
- **Node**: a component, a build unit, or a code-level item (a namespace, code folder, code file,
  type or member).
- **Placed in** a region: a node the architect put in the region directly.
- **Implicitly in** a region: a node that's in the region only because something it's inside of is.
- **Region connection**: a link between two regions, either "depends on" or "results in calls to".
- **Architectural Shape View**: the layer of the map that shows regions and their connections. Each
  map window turns it on or off.

## Clarified terms

| Term in the request | What it means |
| --- | --- |
| "The depends on connection **cannot** be recursive" | No loops at all, with no exceptions. A region can't depend on itself, and a "depends on" that would lead back to where it started, however long the chain, is refused. This is how "package reference" links work today. The rule is only for "depends on", not for "results in calls to". |

## Breakdown

1. **How will regions get into the system?**
   An architect adds each one by hand, giving it an ID, a name and, if they like, a description,
   with the same rules as other items made by hand (ID format, no blank name, a refusal says why).
   No region is ever made from reading the code. **C**
   1. **How will the architect add one in the desktop app?**
      From the right-click menu on empty map space, or on a region to add one inside it. While a plan
      is open, also by dragging a "Region" entry from the palette, as other kinds of node are added.
      It appears where the architect right-clicked or dropped it. **C**
   2. **How will a region get its shape, such as an onion ring, a hexagon or a layer?**
      **C** — Open: [Q1](#q1).
   3. **How will a region get its first color?**
      The product picks a random one of its pastel colors that no other region in the current view
      has. If they're all taken, it picks any of them at random. The color is then saved, so it
      doesn't change each time the map is drawn. **C**
   4. **How will an ID or name that's already taken be handled?**
      It's refused, saying why. Regions follow the package group rule: both are unique among the
      system's regions, and the name ignores capital letters. **C**

2. **How will the architect see regions on the map?**
   As a box like an open parent node, but with a dashed border, a lighter background and a darker
   border of the same color. Its nodes and nested regions are drawn inside it. **C**
   1. **How will the product decide which map levels a region is shown on?**
      Today each map level shows one part of the system: the components, one component's build units,
      or one build unit's code. A layer often cuts across those. **C** — Open: [Q2](#q2).
   2. **How will a region be drawn when its nodes sit inside different parent boxes?**
      **C** — Open: [Q3](#q3).
   3. **How will the size of a region be decided?**
      **C** — Open: [Q4](#q4).
   4. **How will an empty region be shown?**
      As an empty box that nodes can be dropped on. **C**
   5. **How will the architect open a region as a place of its own (in its own tab or window)?**
      **C** — Open: [Q5](#q5).

3. **How will the architect turn the Architectural Shape View on and off?**
   With a check item, **Architectural Shape View**, in the View menu. **C**
   1. **How will each window get its starting state?**
      A window split off from another copies that window's state, as it does with every other View
      choice today. Any other window starts with it on, including each new run of the app. **B**
   2. **How will the map look when it's off?**
      As it does today: no regions, no region connections, and nodes back in their usual parent boxes.
      Nothing about the regions is changed or lost. Turning it on or off is never unsaved work. **C**
   3. **How will plan changes to regions show while it's off?**
      **C** — Open: [Q6](#q6).

4. **How will a node get into a region?**
   The architect places it there, outside or as part of a plan. **C**
   1. **How will the architect place one from the menu?**
      With **Move to Region…** in the right-click menu of one or more selected nodes, picking from
      the system's regions, the way Move to Component… works. **C**
   2. **How will the architect place one by dragging?**
      By dropping the node, with any others selected, on the region. While the drag is over a region
      that would take it, the region is highlighted; one that wouldn't is shown as not allowed. With
      nested regions, the innermost one under the pointer takes it. **C**
   3. **How will dragging into a region affect where the node belongs in the system?**
      It doesn't. A build unit placed in a region stays in its component, and a type stays in its
      namespace. Only dropping it on another component still moves it there, as today. **C**
   4. **How will what's inside the node be handled?**
      It's implicitly in the same region, including things added or found in the code later. **C**
   5. **How will a node be kept from being in two places?**
      **C** — Open: [Q7](#q7).
   6. **How will external systems, external packages and package groups be handled?**
      The request names only code-level items, build units and components. **C** — Open:
      [Q8](#q8).
   7. **How will the architect take a node out of a region?**
      By dragging it out of the region's box, or with **Remove from Region** in its menu. The node
      itself is kept. This is how packages leave a package group today. **C**
   8. **How will placements keep up when nodes change?**
      A placement follows its node when the node is renamed or moved, and goes when the node is
      removed. When a refresh finds a code-level item is gone from the code, its placement goes too.
      The region stays, even if that empties it. **C**

5. **How will regions be nested?**
   By adding one inside another, dragging one into another, or picking **Move to Region…** in its
   menu. Dragging it out takes it out. Any depth is allowed. **C**
   1. **How will nesting be kept from going in circles?**
      A region can't be put inside itself or inside a region nested in it. That's refused, saying
      why. **C**
   2. **How will nested regions act when the outer one moves or rotates?**
      They, and every node inside, go with it. **C**

6. **How will the architect connect regions?**
   The same way other links are made: hover over a region, then drag or click from one of its
   connection icons to another region. The line has an arrowhead and carries its connection's name.
   It's removed from its right-click menu, or by selecting it and pressing Delete. **C**
   1. **How will the two kinds differ?**
      "Depends on" says the first region relies on the second. "Results in calls to" says that using
      the first ends up calling the second when the system runs, which can point the opposite way.
      The same two regions can have both. Between two regions there's at most one of each kind in each
      direction, as with links today. **C**
   2. **How will loops be handled?**
      A "depends on" that would make a loop is refused with today's message, "This would make a
      loop." "Results in calls to" may loop. **C** — Answered:
      [clarified terms](#clarified-terms).
   3. **How will a region be connected to one it's inside of, or that's inside it?**
      **C** — Open: [Q9](#q9).
   4. **How will region connections relate to links found in the code?**
      They're made only by hand. Reading the code never adds, changes or removes one, and the
      product doesn't check them against the code. **C**

7. **How will the architect set a region's color?**
   With **Color…** in the region's menu, and in its Edit dialog. It offers the common pastel colors,
   and a custom choice with a color wheel and a brightness slider. **C**
   1. **How will one color give both the background and the border?**
      The architect picks one color. The product draws a lighter tone of it behind the region and a
      darker tone as its border. **C**
   2. **How will the region's color work with a plan's colors?**
      The region keeps its own background and its border takes the plan color (green, yellow or
      red), as a package group does today. The border stays dashed. **C**
   3. **How will the color affect the nodes inside?**
      It doesn't. They keep their usual colors. **C**

8. **How will the architect move a region?**
   By dragging it, as with any box. Everything inside goes with it, and lines follow. **C**
   1. **How will its position be saved?**
      With the system, so everyone who gets the system sees the same arrangement. This is new:
      today no box position is ever saved. Since it's saved with the system, moving a region is
      unsaved work and needs the edit lock, and every window shows the region in the same spot.
      **C**
   2. **How will positions work if a region is shown on more than one level?**
      **C** — Open: [Q10](#q10).
   3. **How will the positions of nodes inside a region be handled?**
      The request saves only the position and rotation of regions. **C** — Open: [Q11](#q11).
   4. **How will View → Reset Layout treat regions?**
      **B** — Open: [Q12](#q12).

9. **How will the architect rotate a region?**
   A selected region shows an anchor. Dragging it turns the region around its own center, following
   the pointer. The angle is saved with the system, like its position. **C**
   1. **How will what's inside look when a region is rotated?**
      **C** — Open: [Q13](#q13).

10. **How will the architect collapse and expand?**
    With the same +/− toggle and menu items other boxes have, for regions and for the nodes inside
    them. Each window keeps its own, never saved, as today. A region starts expanded. **B**
    1. **How will lines to nodes inside a collapsed region be drawn?**
       They end at the region, as they do at any closed box today. **B** — Open, for what those lines
       are called: [Q14](#q14).

11. **How will the architect change or remove a region?**
    With Edit, Rename and Remove in its menu, and Delete or Backspace when it's selected. **C**
    1. **How will what's inside a removed region be handled?**
       **C** — Open: [Q15](#q15).
    2. **How will its connections be handled?**
       They're removed with it. Changing its ID or name keeps them. **C**

12. **How will the rest of the map's features work with regions?**
    As they do for other nodes: Find finds a region by name, Ctrl+drag selects it, Hide hides it,
    and a plan's comments can be put on a region or a region connection. **B**

13. **How will regions be changed as part of a plan?**
    While a plan is open, every change to regions, their placements, nesting and connections goes
    into the plan. With no plan open, it goes into the actual state. **B**
    1. **How will the changes be shown?**
       Added, removed, modified, renamed and moved regions and connections take their plan status
       color and are listed in the plan's change list. Each can be taken back with Revert Change.
       **B**
    2. **How will placing a node in a region show?**
       The region is modified. The node isn't marked as changed, since nothing about it is built
       differently. **C**
    3. **How will moving, rotating or recoloring a region show?**
       **C** — Open: [Q16](#q16).
    4. **How will a change that no longer lines up be handled?**
       It's flagged with a reason and left out of the planned view, as any plan change is today; for
       example, when the region or the node has since been removed. **B**
    5. **How will nodes the plan adds be placed?**
       Like any other, but only in that plan. **C**

14. **How will regions be saved?**
    Outside a plan, they're part of the actual state and saved at File → Save. In a plan, they're
    saved with the plan. Both follow the edit lock, and a failed save changes nothing, as today.
    **B**
    1. **How will placements of code-level items be saved when a system's code artifacts are kept on
       each machine only?**
       **C** — Open: [Q17](#q17).

15. **How will the command-line app show regions?**
    It lists the regions and shows one: its ID, name, description, color, position, rotation, the
    region it's in, the regions and nodes placed in it, and its connections. Under a named plan it
    also gives each one's plan status. **C**
    1. **How will the command-line app's view of a map level include regions?**
       It lists the regions and region connections shown on that level. The Architectural Shape View
       belongs to windows, so it doesn't apply here. **B**

16. **How will the command-line app change regions?**
    It can add, edit, remove and revert a region; set its color, position and rotation; nest it or
    take it out; place nodes in it or take them out; and add, remove and revert region connections.
    The same rules and refusals apply, it works with or without a plan, and it saves straight away.
    **C**
    1. **How will a region added there get a color and position when none is given?**
       The color is picked as in 1.3, from those not used by other regions where it will be shown. The
       position is left to the automatic layout until someone moves the region. **C**

## Domain model

### Concepts

| Concept | Status |
| --- | --- |
| Region | **new** |
| Architectural Shape View | **new** |
| System | documented |
| Component | documented |
| Build Unit | documented |
| Namespace, Code Folder, Code File, Type, Member | documented |
| Integration | documented (a region connection is one) |
| Integration Pattern | documented ("depends on" and "results in calls to" are two more) |
| Source Integration Point, Target Integration Point | documented (regions get their own) |
| Actual State | documented |
| Plan, Plan Change | documented |
| Comment | documented |
| Map Window | documented |
| Edit Lock, System Folder, Plan File | documented |
| External System, External Package, Package Group | documented (whether regions can hold them is [Q8](#q8)) |

A region's color, position, rotation and shape are its details, not concepts of their own.

### Behavior

**Add, change or remove a region** (1, 7, 11)
- Relationships: an architect or agent adds a region *to* a system. It has an ID, a name, an
  optional description, a color, a position and a rotation.
- Policies: the ID and name must be unique among the system's regions. If no color is given, a
  pastel color unused in the current view is picked, or any pastel if none is free. Regions never
  come from the code.
- Events: when a region is removed, its connections go with it.

**Place a node in a region** (4)
- Relationships: an architect moves a node *into* a region, or *from* one region *to* another.
  What's inside the node is implicitly in the region too.
- Policies: only components, build units and code-level items can be placed. Placing never changes
  the component, namespace or other parent the node belongs to.
- Events: when a node is renamed or moved, its placement follows. When it's removed, or a refresh
  finds it gone from the code, its placement goes.

**Nest regions** (5)
- Relationships: a region is *inside* at most one other region and can hold many.
- Policies: a region can't be inside itself, directly or through others.
- Events: when an outer region moves or rotates, everything inside goes with it.

**Connect regions** (6)
- Relationships: a region connection starts *at* one region, ends *at* another, and follows one of
  two patterns.
- Policies: "depends on" can't make a loop of any length; "results in calls to" can. There's at most
  one of each kind each way between two regions. Region connections are only made by hand.
- Events: when either region is removed, the connection is removed.

**Arrange regions** (8, 9)
- Relationships: an architect moves a region on the map, or turns it around its center.
- Policies: a region's position and rotation are saved with the system; only the app holding the
  edit lock may change them.
- Events: when the architect drags the region or its anchor, it follows the pointer.

**View regions** (2, 3, 10)
- Relationships: a map window shows regions *through* its Architectural Shape View.
- Policies: if the view is off, no region or region connection is shown. Collapsed and expanded
  boxes and the on/off state belong to the window and are never saved.
- Events: when a window is split off, it copies the state; any other window starts with it on.

**Plan region changes** (13, 14)
- Relationships: a plan holds changes *to* regions, their placements and their connections.
- Policies: if a plan is open, changes go into it; otherwise they go into the actual state. A region
  a plan places a node into is modified; the node isn't.
- Events: when a plan is opened or read, its region changes are checked against the actual state.

**View and change regions from the command-line app** (15, 16)
- Relationships: an agent lists, shows and changes regions and their connections.
- Policies: the same rules as the desktop app. The Architectural Shape View doesn't apply.
- Events: when a command runs, its change is saved straight away.

## Domain changes

Answers to the open questions may change these.

### Adds

- **Region** (`Map`) — a named part of a system's architecture, such as a layer, that an architect or
  agent adds by hand to hold nodes and other regions, drawn as a dashed box with its own color and a
  saved position and rotation. From breakdown 1, 2, 4, 5, 8 and 9.
  `/mich-docs-init-domain-concept "Region" Map`
- **Architectural Shape View** (`Workspace`) — the layer of the map that shows regions and their
  connections, turned on or off for each map window. From breakdown 3.
  `/mich-docs-init-domain-concept "Architectural Shape View" Workspace`

### Redefines

For each concept below, relationships to the two new concepts in `ontology.ttl` are added by the
concept skill, once per relationship.

- **Integration** — `integration/integration.md`. From breakdown 6.
  - **Concept doc**:
    - Description: add that a link can also be made by hand between two regions.
    - Rules: change the rule on what both ends can be to include "or both are regions". Add "A link
      between regions is only made by hand, never found in the code or checked against it." Change
      the removal rule to include removing either region. Change "at most one link per pair; two
      systems may have one each way" to include two regions.
    - Related: add **starts at** Region and **ends at** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: add "or between two regions" to its entry.
  - **`ontology.ttl`**: update `:Integration`'s `rdfs:comment` to include links between two regions.

- **Integration Pattern** — `integration/integration-pattern.md`. From breakdown 6.1 and 6.2.
  - **Concept doc**:
    - Description: change "Seven patterns come built in" to nine. Add "depends on" and "results in
      calls to", each pairing its own source and target point between regions, made by hand, and
      rolling up into nothing.
    - Rules: add "'Depends on' blocks loops of any length. 'Results in calls to' doesn't."
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: add the two patterns to the built-in list in its entry.
  - **`ontology.ttl`**: add the two patterns to `:IntegrationPattern`'s `rdfs:comment`.

- **Source Integration Point** — `integration/source-integration-point.md`. From breakdown 6.
  - **Concept doc**:
    - Description and Rules: add one source point for each of the two region patterns, on every
      region automatically and on nothing else. The "depends on" one blocks loops.
    - Related: add **is on** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: add the region points to its entry.
  - **`ontology.ttl`**: update `:SourceIntegrationPoint`'s `rdfs:comment`.

- **Target Integration Point** — `integration/target-integration-point.md`. From breakdown 6.
  - **Concept doc**:
    - Description and Rules: add one target point for each of the two region patterns, on every
      region automatically and on nothing else.
    - Related: add **is on** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: add the region points to its entry.
  - **`ontology.ttl`**: update `:TargetIntegrationPoint`'s `rdfs:comment`.

- **System** — `map/system.md`. From breakdown 1.
  - **Concept doc**:
    - Related: add **has many** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

- **Actual State** — `map/actual-state.md`. From breakdown 13 and 14.
  - **Concept doc**:
    - Description: add regions made by hand, the nodes placed in them and their connections to what
      it's made up of.
    - Rules: add "Regions made outside a plan are part of the actual state, with their positions and
      rotations. A refresh never adds or removes a region."
    - Related: add **has many** Region — the ones made outside a plan.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add regions to `:ActualState`'s `rdfs:comment`.

- **Component**, **Build Unit**, **Namespace**, **Code Folder**, **Code File**, **Type** and
  **Member** — `map/component.md`, `map/build-unit.md`, `map/code/namespace.md`,
  `map/code/code-folder.md`, `map/code/code-file.md`, `map/code/type.md` and `map/code/member.md`.
  From breakdown 4.
  - **Concept doc** (each):
    - Rules: add "It can be placed in a region, outside or in a plan. That never changes the parent
      it belongs to, and everything inside it is implicitly in the region too." Leave out the last
      part for Member, which has nothing below it.
    - Related: add **can be placed in** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to their comments.

- **Plan** — `planning/plan.md`. From breakdown 13.
  - **Concept doc**:
    - Description: add regions to what a planner sketches changes to.
    - Related: add Region to what the plan **holds**.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

- **Plan Change** — `planning/plan-change.md`. From breakdown 13.
  - **Concept doc**:
    - Description: add a region to the kinds of box a change can be about.
    - Rules: add "A region the plan places a node into, or takes one out of, is modified; the node
      isn't." Change the rule on boxes that keep their fill to include regions, which keep their own
      background color and dashed border.
    - Related: add **changes** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

- **Map Window** — `workspace/map-window.md`. From breakdown 3, 8.1 and 10.
  - **Concept doc**:
    - Rules: change "Each window keeps its own View choices (Group Code by Folder included)" to also
      name the Architectural Shape View. Add "A window not split off from another starts with the
      Architectural Shape View on." Change the rule on box positions to add "A region's position and
      rotation are the exception: they're saved with the system and the same in every window."
    - Related: add **has one** Architectural Shape View — its own on/off state, copied to a window
      split off from it.
  - **Related concept docs**: none beyond Architectural Shape View.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

## Non-functional requirements

- **Feels like the rest of the app** (explicit): dragging, right-click menus, shortcuts, menus,
  highlighting and loading states work for regions the way they already do for other nodes.
- **Smooth to move and rotate** (implied by the above, and a standing product rule): a region and
  everything in it follow the pointer as smoothly as dragging a box does today.
- **The same arrangement every time** (explicit, "saved"): a region comes back in the same position,
  at the same rotation, after the system is closed and opened again.
- **Readable colors** (implied by "lighter background, darker foreground"): a region's border and
  name stay readable against its background, whatever color is picked.
- **Both apps can do it** (explicit): an agent using the command-line app can see and change what an
  architect can in the desktop app.

## Open questions

Each has a suggested answer, to make it quick to agree or disagree.

<a id="q1"></a>
**Q1.** (Breakdown 1.2) Can the architect pick a region's shape? The request opens with onions,
hexagons and layers, but then describes a region as looking like a parent node, which is a
rectangle.
- (a) Yes, per region: rectangle, circle or hexagon. Nested circles make an onion. *(suggested)*
- (b) No, regions are always rectangles; nesting and arranging them suggests the shape.
- (c) As (a), plus ready-made starting sets, such as "Onion", that add several regions at once.

> **Answer:**

<a id="q2"></a>
**Q2.** (Breakdown 2.1) Which map levels is a region shown on? This is the biggest question here,
since it decides what the feature feels like.
- (a) A region belongs to the whole system and shows on every level where one of its nodes is shown,
  as package groups do today. An empty one shows on the level it was last changed on. *(suggested)*
- (b) A region belongs to the one level it was added on, and only holds nodes shown there.
- (c) A new system-wide view shows every region with all its nodes, whichever component they're in.

> **Answer:**

<a id="q3"></a>
**Q3.** (Breakdown 2.2) When a region holds nodes from different parent boxes on the same level (such
as types from two namespaces), how is that drawn? A node can only be drawn in one box.
- (a) The node is drawn in its region instead of in its parent box, while the Architectural Shape
  View is on. *(suggested)*
- (b) The node stays in its parent box, and is only marked with its region's color.
- (c) It isn't allowed: a region can only hold nodes with the same parent.

> **Answer:**

<a id="q4"></a>
**Q4.** (Breakdown 2.3) How is a region's size decided?
- (a) It always fits what's inside it, as parent boxes do today. *(suggested)*
- (b) The architect can also resize it by hand, and the size is saved.

> **Answer:**

<a id="q5"></a>
**Q5.** (Breakdown 2.5) Can a region be opened as its own place on the map, by double-click, in a new
tab or in a new window, showing only what's in it?
- (a) Yes, like other nodes that can be opened. *(suggested, since the request asks to follow
  today's patterns)*
- (b) No, only collapsed and expanded.

> **Answer:**

<a id="q6"></a>
**Q6.** (Breakdown 3.3) A plan changes regions while a window's Architectural Shape View is off. Does
that window's change list still show those changes?
- (a) Yes, and picking one turns the view on in that window. *(suggested)*
- (b) Yes, but the view stays off.
- (c) No, they're hidden with the regions.

> **Answer:**

<a id="q7"></a>
**Q7.** (Breakdown 4.5) Can a node be in more than one region, and can something inside a placed node
be placed somewhere else?
- (a) A node is placed in at most one region. Something inside it can be placed in another region,
  and that wins over the implicit one. *(suggested)*
- (b) At most one, and nothing inside a placed node can be placed elsewhere.
- (c) A node can be placed in several regions.

> **Answer:**

<a id="q8"></a>
**Q8.** (Breakdown 4.6) Can external systems, external packages and package groups be placed in
regions too? In a hexagonal architecture, the outside systems are often part of the picture.
- (a) No, only the kinds the request names. *(suggested)*
- (b) Yes, all of them.

> **Answer:**

<a id="q9"></a>
**Q9.** (Breakdown 6.3) Can a region be connected to a region it's inside of, or that's inside it?
- (a) Yes. An onion drawn as nested regions needs it, since each ring depends on the ring inside
  it. *(suggested)*
- (b) No.

> **Answer:**

<a id="q10"></a>
**Q10.** (Breakdown 8.2) If a region shows on several levels ([Q2](#q2) a), is its position saved once
or per level? And its rotation?
- (a) Position per level, since each level shows different contents; rotation once. *(suggested)*
- (b) Both once, the same on every level.
- (c) Both per level.

> **Answer:**

<a id="q11"></a>
**Q11.** (Breakdown 8.3) Are the positions of nodes inside a region saved too?
- (a) No. They're arranged automatically inside the region, and can be dragged for now, as today.
  *(suggested, since the request only saves regions)*
- (b) Yes, for nodes placed in a region.

> **Answer:**

<a id="q12"></a>
**Q12.** (Breakdown 8.4) What does View → Reset Layout do to regions? Today it puts every box back
where the automatic layout wants it, and nothing is lost, since positions aren't saved.
- (a) It leaves regions where they are and only rearranges nodes. A separate item in the region's
  menu resets its position and rotation. *(suggested)*
- (b) It resets regions too, as unsaved work.

> **Answer:**

<a id="q13"></a>
**Q13.** (Breakdown 9.1) When a region is rotated, what happens to what's inside?
- (a) The region's outline and the places of its contents turn, but boxes and text stay upright so
  they're readable. *(suggested)*
- (b) Everything turns, text included.
- (c) Only the outline turns.

> **Answer:**

<a id="q14"></a>
**Q14.** (Breakdown 10.1) When a region is collapsed, links from the code into and out of its nodes
end at the region. How are they shown?
- (a) As a plain line with no pattern name, with today's breakdown of what's in it. That keeps them
  clearly apart from "depends on" and "results in calls to". *(suggested)*
- (b) As "depends on" lines.
- (c) They're hidden while the region is collapsed.

> **Answer:**

<a id="q15"></a>
**Q15.** (Breakdown 11.1) What happens to what's inside a region when it's removed?
- (a) Its nodes and nested regions are kept, and move out to the region around it, if any. No node is
  ever removed from the system. *(suggested, as Ungroup does for package groups)*
- (b) Its nested regions are removed with it, after asking. Its nodes are kept.

> **Answer:**

<a id="q16"></a>
**Q16.** (Breakdown 13.3) While a plan is open, does moving, rotating or recoloring a region count as
a plan change?
- (a) Color, position and rotation are saved in the plan but aren't listed or colored as changes, so
  reviewers see only changes to the architecture. *(suggested)*
- (b) They're plan changes like any other, and make the region modified.
- (c) They always go into the actual state, even while a plan is open.

> **Answer:**

<a id="q17"></a>
**Q17.** (Breakdown 14.1) Request 032 lets a system keep what's read from its code on each machine
only. Where are placements of code-level items saved for such a system?
- (a) Always with the system, so the team shares them. A machine that hasn't read the code yet keeps
  them but can't show those nodes. *(suggested, since they're made by hand)*
- (b) With the code artifacts, on that machine only, as package groups are.

> **Answer:**

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and
  nothing else is.
- [ ] C4 every open question has an answer. Q1 to Q17 have none yet. Run `/mich-clarify-request`.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** the source and target integration points were added to the domain model and
domain changes, since region connections need points to start and end at. Map Window's rule that box
positions are never saved was added to **Domain changes**, because region positions break it.
