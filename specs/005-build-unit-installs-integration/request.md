# Request: Connect two build units with a "package reference" integration

**Source:** reported directly

> I want to add an integration between 2 build units. These integrations will have a pattern called
> "installs" which is a pattern that comes built in to the application.
>
> UX: When I hover over a build unit, I see an icon (one that represents adding components together)
> that appears off to the side of the build unit. I can then connect that to another build unit:
> * Click and drag on that icon starts an arrow that I can drag around with the mouse while holding
>   the mouse button down. Activates when I release mouse. Cancels when I press escape.
> * Single click on that icon starts an arrow that I can drag around with the mouse without holding
>   the mouse button down. Activates when I click again. Cancels when I press escape.
> In either case, the build unit I started this off of enters the selected state.
>
> If I am dragging the arrow for connecting build units via "installs" and I hover over another
> build unit, the build unit highlights as a target state (different color than the selection state
> to help differentiate) so I know I can activate the integration between the source build unit
> (the one I started dragging the arrow from) and this build unit. If I activate it here, the
> integration is set between the source build unit and this one.
>
> If I activate the integration in empty space on the canvas, it starts the process of prompting me
> to create a new build unit as if I right clicked and clicked "Add build unit". When I finish adding
> the build unit, the integration is made between the source build unit and this new one. If I
> cancel creating the new build unit, the integration is also cancelled.

**Feedback folded in (2026-11-25):**

> I want to add an integration point on the source. So in this case, that icon you click on the
> source would be an integration point but the source integration point. The target would get the
> target integration point. Each source integration pattern will have a list of source -> target
> integration points (where a single source point type can go to multiple target point types) that
> it can be used with. Patterns, source integration points and target integration points are both
> entities that can stand on their own but the patterns are the thing that makes the integration
> points useful. Each integration point will be configured with the type of node that it can be put
> on. Both the source integration point and the pattern are able to be marked with restricting
> cyclical dependencies. If either is marked as restricting, The whole integration is seen as
> restricting (only one has to be marked).
>
> So the way we set up this feature is that there's a source integration point called "package
> manager" configured with a package icon and configured to be able to be added to build units.
> Then there's a similar target integration point called "package" configured with the same package
> icon and also configured to be able to be added to build units. Then there's a pattern called
> "package reference" that has a source of the "package manager" which can connect that with the
> "package".
>
> Then add another source integration point called "source reference" and a target integration
> point called "source code" that look identical to the "package manager" and "package" integration
> points. Add these 2 as another potential combo for the "package reference" pattern.

This replaces the "installs" pattern from the first draft with the "package reference" pattern and
its four integration points. The hover icon is now a source integration point.

**Absolute terms:**

- "hover over **another build unit**" (implied "any"): not every other build unit. A build unit is
  **not** a valid target if connecting to it would make a loop when loops are blocked, or if the
  source already has the same link to it (OQ4). A loop is checked by following links of the same
  pattern from the target; if they lead back to the source, it's refused.

**Scope:** the built-in "package reference" pattern and its four built-in integration points;
connecting two build units on a component's level from a source point's hover icon, by dragging or
clicking; connecting to a new build unit by activating on empty space; the source, target and
not-allowed looks; refusing loops and repeated links; showing, selecting and removing links;
keeping links with the system. Not in scope: user-defined patterns and integration points, adding
or removing an integration point on an item by hand, integration points on items other than build
units, links between build units of different components, anything on the System level, finding
links from the code, and plans.

**Words used here:**

- **Integration pattern** ("pattern"): describes how two parts of a system work together. It lists
  the source point → target point pairs it connects, and can block loops. The built-in one is
  **package reference**.
- **Source integration point** ("source point"): where a link starts on an item. It has a name, an
  icon, the kinds of map item it can be on, whether it's on those items automatically, and whether
  it blocks loops. Built in: **package manager** and **source reference**.
- **Target integration point** ("target point"): where a link ends on an item. It has a name, an
  icon, the kinds of map item it can be on, and whether it's on those items automatically. Built in:
  **package** and **source code**.
- **Integration** ("link"): a connection the user makes from a source point on one build unit (the
  **source**) to a target point on another (the **target**), following a pattern that pairs those
  two points.
- **Linking**: the moment between starting the arrow from a source point's icon and activating or
  cancelling it. The request calls this "dragging the arrow".
- **Activate**: finish linking, by letting go of the mouse (drag start) or clicking again (click
  start).
- **Target look** and **not-allowed look**: how a build unit looks while the arrow is over it, when
  it can or can't be the target. The target look uses a different color from the selection look.
- **Loop**: a chain of links of one pattern that leads back to where it started (A → B, B → C,
  C → A). The request calls it a cyclical dependency.

**Built-in setup:**

| Kind | Name | Icon | On | Automatic | Blocks loops |
|---|---|---|---|---|---|
| Source point | package manager | package | build units | yes | yes |
| Source point | source reference | package | build units | yes | yes |
| Target point | package | package | build units | yes | — |
| Target point | source code | package | build units | yes | — |
| Pattern | package reference: package manager → package, source reference → source code | — | — | — | yes |

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet.

## Breakdown

1. **How will patterns and integration points get into the system?**
   They come built in to the product, as set out in **Built-in setup**. They aren't kept in the
   system folder (OQ8). — **C**
   1. **How will a pattern know which points it connects?**
      Each pattern lists source point → target point pairs. One source point may pair with several
      target points. "Package reference" pairs package manager → package, and source reference →
      source code. — **C**
   2. **How will the product know a link blocks loops?**
      Both a source point and a pattern can be marked as blocking loops. If either is marked, the
      link blocks loops. In the built-in setup both are marked. — **C**
   3. **How will an integration point know which items it can be on?**
      Each point says which kinds of map item it can be on. All four built-in points are for build
      units only. — **C**
   4. **Can the user see, change or remove the built-in pattern or points?**
      No. They're part of the product and fixed. User-defined patterns and points are a later
      request (OQ8). — **C**
   5. **Does a link have a name or any other details the architect fills in?**
      No. A link is just its source point, target point and pattern, so no dialog opens when it's
      made (OQ7). — **C**

2. **How will a build unit get its integration points?**
   Each point says whether it's on its kinds of item automatically. All four built-in points are,
   so every build unit has all four from the moment it's added, and they can't be removed. — **C**
   1. **How will points that aren't automatic get onto an item?**
      Not needed in this request: every built-in point is automatic. Adding a point by hand comes
      with user-defined points. — **C** (nothing to build)

3. **How will the architect start a link?**
   By hovering over a build unit's box on the component's level. Its source points' icons (two
   package icons: package manager and source reference) appear side by side next to the box.
   Today hovering does nothing. — **C**
   1. **How will the architect tell the two source points apart?**
      Hovering over an icon shows its name in a tooltip. — **C**
   2. **How will the icons stay reachable?**
      They stay shown while the pointer moves from the box to the icons, and go away when the
      pointer leaves both. — **C**
   3. **How will the architect start with a drag?**
      Press on a source point's icon and move. An arrow runs from the build unit to the pointer and
      follows it while the button is held. — **C**
   4. **How will the architect start with a click?**
      Click a source point's icon and let go. The arrow follows the pointer with no button held.
      — **C**
   5. **What happens to the selection when linking starts?**
      The source build unit becomes the selected one, with the selection look it has today. — **B**
      (selection exists today; starting it from the icon is new)
   6. **Can the architect pan and zoom while linking?**
      Yes, the same way as at any other time (OQ12). — **C**

4. **How will the architect know where they can connect to?**
   While linking, a build unit under the pointer shows the target look (a different color from the
   selection look) if it can be the target. Its target point's icon shows only then: only the
   target point that the pattern pairs with the source point linking started from, such as
   "package" for "package manager". Both go back to normal when the pointer leaves. — **C**
   1. **Which build units can be the target?**
      Another build unit on the same level that has a target point the source point pairs with,
      except one refused by 4.1.1 or 4.1.2. With the built-in setup, every other build unit has the
      right target point. — **C**
      1. **How will the product know a target would make a loop?**
         When the link blocks loops, by following that pattern's links (from both of its pairs)
         from the target. If they lead back to the source, the target is refused. Links of other
         patterns don't count. — **C**
      2. **What if the source already has this link to the target?**
         The target is refused. There can be only one link per source point → target point pair
         between the same two build units. A link of the other pair is allowed, so A may have both
         a package manager → package link and a source reference → source code link to B (OQ4).
         — **C**
      3. **How will the architect see that a build unit can't be the target?**
         It shows a not-allowed look with a short reason, such as "This would make a loop" or
         "Already linked" (OQ5). — **C**
   2. **What about the source build unit itself?**
      It can't be its own target. Activating over it, or over its own icons, does nothing, and
      linking carries on (OQ6). — **C**

5. **How will the architect make a link to an existing build unit?**
   By activating while over a build unit that can be the target. The link is made from the source
   point on the source to the paired target point on the target. The arrow stops following the
   pointer and the target look ends. — **C**
   1. **What happens if they activate over a build unit that can't be the target?**
      Linking is cancelled and nothing is made (OQ5). — **C**
   2. **Does making it count as unsaved work?**
      Yes, like every change to a system, until File → Save. — **C**

6. **How will the architect make a link to a new build unit?**
   By activating over empty space. The "Add build unit" dialog opens, the same as from the
   right-click menu, and the new box goes where they activated. — **C**
   1. **What happens when they finish adding the build unit?**
      The build unit is added (with its automatic points) and the link is made to its paired target
      point. Both are unsaved work until File → Save. — **C**
   2. **What happens if the details break a rule (for example, a taken ID)?**
      The dialog refuses and says why, as it does today, and stays open. Linking waits for the
      dialog. — **A** (the dialog's rules exist today)
   3. **What happens if they cancel the dialog?**
      No build unit is added and no link is made. — **C**

7. **How will the architect cancel linking?**
   By pressing Escape, or by right-clicking, clicking a breadcrumb, using any File menu action or
   shortcut, or the window losing focus (OQ12). The arrow goes away, nothing is made, and the
   target look ends. The source stays selected. — **C**

8. **How will the architect see the links that exist?**
   Each link is a line with an arrowhead from the source box to the target box, labeled with its
   pattern's name, "package reference". The line follows the boxes when they're dragged (OQ2). Two
   links between the same boxes (one per pair) are two lines. — **C**

9. **How will the architect remove a link?**
   By clicking its line to select it, then pressing Delete or Backspace, or choosing **Remove** in
   the line's right-click menu. It's removed straight away, with no question first, since it's easy
   to draw again (OQ3). It's unsaved work until File → Save. — **C**
   1. **How will the architect know a line is selected?**
      It shows a selection look. Selecting a line clears a selected box, and selecting a box clears
      a selected line, since one thing is selected at a time. — **B** (box selection exists today)

10. **How will links be kept?**
    As part of the system's actual state in the system folder, written at File → Save. Opening the
    system later brings them back. The built-in pattern and points aren't saved, since they're part
    of the product. — **C**

11. **What happens to links when their build units change?**
    1. **When a build unit is removed (or its component is)?**
       Its links, both ways, are removed with it. If it has any, the remove question says "Remove
       {name}? Its integrations will be removed too." and lists below it each pattern with how many
       of its links will go, such as "package reference: 3" (OQ11). — **B**
    2. **When a build unit's ID or name changes?**
       Its links stay with it. — **C**

12. **How will links relate to what the code shows?**
    Later, links of this kind will also be found from the code (for example, from project
    references) when the system is refreshed. This is an exception to the product note that
    integration points are never found from the code (Q28). How hand-drawn links are kept, flagged
    or replaced then is decided in the refresh request (OQ15). — **C** (nothing to build now)

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| Integration Pattern | new (in product notes, not documented) | Describes how two parts work together. Lists the source point → target point pairs it connects, and can block loops. Built in: "package reference". |
| Source Integration Point | new | Where a link starts on an item. Has a name, an icon, the kinds of item it can be on, whether it's on them automatically, and whether it blocks loops. Built in: "package manager", "source reference". |
| Target Integration Point | new | Where a link ends on an item. Has a name, an icon, the kinds of item it can be on, and whether it's on them automatically. Built in: "package", "source code". |
| Integration | new | A link from a source point on one build unit to a target point on another, following a pattern that pairs them. Made by hand on a component's level. |
| Build Unit | documented | Has every automatic integration point. Can be the source or target of links, and can be added while linking. |
| Component | documented | Its level is where build units are linked. Removing it removes its build units and so their links. |
| Actual State | documented | Links made outside a plan are part of it. |
| System Folder | documented | Where links are saved. The built-in pattern and points aren't. |
| Dependency | mentioned only (product notes) | Links between build units found from the code (U4). Links of this kind will later be found that way too (OQ15). |
| Hover icons, arrow, linking, selection look, target look, not-allowed look, tooltip | not concepts (working state) | What's on screen. Never saved. |

**Watch out:** the product notes describe an integration point as a named place on an item, with
fields set by its pattern (Q27, Q34). Here, integration points are defined on their own and come in
two kinds, source and target, and the pattern pairs them. The product notes should be updated to
match. "Package reference" is the pattern; "package manager", "source reference", "package" and
"source code" are points. Two source points share one icon and differ only by name.

### Behavior

**Set up patterns and points (1, 2)**
- Relationships: a Pattern pairs Source Integration Points with Target Integration Points. Each
  point is allowed on certain kinds of map item, such as Build Units.
- Policies: one source point **may** pair with several target points. A link blocks loops **if**
  its source point **or** its pattern is marked. A point marked automatic is on **every** item of
  its kinds. Built-in patterns and points **can't** be changed.
- Events: **when** a build unit is added, it gets every automatic point for build units.

**Start linking (3)**
- Relationships: the architect starts an arrow from one Source Integration Point on a Build Unit,
  which becomes the source.
- Policies: the source points' icons show **only** while the pointer is over the box or the icons.
  The source is selected.
- Events: **when** the pointer is over a build unit's box, its source points' icons appear. **When**
  an icon is pressed and dragged, or clicked, linking starts.

**Find a target (4)**
- Relationships: the arrow points from the source Build Unit to another Build Unit on the same
  Component's level, through a Target Integration Point the pattern pairs with the source point.
- Policies: a Build Unit shows the target look **only if** it isn't the source, has a paired target
  point, doesn't already have this pair's link from the source, and, **when** the link blocks
  loops, doesn't lead back to the source through that pattern's links. Otherwise it shows the
  not-allowed look with a reason.
- Events: **when** the pointer moves over a build unit, it shows the target or not-allowed look and,
  for a valid target, its paired target point's icon; **when** it leaves, the look ends.

**Make the link (5, 6)**
- Relationships: an Integration is made from the Source Integration Point on the source Build Unit
  to the paired Target Integration Point on the target Build Unit, following the Pattern. With
  empty space, the target is a new Build Unit added to the same Component.
- Policies: **if** activated over a valid target, the link is made. **If** over a refused target,
  linking cancels. **If** over the source or its icons, nothing happens. **If** over empty space,
  the "Add build unit" dialog opens, and the link is made **only if** the build unit is added.
- Events: **when** the drag is let go, or the second click lands, linking ends. **After** a link is
  made, it's unsaved work until File → Save.

**Cancel linking (7)**
- Policies: cancelling **never** makes anything.
- Events: **when** Escape is pressed, the architect right-clicks, clicks a breadcrumb, uses a File
  action or shortcut, the window loses focus, or the new build unit's dialog is cancelled, linking
  ends.

**See and remove links (8, 9)**
- Relationships: a line joins the source and target Build Units, labeled with the Pattern's name.
- Policies: one thing is selected at a time. Removing a link **never** asks first.
- Events: **when** a selected line gets Delete, Backspace or Remove, the link is removed and joins
  the unsaved work.

**Build unit changes (11)**
- Relationships: an Integration depends on its two Build Units.
- Policies: removing either Build Unit removes the Integration. The remove question lists the links
  that will go, by pattern, **only if** there are any.
- Events: **when** a Build Unit or its Component is removed, its links go with it.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Adds | Integration Pattern (`Integration`): a description of how two parts of a system work together, listing the source integration point → target integration point pairs it connects and whether it blocks loops; "package reference" comes built in. | 1 | `/mich-docs-init-domain-concept "Integration Pattern" Integration` |
| Adds | Source Integration Point (`Integration`): where a link starts on an item, with a name, an icon, the kinds of item it can be on, whether it's on them automatically, and whether it blocks loops; "package manager" and "source reference" come built in. | 1, 2, 3 | `/mich-docs-init-domain-concept "Source Integration Point" Integration` |
| Adds | Target Integration Point (`Integration`): where a link ends on an item, with a name, an icon, the kinds of item it can be on, and whether it's on them automatically; "package" and "source code" come built in. | 1, 2, 4 | `/mich-docs-init-domain-concept "Target Integration Point" Integration` |
| Adds | Integration (`Integration`): a link a user makes by hand from a source integration point on one build unit to a target integration point on another, following a pattern that pairs the two points. | 5, 6 | `/mich-docs-init-domain-concept "Integration" Integration` |
| Redefines | Build Unit | 2, 4, 11 | See below. |
| Redefines | Actual State | 10 | See below. |

**Build Unit** (`map/build-unit.md`):
- **Concept doc**: the description adds that a build unit has every integration point that's
  automatic for build units, and can be linked to another build unit on its component's level by
  dragging or clicking from one of its source points' icons, shown when hovering over its box.
  **Rules** add: "A build unit has every integration point that's automatic for build units, and
  they can't be removed.", "A build unit can't be linked to itself.", and "Removing a build unit
  removes its links, both ways, and the remove question lists them by pattern; changing its ID or
  name keeps them."
- **Related**: add "**has many** [Source Integration Point](../integration/source-integration-point.md)
  — every automatic one", "**has many**
  [Target Integration Point](../integration/target-integration-point.md) — every automatic one",
  "**is the source of** [Integration](../integration/integration.md)" and "**is the target of**
  [Integration](../integration/integration.md)".
- **`README.md`**: no change.
- **`ontology.ttl`**: the arrows between Build Unit and the new concepts are added with their
  inits, so no separate change.

**Actual State** (`map/actual-state.md`):
- **Concept doc**: the description's "Today it's made up of the system's components" becomes
  "Today it's made up of the system's components, their build units and the integrations between
  those build units". **Rules** add: "Integrations made outside a plan are part of the actual
  state. Built-in integration patterns and points aren't; they're part of the product."
- **Related**: add "**has many** [Integration](../integration/integration.md) — the integrations
  made outside a plan".
- **`README.md`**: no change.
- **`ontology.ttl`**: add an arrow from Actual State to Integration labeled "has many".

## Non-functional requirements

None are stated outright. These follow clearly from the request and from product decisions already
in context:

- **Easy to tell apart:** the target look must be clearly different from the selection look, and
  the not-allowed look from both. Stated in the request.
- **Smooth to link:** the arrow must follow the pointer as smoothly as dragging a box does today
  (design notes: smooth drag, pan and zoom).
- **Shareable folder:** links saved in the system folder must work on any team member's machine, so
  nothing machine-specific may be saved with them.
- **Runs everywhere:** works the same on Windows, macOS and Linux (D3.3).

## Open questions

- **OQ1** (breakdown 5, 8): What does "A installs B" mean, and which way does the arrow point?
  **Answer:** The source uses the target, like an app with a library installed in it. The arrow
  points from source to target. (The pattern is now "package reference"; the meaning is the same.)
- **OQ2** (breakdown 8): How is a link shown once it's made?
  **Answer:** A line with an arrowhead from source box to target box, labeled with the pattern's
  name ("package reference", after the feedback), that follows the boxes when dragged.
- **OQ3** (breakdown 9): Is removing a link part of this request? If so, how?
  **Answer:** Yes. Click the line to select it, then Delete, Backspace or Remove in its right-click
  menu. No question first.
- **OQ4** (breakdown 4.1.2): If the source already links to a build unit, can the architect make
  another link to it?
  **Answer:** Not of the same pair: one link per source point → target point pair between two build
  units. After the feedback added a second pair, a link of the other pair is allowed, so two build
  units may have both.
- **OQ5** (breakdown 4.1.3, 5.1): How does a build unit that can't be the target look, and what
  happens if the architect activates on it?
  **Answer:** It shows a not-allowed look with a short reason. Activating there cancels linking.
- **OQ6** (breakdown 4.2): What happens if the architect activates over the source build unit or its
  icons?
  **Answer:** Nothing; linking carries on.
- **OQ7** (breakdown 1.5): Does a link have a name or other details the architect fills in?
  **Answer:** No details.
- **OQ8** (breakdown 1, 1.4): Where does the built-in pattern live, and can the user change it?
  **Answer:** It's part of the product and fixed, not saved per system folder. User-defined
  patterns come later. (After the feedback, read as covering the four built-in points too.)
- **OQ9** (breakdown 12): How does a link relate to integration points and to dependencies found
  from the code?
  **Answer:** Both. It connects integration points (redefined by the feedback as source and target
  points), and links of this kind will later be found from the code too.
- **OQ10** (scope): Is this only for build units on the same component's level?
  **Answer:** Yes. Nothing new on the System level; links across components come later.
- **OQ11** (breakdown 11.1): Should the remove question mention a build unit's links?
  **Answer:** Yes: "Remove {name}? Its integrations will be removed too.", with each pattern and its
  number of links listed below.
- **OQ12** (breakdown 3.6, 7): What else cancels linking, and can the architect pan and zoom while
  linking?
  **Answer:** Right-click, clicking a breadcrumb, any File action or shortcut, and the window losing
  focus also cancel. Pan and zoom work.
- **OQ13** (breakdown 2): Does the target get an integration point in this request?
  **Answer:** Yes, a visible one (named "installed" at the time). Replaced by the feedback: the
  target has the target points "package" and "source code".
- **OQ14** (breakdown 2, 4): When does an integration point exist on a build unit, and how is it
  shown?
  **Answer:** Each point is set up with whether it's on its kinds of item automatically; all four
  built-in points are, so every build unit has them. Source points' icons show on hover; a target
  point's icon shows only while linking, on valid targets.
- **OQ15** (breakdown 12): When a refresh later reads the code, what happens to hand-drawn links?
  **Answer:** Decided in the refresh request. Record that links of this kind will be found from the
  code, an exception to Q28.
- **OQ16** (breakdown 1.2): In the built-in setup, which is marked as blocking loops?
  **Answer:** Both the source points and the pattern.
- **OQ17** (breakdown 4.1.1): Which links does the loop check follow?
  **Answer:** Only links of the same pattern.
- **OQ18** (breakdown 3.1): How does the architect tell the two same-looking source points apart?
  **Answer:** Hovering over an icon shows its name in a tooltip.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking (feedback and OQ1 to OQ18, 2026-11-25):**
- Replaced the "installs" pattern and "installed" point with the built-in "package reference"
  pattern and its four points (1, 2, **Built-in setup**). Added Source Integration Point and Target
  Integration Point as concepts, and moved integration points out of "mentioned only".
- Added breakdown 2 (how points get onto build units), 3.1 (telling the source points apart), 8
  (showing links), 9 (removing links, with line selection marked B) and 12 (links found from the
  code later).
- The duplicate rule is now per source point → target point pair, and the loop check follows both
  pairs of the pattern.
- The remove question for build units lists links by pattern (11.1).
- Read OQ8's "fixed, part of the product" as covering the built-in points too.
- Noted that the product notes' description of integration points (Q27, Q34) and Q28 no longer
  match, in the Integration Point docs' **Watch out** and breakdown 12.
- No new open questions came up.
