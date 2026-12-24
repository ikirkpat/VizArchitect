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

**Added later, for dividing a region:**

> I want to divide a region into nicely drawn nested regions easily so that I can make the divisions
> look nice.
>
> I do this by:
>
> * I can click a context menu item called "Add sub-region" that adds a nested region with it's
>   borders filling a portion of the parent region. So it would be like a slice when done on a circle
>   parent region, or a segment of a hollowed circle. The idea is that the nested region fits neatly
>   into the parent that fills a portion of it rather than the only way to add nested regions is to
>   have a bunch of random shapes scattered throughout. That doesn't look pleasing for rings and such.
> * This menu item will also prompt for the detail of the new sub-region.
> * Adding new sub-regions will, by default, only take up as much space as needed to fit the text and
>   other content it needs to fit.
> * Adding a new sub-region that can't fit will result in the parent expanding to allow for the space.
>
> This will end up resulting in sub-regions that follow alternative shapes such as a segment of a
> ring instead of a full ring.

**Terms used below**

- **Region**: a named part of the system's architecture, such as the "Domain" layer, that holds
  nodes and other regions.
- **Node**: a component, a build unit, or a code-level item (a namespace, code folder, code file,
  type or member).
- **Placed in** a region: a node the architect put in the region directly.
- **Hollow** region: one drawn as a **band** around an open **middle**. Its nodes and nested regions go
  in the band. The middle isn't part of it.
- **Surrounded** by a region: put in a hollow region's middle. The two stay distinct, and neither is
  part of the other, but they're associated: they size and move together. This isn't nesting, where the
  inner region is a part of the outer one.
- **Sub-region**: a nested region fitted to the one around it, filling a portion of it: a slice of a
  solid region, or a segment of a hollow one's band. Any other nested region is **free**: it has a
  shape of its own and sits anywhere inside.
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
      The architect picks it for each region: rectangle, circle, oval, triangle, hexagon or octagon,
      each solid or hollow. A new one is a solid rectangle until they pick another, when adding it or
      later in its Edit dialog. A region has the same shape on every level. A circle stays round when
      it's resized; an oval can be stretched. A sub-region is the exception: its shape comes from the
      region it divides (5.3.2). **C** — Answered: [Q1](#q1) and [Q23](#q23).
      1. **How will an onion or hexagonal architecture be made?**
         With hollow regions around each other: a solid "Domain" in the middle of a hollow
         "Application", in the middle of a hollow "Infrastructure". **C** — Answered: [Q24](#q24).
      2. **How will what's in a hollow region's middle relate to it?**
         It's surrounded by it, which is a relationship of its own and not nesting. The two are
         distinct regions that size and move together (2.3.2, 8). They can be connected, and removing
         one leaves the other. A node dropped on the middle doesn't go into the hollow region. **C** —
         Answered: [Q24](#q24).
         1. **How will the architect put a region in another's middle, or take it out?**
            By dragging it there and dropping it. The middle is highlighted while it would take the
            region. Dragging the inner region away ends the relationship. Dropping it back in the
            middle makes it again. **C**
         2. **How will the relationship work across map levels?**
            It's true for the whole system. An onion made on one level is an onion on every level, and
            taking a layer out on one takes it out on all. **C** — Answered: [Q29](#q29).
         3. **How many regions can one middle hold?**
            One. Dropping a second one there is refused, saying why; the middle is shown as not allowed
            while it's dragged over. To put more in the core, regions are nested in the one there.
            **C** — Answered: [Q30](#q30).
         4. **How will nesting and surrounding work together?**
            A surrounded region is in the same region as the one around it, if any. Moving the outer one
            into or out of a region takes the inner one along. A region can't surround one that's inside
            it or that it's inside of, or go around in a circle. That's refused, saying why. **C**
      3. **How will changing a region between solid and hollow be handled?**
         Its nodes and nested regions stay in it, arranged in the band or in the whole shape. Making a
         hollow region solid ends its relationship with the one it surrounds, which is placed beside
         it and doesn't go into it. Its sub-regions are fitted again, as segments or as slices. **C**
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
      or one build unit's code. A region belongs to the whole system. It shows on every level that
      shows a node placed in it directly, and holds only the nodes shown there. That includes the
      world view, for external systems. **C** — Answered: [Q2](#q2).
      1. **How will a level below a placed node be shown?**
         Without the region. Opening a component placed in "Domain" doesn't draw "Domain" around
         all its build units. **C** — Answered: [Q18](#q18).
      2. **How will nested regions affect this?**
         A region also shows wherever a region nested in it does, so nesting is always visible. **C**
      3. **How will surrounding affect this?**
         If any layer of an onion shows on a level, every layer does. One with nothing to show there is
         an empty band, or an empty shape at the core. **C** — Answered: [Q32](#q32).
      4. **How will an empty region be placed on a level?**
         It shows on the level it was last changed on, as an empty package group does, and wherever
         another layer of its onion shows. **C**
      5. **How will sub-regions show on a level where some have nothing to show?**
         Only those that show there by the rules above are drawn. The others are left out, and their
         space is free on that level. **C** — Answered: [Q37](#q37).
   2. **How will a region be drawn when its nodes sit inside different parent boxes?**
      While the Architectural Shape View is on, a node is drawn in its region instead of in its parent
      box. The parent box keeps the rest of its contents. **C** — Answered: [Q3](#q3).
   3. **How will the size of a region be decided?**
      It fits what's inside until the architect resizes it by dragging its edges or corners. The size
      is then saved with the system, for each level, like its position. It's never smaller than what's
      inside: it grows when it has to. **C** — Answered: [Q4](#q4).
      1. **How will the size of a hollow region's band and middle be decided?**
         The architect can drag its outer and its inner edge, and both are saved for each level. The
         band is never too thin for what's inside it: its outer edge moves out when it has to. **C** —
         Answered: [Q26](#q26).
      2. **How will a surrounded region and the one around it be sized?**
         They share an edge: the inner region's outer edge is the outer region's inner edge. Resizing
         either one resizes the other to match, so there's never a gap or an overlap. The same goes for
         an inner region that grows to fit its contents, through every layer of an onion. **C**
         1. **How will they share an edge when their shapes differ?**
            The middle takes the inner region's shape and angle, such as a hexagon with a circular
            middle. When the inner region is taken out, the middle goes back to the outer one's own
            shape and keeps its size. **C** — Answered: [Q31](#q31).
      3. **How will the size of a sub-region be decided?**
         It's the portion of the outer region it fills (5.3.3 to 5.3.5). **C**
   4. **How will an empty region be shown?**
      As an empty box that nodes can be dropped on; a hollow one as an empty band. **C**
   5. **How will the architect open a region as a place of its own (in its own tab or window)?**
      The way other nodes are opened: by double-click, in a new tab or in a new window. It shows only
      what's in the region: all its nodes, whichever level they're usually shown on, and its nested
      regions. That place counts as a level of its own for saved positions. **C** — Answered:
      [Q5](#q5).
      1. **How will an opened region act when the Architectural Shape View is turned off?**
         The tab moves to the nearest level above it, as it does when the node a tab shows stops
         existing. Opening a region needs the view on. **C**

3. **How will the architect turn the Architectural Shape View on and off?**
   With a check item, **Architectural Shape View**, in the View menu. **C**
   1. **How will each window get its starting state?**
      A window split off from another copies that window's state, as it does with every other View
      choice today. Any other window starts with it on, including each new run of the app. **B**
   2. **How will the map look when it's off?**
      As it does today: no regions, no region connections, and nodes back in their usual parent boxes.
      Nothing about the regions is changed or lost. Turning it on or off is never unsaved work. **C**
   3. **How will plan changes to regions show while it's off?**
      They're still in that window's change list. Picking one turns the view on in that window and
      shows the region. **C** — Answered: [Q6](#q6).

4. **How will a node get into a region?**
   The architect places it there, outside or as part of a plan. **C**
   1. **How will the architect place one from the menu?**
      With **Move to Region…** in the right-click menu of one or more selected nodes, picking from
      the system's regions, the way Move to Component… works. **C**
   2. **How will the architect place one by dragging?**
      By dropping the node, with any others selected, on the region. While the drag is over a region
      that would take it, the region is highlighted; one that wouldn't is shown as not allowed. With
      nested regions, the innermost one under the pointer takes it. A hollow region takes only what's
      dropped on its band. **C**
   3. **How will dragging into a region affect where the node belongs in the system?**
      It doesn't. A build unit placed in a region stays in its component, and a type stays in its
      namespace. Only dropping it on another component still moves it there, as today. **C**
   4. **How will what's inside the node be handled?**
      It's implicitly in the same region, including things added or found in the code later. **C**
   5. **How will a node be kept from being in two places?**
      It's placed in at most one region, and nothing inside a placed node can be placed in another.
      Placing it in a second region takes it out of the first. Trying to place something inside a
      placed node elsewhere is refused, saying which node to take out first. **C** — Answered:
      [Q7](#q7).
      1. **How will placing a node be handled when things inside it are already placed elsewhere?**
         The product asks first, listing what would leave its region. If the architect continues,
         those placements are dropped and they're implicitly in the new region. If not, nothing
         changes. The same goes for moving a placed node into a parent that's in a region. **C**
         — Answered: [Q19](#q19).
   6. **How will external systems, external packages and package groups be handled?**
      They can be placed too, with the same rules. They stay gray. A package is placed by its name,
      so every version goes with it, as in a package group. The open system itself can't be placed.
      **C** — Answered: [Q8](#q8).
   7. **How will the architect take a node out of a region?**
      By dragging it out of the region's box, or with **Remove from Region** in its menu. The node
      itself is kept. This is how packages leave a package group today. **C**
   8. **How will placements keep up when nodes change?**
      A placement follows its node when the node is renamed or moved, and goes when the node is
      removed. When a refresh finds a code-level item is gone from the code, its placement goes too.
      The region stays, even if that empties it. **C**

5. **How will regions be nested?**
   By adding one inside another, dragging one into another, or picking **Move to Region…** in its
   menu, which leave it free, or by dividing a region into fitted sub-regions (5.3). Dragging it out
   takes it out. Any depth is allowed. **C**
   1. **How will nesting be kept from going in circles?**
      A region can't be put inside itself or inside a region nested in it. That's refused, saying
      why. **C**
   2. **How will nested regions act when the outer one moves or rotates?**
      They, and every node inside, go with it. **C**
   3. **How will the architect divide a region into sub-regions?**
      With **Add sub-region** in the region's right-click menu. Each new one goes next to the last,
      with its borders on the outer region's and its neighbor's. In every other way it's a region: it
      holds nodes, has its own color, can be connected, and can be divided again. **C**
      1. **How will the architect give the new sub-region's details?**
         The menu item asks for them first: its ID, name, description and color, with the same rules
         as any region (1, 1.3 and 1.4). It doesn't ask for a shape. Canceling adds nothing. **C**
      2. **How will a sub-region get its shape?**
         From the region it divides. A solid rectangle is cut into smaller rectangles, side by side, with a new line after every three. Every other solid shape is cut into slices from its center. A hollow region's band is cut into segments, and its middle isn't touched. A
         sub-region that's divided is cut the same way, into smaller rectangles, slices or segments. When
         the outer region is reshaped, its sub-regions are fitted again. **C** — Answered:
         [Q33](#q33) and [Q39](#q39).
      3. **How will the size of a new sub-region be decided?**
         It takes only the space its name and contents need. The rest of the outer region stays free,
         for more sub-regions, free nested regions, and nodes placed in it directly. **C**
      4. **How will a sub-region that doesn't fit be handled?**
         The outer region grows, keeping its shape, until everything fits. A hollow one's band grows
         outward. Any region around it grows too when it has to. The same happens when what's inside a
         sub-region needs more space later. No sub-region is squeezed below what it needs. **C**
      5. **How will the architect change how much a sub-region fills?**
         By dragging the border it shares with a neighbor or with the free space, or with **Share
         Equally** in the outer region's menu, which divides that region equally between the
         sub-regions shown. Sizes are saved for each level, and one is never smaller than its contents
         need. When the outer region is resized, each keeps its share. The outer region grows when a
         share would be too small for what's in it, so equal parts stay equal. **C** — Answered:
         [Q34](#q34) and [Q41](#q41).
      6. **How will the architect move or rotate a sub-region?**
         Dragging it inside the outer region changes its place among the other sub-regions, and it
         stays fitted. Its place is saved for each level. It has no rotation anchor: it turns only
         when the outer region does. **C** — Answered: [Q35](#q35).
      7. **How will the architect take a sub-region out?**
         By dragging it out of the outer region. It becomes an ordinary region, a solid rectangle until
         the architect picks another shape. What's inside goes with it. **C** — Answered:
         [Q35](#q35).
      8. **How will other ways of nesting a region act?**
         They make a free nested region: adding one inside with the ordinary add, dragging one in, or
         **Move to Region…**. **C** — Answered: [Q36](#q36).
         1. **How will the architect turn a free nested region into a sub-region?**
            With **Make Sub-region** in its menu. It's fitted as a new sub-region is, giving up its own
            shape. If it surrounds a region or is surrounded by one, that relationship ends, as in
            1.2.3. **C** — Answered: [Q36](#q36).
      9. **How will the space be handled when a sub-region is removed or taken out?**
         It becomes free space in the outer region. The other sub-regions keep their size. **C**
      10. **How will sub-regions work with surrounding?**
          A sub-region can't be hollow, so it can't surround a region. Putting one in a hollow region's
          middle takes it out of the region it divides first. **C**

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
      It can't be. That's refused, saying why. **C** — Answered: [Q9](#q9).
      1. **How will putting a region inside one it's connected to be handled?**
         The product asks first, saying the connection will be dropped and the region nested instead.
         If the architect continues, both happen. If not, nothing changes. This covers every
         connection the nesting would break, including those of regions nested further in or
         out. **C** — Answered: [Q20](#q20).
      2. **How will the layers of an onion be connected, then?**
         Like any two regions. A hollow region isn't around its middle as a parent, so an outer layer
         can depend on the one it surrounds. **C** — Answered: [Q24](#q24).
   4. **How will region connections relate to links found in the code?**
      They're made only by hand. Reading the code never adds, changes or removes one, and the
      product doesn't check them against the code. A collapsed region can show links to its nodes as
      "depends on" lines (10.1), but those are only drawn, never saved. **C**

7. **How will the architect set a region's color?**
   With **Color…** in the region's menu, and in its Edit dialog. It offers the common pastel colors,
   and a custom choice with a color wheel and a brightness slider. **C**
   1. **How will one color give both the background and the border?**
      The architect picks one color. The product draws a very light tone of it behind the region and a
      darker tone as its border. **C**
   2. **How will the region's color work with a plan's colors?**
      The region keeps its own background and its border takes the plan color (green, yellow or
      red), as a package group does today. The border stays dashed. **C**
   3. **How will the color affect the nodes inside?**
      It doesn't. They keep their usual colors. **C**

8. **How will the architect move a region?**
   By dragging it, as with any box. Everything inside goes with it, and lines follow. A hollow region
   is dragged by its band, and the region it surrounds goes with it, so dragging the outermost layer
   moves the whole onion. Dragging an inner region doesn't move the one around it: it takes the inner
   one, and what it surrounds itself, out of the middle. **C** — Answered: [Q25](#q25).
   1. **How will its position be saved?**
      With the system, so everyone who gets the system sees the same arrangement. This is new: today
      no box position is ever saved. Since it's saved with the system, moving a region is unsaved work
      and needs the edit lock, and every window shows the region in the same spot on that level. **C**
   2. **How will positions work if a region is shown on more than one level?**
      Each level keeps its own position, rotation and size for the region. On a level where it hasn't
      been arranged yet, the automatic layout places it, unrotated. **C** — Answered: [Q10](#q10).
      1. **How will an onion appear on a level where it hasn't been arranged?**
         Still as an onion, since surrounding is true on every level. The automatic layout places the
         whole onion as one, each layer sized to fit. **C** — Answered: [Q28](#q28) and
         [Q29](#q29).
   3. **How will the positions of nodes inside a region be handled?**
      They aren't saved. Nodes are arranged automatically inside the region and can be dragged for
      now, as today. **C** — Answered: [Q11](#q11).
   4. **How will View → Reset Layout treat regions?**
      It resets them too, on the level shown: they go back to where the automatic layout puts them,
      unrotated and fitted to their contents. An onion stays an onion. Sub-regions stay fitted, in the
      order they were added, each back to the space it needs. That's unsaved work, or part of
      the plan when one is open. When this app can't change the system, only the nodes are reset.
      **B** — Answered: [Q12](#q12) and [Q29](#q29).

9. **How will the architect rotate a region?**
   A selected region, unless it's a sub-region (5.3.6), shows an anchor. Dragging it turns the
   region around its own center, following the pointer. The angle is saved with the system for that
   level, like its position. **C**
   1. **How will what's inside look when a region is rotated?**
      The outline and the places of its contents turn around the center. Boxes, nested regions' names
      and all text stay upright, so they're readable. Turning a hollow region turns the one it
      surrounds too, since they move together. Turning an inner region turns only it and what it
      surrounds, and they stay together, since its center doesn't move. **C** — Answered: [Q13](#q13)
      and [Q25](#q25).

10. **How will the architect collapse and expand?**
    With the same +/− toggle and menu items other boxes have, for regions and for the nodes inside
    them. Each window keeps its own, never saved, as today. A region starts expanded. **B**
    1. **How will lines to nodes inside a collapsed region be drawn?**
       They end at the region, as they do at any closed box today, and are drawn as "depends on"
       lines, with today's breakdown of what's in them. They may form loops, since they show what's
       there; only a connection made by hand is refused for making one. They carry no warning.
       **B** — Answered: [Q14](#q14).
       1. **How will such a line show when there's also a "depends on" made by hand between the same
          two boxes, the same way?**
          As one line. Its breakdown says which part was made by hand and which links it stands for.
          Removing the one made by hand leaves the line while the region is collapsed. **C**
          — Answered: [Q21](#q21).
    2. **How will a hollow region look when it's collapsed?**
       It stays around its middle as a thin ring showing only its name. What's in the middle stays
       where it is. **C** — Answered: [Q27](#q27).
    3. **How will collapsing a surrounded region affect the one around it?**
       The outer region's inner edge closes in to fill the space, so its band gets thicker and its outer
       edge stays put. Expanding the inner one opens it again. Like collapsing itself, this is only in
       that window and never saved. **C**
    4. **How will an onion look when the architect hides one of its layers?**
       The hidden layer leaves a gap until it's shown again. The other layers don't move. **C** —
       Answered: [Q32](#q32).
    5. **How will a sub-region look when it's collapsed?**
       It stays a slice or segment, only as large as its name needs. The space it gives up is free
       until it's expanded. This is only in that window and never saved. **C**

11. **How will the architect change or remove a region?**
    With Edit, Rename and Remove in its menu, and Delete or Backspace when it's selected. **C**
    1. **How will what's inside a removed region be handled?**
       The regions nested in it are removed too, after asking, with a list of them. All their nodes
       are kept and are placed in the region around the removed one, or in none if there isn't one. No
       node is ever removed from the system. A region with none nested in it is removed without
       asking. What a hollow region surrounds is left alone, and removing an inner region leaves the
       one around it. **C** — Answered: [Q15](#q15), [Q22](#q22) and [Q24](#q24).
    2. **How will its connections be handled?**
       They're removed with it, as are those of the nested regions removed with it. Changing its ID or
       name keeps them. **C**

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
    3. **How will moving, rotating, resizing, reshaping or recoloring a region show?**
       As plan changes like any other: the region is modified and listed, and Revert Change puts it
       back. Putting a region in another's middle, or taking it out, modifies both. Changing a
       sub-region's share, or turning a region into a sub-region or back, modifies that region.
       Reordering sub-regions is the exception: it's saved with the plan, but isn't listed, colored
       or marked as a change. **C** — Answered: [Q16](#q16) and [Q38](#q38).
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
       Always with the system, so the team shares them. A machine that hasn't read the code, or
       doesn't have a placed package group, keeps the placement but can't show that node. A
       placement only goes when a machine that had the node finds it gone. **C** — Answered:
       [Q17](#q17).

15. **How will the command-line app show regions?**
    It lists the regions and shows one: its ID, name, description, shape (and whether it's hollow),
    color, its position, rotation and size (a hollow one's middle too) on each level, the region it's
    in, whether it's a sub-region of it (with its place and share on each level), the one around it,
    the one in its middle, the regions and nodes placed in it, and its connections. Under a named plan
    it also gives each one's plan status. **C**
    1. **How will the command-line app's view of a map level include regions?**
       It lists the regions and region connections shown on that level. The Architectural Shape View
       belongs to windows, so it doesn't apply here. **B**

16. **How will the command-line app change regions?**
    It can add, edit, remove and revert a region; set its shape, solid or hollow, and color; set its
    position, rotation and size (a hollow one's middle too) on a named level; nest it or take it out;
    add a sub-region or turn a nested region into one, set a sub-region's place and share on a named
    level, or share a region equally; put it in another's middle or take it out; place nodes in
    it or take them out; and add, remove and revert region connections. The same rules and refusals
    apply, it works with or without a plan, and it saves straight away. **C**
    1. **How will a region added there get a color and position when none is given?**
       The color is picked as in 1.3, from those not used by other regions where it will be shown. The
       position is left to the automatic layout until someone moves the region. **C**
    2. **How will it handle what the desktop app asks about first (4.5.1, 6.3.1 and 11.1)?**
       It doesn't stop to ask. It makes the change and reports what was dropped or removed with it.
       Setting the position of a surrounded region takes it out of the middle, as dragging it does,
       and that's reported too. **C**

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
| External System, External Package, Package Group | documented (regions can hold them) |
| Map Tab | documented (a region can be opened in one) |
| Code Artifacts Storage | documented (it doesn't cover placements) |

A region's color, shape (solid or hollow), position, rotation and size are its details, not concepts of
their own. A sub-region is a Region that's fitted to the one around it, so Region covers it too.

### Behavior

**Add, change or remove a region** (1, 7, 11)
- Relationships: an architect or agent adds a region *to* a system. It has an ID, a name, an
  optional description, a shape, a color, and a position, rotation and size on each level.
- Policies: the ID and name must be unique among the system's regions. If no color is given, a
  pastel color unused in the current view is picked, or any pastel if none is free. Regions never
  come from the code.
- Events: when a region is removed, the regions nested in it and all their connections go with it,
  after asking. Their nodes are kept, in the region around it if there is one.

**Place a node in a region** (4)
- Relationships: an architect moves a node *into* a region, or *from* one region *to* another.
  What's inside the node is implicitly in the region too.
- Policies: components, build units, code-level items, external systems, external packages and
  package groups can be placed, each in at most one region. Nothing inside a placed node can be
  placed elsewhere. Placing never changes the component, namespace or other parent the node belongs
  to. Placements are always saved with the system.
- Events: when placing a node would drop placements inside it, the architect is asked first. When a
  node is renamed or moved, its placement follows. When it's removed, or a refresh
  finds it gone from the code, its placement goes.

**Nest regions** (5)
- Relationships: a region is *inside* at most one other region and can hold many.
- Policies: a region can't be inside itself, directly or through others, or inside one it's
  connected to. A region in a hollow region's middle isn't inside it.
- Events: when nesting would break a connection, the architect is asked first, and the connection is
  dropped. When an outer region moves or rotates, everything inside goes with it.

**Connect regions** (6)
- Relationships: a region connection starts *at* one region, ends *at* another, and follows one of
  two patterns.
- Policies: "depends on" can't make a loop of any length; "results in calls to" can. There's at most
  one of each kind each way between two regions, and none if one is inside the other. A hollow region
  can be connected to one it surrounds. Region connections are only made by hand. Links to nodes in a
  collapsed region are drawn as "depends on" but never saved as one, and may loop.
- Events: when either region is removed, the connection is removed.

**Arrange regions** (8, 9)
- Relationships: an architect moves or resizes a region on the map, or turns it around its center.
- Policies: a region's position, rotation and size are saved with the system for each level; only the
  app holding the edit lock may change them.
- Events: when the architect drags the region or its anchor, it follows the pointer. When they reset
  the layout, the regions on that level are reset too.

**Divide a region** (5.3)
- Relationships: an architect or agent adds a sub-region *to* a region. It fills a portion *of* that
  region, *next to* its other sub-regions.
- Policies: a sub-region's shape comes from the region it divides: smaller rectangles if that's a solid rectangle,
  slices if it's another solid shape, segments of
  the band if it's hollow. It takes only the space it needs, unless the architect gives it more. Its
  place and share are saved for each level. It can't be hollow or turned by itself. Other ways of
  nesting make free regions, which can be turned into sub-regions.
- Events: when a sub-region doesn't fit, the region around it grows. When it's dragged out, it becomes
  an ordinary region. When it's removed or taken out, its space becomes free.

**Surround a region** (1.2.2, 2.3.2, 8, 10.3)
- Relationships: a hollow region *surrounds* a region put in its middle. Each stays a region of its
  own, unlike nesting, where one is part of the other.
- Policies: a middle holds at most one region, and the relationship is true on every level. The two
  share an edge, with no gap or overlap, and the middle takes the inner region's shape. A surrounded
  region can be connected to the one around it. Regions can't surround each other in a circle, or
  surround one nested in them.
- Events: when either is resized, the other is resized to match. When the outer one moves or turns, the
  inner one goes with it. When the inner one is moved away, the relationship ends. When the inner one is
  collapsed, the outer one's inner edge closes in to fill the space.

**View regions** (2, 3, 10)
- Relationships: a map window shows regions *through* its Architectural Shape View. An architect
  opens a region *in* a map tab.
- Policies: a region shows on each level that shows a node placed in it directly, or a region nested
  in it, or another layer of its onion. A node is drawn in its region instead of its parent box. If
  the view is off, no region or region connection is shown. Collapsed and expanded boxes and the
  on/off state belong to the window and are never saved.
- Events: when a window is split off, it copies the state; any other window starts with it on. When a
  region's plan change is picked from the change list, the view turns on.

**Plan region changes** (13, 14)
- Relationships: a plan holds changes *to* regions, their placements and their connections.
- Policies: if a plan is open, changes go into it; otherwise they go into the actual state. A region
  a plan places a node into, moves, rotates, resizes, reshapes or recolors is modified; the node
  isn't. Reordering sub-regions modifies nothing.
- Events: when a plan is opened or read, its region changes are checked against the actual state.

**View and change regions from the command-line app** (15, 16)
- Relationships: an agent lists, shows and changes regions and their connections.
- Policies: the same rules as the desktop app. The Architectural Shape View doesn't apply.
- Events: when a command runs, its change is saved straight away.

## Domain changes

### Adds

- **Region** (`Map`) — a named part of a system's architecture, such as a layer, that an architect or
  agent adds by hand to hold nodes and other regions, drawn with a dashed outline and its own color as
  a rectangle, circle, oval, triangle, hexagon or octagon, solid or as a hollow band that can surround
  another region and then sizes and moves with it, or as a sub-region fitted into a portion of the
  region around it, and with a saved position, rotation and size on
  each map level. From breakdown 1, 2, 4, 5, 7, 8, 9 and 11.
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
      systems may have one each way" to include two regions, and add "none if one is inside the
      other". Add "A line whose end is inside a collapsed region is drawn to the region as 'depends
      on', on the same line as a saved one, may be part of a loop, and never warns. Its other end can
      be a box that isn't a region; no saved link joins the two."
    - Related: add **starts at** Region and **ends at** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: add "or between two regions" to its entry.
  - **`ontology.ttl`**: update `:Integration`'s `rdfs:comment` to include links between two regions.

- **Integration Pattern** — `integration/integration-pattern.md`. From breakdown 6.1 and 6.2.
  - **Concept doc**:
    - Description: change "Seven patterns come built in" to nine. Add "depends on" and "results in
      calls to", each pairing its own source and target point between regions, made by hand. Links
      whose end is inside a collapsed region roll up to "depends on"; nothing rolls up to "results in
      calls to".
    - Rules: add "'Depends on' blocks loops of any length between saved links; rolled-up lines may
      loop. 'Results in calls to' doesn't block them."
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
    - Rules: add "Regions made outside a plan are part of the actual state, with their positions,
      rotations and sizes. A refresh never adds or removes a region."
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
      it belongs to. Everything inside it is implicitly in the region too and can't be placed in
      another." Leave out the last sentence for Member, which has nothing below it.
    - Related: add **can be placed in** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to their comments.

- **External System** — `map/external-system.md`. From breakdown 4.6.
  - **Concept doc**:
    - Rules: add "It can be placed in a region, outside or in a plan. It stays gray."
    - Related: add **can be placed in** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

- **External Package** and **Package Group** — `map/external-package.md` and
  `map/package-group.md`. From breakdown 4.6 and 14.1.
  - **Concept doc** (each):
    - Rules: add "It can be placed in a region, outside or in a plan. It stays gray, and everything
      inside it is implicitly in the region too and can't be placed in another. The placement is
      saved with the system, even when code artifacts are kept on each machine only." For External
      Package, add "Placement is by the package's name, so every version of it is in the same
      region."
    - Related: add **can be placed in** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to their comments.

- **System Folder** — `storage/system-folder.md`. From breakdown 14.
  - **Concept doc**:
    - Related: add **holds many** Region — with the nodes placed in them and their connections.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

- **Code Artifacts Storage** — `storage/code-artifacts-storage.md`. From breakdown 14.1.
  - **Concept doc**:
    - Rules: add regions, and the placements of nodes in them, to what's always kept in the system
      folder. Add "A machine without a placed node keeps its placement but can't show it."
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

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
      isn't. Moving, rotating, resizing, reshaping or recoloring a region makes it modified.
      Reordering sub-regions doesn't, and isn't listed." Change
      the rule on boxes that keep their fill to include regions, which keep their own
      background color and dashed border.
    - Related: add **changes** Region.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

- **Map Window** — `workspace/map-window.md`. From breakdown 3, 8.1 and 10.
  - **Concept doc**:
    - Rules: change "Each window keeps its own View choices (Group Code by Folder included)" to also
      name the Architectural Shape View. Add "A window not split off from another starts with the
      Architectural Shape View on." Change the rule on box positions to add "A region's position,
      rotation and size are the exception: they're saved with the system for each level and the same
      in every window."
    - Related: add **has one** Architectural Shape View — its own on/off state, copied to a window
      split off from it.
  - **Related concept docs**: none beyond Architectural Shape View.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

- **Map Tab** — `workspace/map-tab.md`. From breakdown 2.5.
  - **Concept doc**:
    - Description: add a region to the examples of a box the architect can open.
    - Rules: add "A tab showing a region moves to the nearest level above it when its window's
      Architectural Shape View is turned off."
    - Related: add **shows** Region — when it's opened.
  - **Related concept docs**: none beyond Region.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change to its comment.

## Non-functional requirements

- **Feels like the rest of the app** (explicit): dragging, right-click menus, shortcuts, menus,
  highlighting and loading states work for regions the way they already do for other nodes.
- **Smooth to move and rotate** (implied by the above, and a standing product rule): a region and
  everything in it follow the pointer as smoothly as dragging a box does today.
- **The same arrangement every time** (explicit, "saved"): a region comes back in the same position,
  at the same rotation and size on each level, after the system is closed and opened again.
- **Readable colors** (implied by "lighter background, darker foreground"): a region's border and
  name stay readable against its background, whatever color is picked.
- **Neat divisions** (explicit): sub-regions fit the region around them and each other, with no
  overlaps, and look deliberately drawn rather than scattered.
- **Easy to divide** (explicit): adding a sub-region takes one menu item and its details, with no
  arranging by hand.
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

> **Answer:** (a) Yes, per region: rectangle, circle or hexagon.
>
> **Added later:** the list also has a hollow version of each shape. Hollow shapes are how patterns
> like onion and hexagonal architecture are made.

<a id="q2"></a>
**Q2.** (Breakdown 2.1) Which map levels is a region shown on? This is the biggest question here,
since it decides what the feature feels like.
- (a) A region belongs to the whole system and shows on every level where one of its nodes is shown,
  as package groups do today. An empty one shows on the level it was last changed on. *(suggested)*
- (b) A region belongs to the one level it was added on, and only holds nodes shown there.
- (c) A new system-wide view shows every region with all its nodes, whichever component they're in.

> **Answer:** (a) It belongs to the whole system and shows on every level where one of its nodes is
> shown. An empty one shows on the level it was last changed on.

<a id="q3"></a>
**Q3.** (Breakdown 2.2) When a region holds nodes from different parent boxes on the same level (such
as types from two namespaces), how is that drawn? A node can only be drawn in one box.
- (a) The node is drawn in its region instead of in its parent box, while the Architectural Shape
  View is on. *(suggested)*
- (b) The node stays in its parent box, and is only marked with its region's color.
- (c) It isn't allowed: a region can only hold nodes with the same parent.

> **Answer:** (a) The node is drawn in its region instead of in its parent box, while the
> Architectural Shape View is on.

<a id="q4"></a>
**Q4.** (Breakdown 2.3) How is a region's size decided?
- (a) It always fits what's inside it, as parent boxes do today. *(suggested)*
- (b) The architect can also resize it by hand, and the size is saved.

> **Answer:** (b) The architect can also resize it by hand, and the size is saved.

<a id="q5"></a>
**Q5.** (Breakdown 2.5) Can a region be opened as its own place on the map, by double-click, in a new
tab or in a new window, showing only what's in it?
- (a) Yes, like other nodes that can be opened. *(suggested, since the request asks to follow
  today's patterns)*
- (b) No, only collapsed and expanded.

> **Answer:** (a) Yes, like other nodes that can be opened.

<a id="q6"></a>
**Q6.** (Breakdown 3.3) A plan changes regions while a window's Architectural Shape View is off. Does
that window's change list still show those changes?
- (a) Yes, and picking one turns the view on in that window. *(suggested)*
- (b) Yes, but the view stays off.
- (c) No, they're hidden with the regions.

> **Answer:** (a) Yes, and picking one turns the view on in that window.

<a id="q7"></a>
**Q7.** (Breakdown 4.5) Can a node be in more than one region, and can something inside a placed node
be placed somewhere else?
- (a) A node is placed in at most one region. Something inside it can be placed in another region,
  and that wins over the implicit one. *(suggested)*
- (b) At most one, and nothing inside a placed node can be placed elsewhere.
- (c) A node can be placed in several regions.

> **Answer:** (b) At most one, and nothing inside a placed node can be placed elsewhere.

<a id="q8"></a>
**Q8.** (Breakdown 4.6) Can external systems, external packages and package groups be placed in
regions too? In a hexagonal architecture, the outside systems are often part of the picture.
- (a) No, only the kinds the request names. *(suggested)*
- (b) Yes, all of them.

> **Answer:** (b) Yes, all of them.

<a id="q9"></a>
**Q9.** (Breakdown 6.3) Can a region be connected to a region it's inside of, or that's inside it?
- (a) Yes. An onion drawn as nested regions needs it, since each ring depends on the ring inside
  it. *(suggested)*
- (b) No.

> **Answer:** (b) No.

<a id="q10"></a>
**Q10.** (Breakdown 8.2) If a region shows on several levels ([Q2](#q2) a), is its position saved once
or per level? And its rotation?
- (a) Position per level, since each level shows different contents; rotation once. *(suggested)*
- (b) Both once, the same on every level.
- (c) Both per level.

> **Answer:** (c) Both per level.

<a id="q11"></a>
**Q11.** (Breakdown 8.3) Are the positions of nodes inside a region saved too?
- (a) No. They're arranged automatically inside the region, and can be dragged for now, as today.
  *(suggested, since the request only saves regions)*
- (b) Yes, for nodes placed in a region.

> **Answer:** (a) No. They're arranged automatically inside the region, and can be dragged for now,
> as today.

<a id="q12"></a>
**Q12.** (Breakdown 8.4) What does View → Reset Layout do to regions? Today it puts every box back
where the automatic layout wants it, and nothing is lost, since positions aren't saved.
- (a) It leaves regions where they are and only rearranges nodes. A separate item in the region's
  menu resets its position and rotation. *(suggested)*
- (b) It resets regions too, as unsaved work.

> **Answer:** (b) It resets regions too, as unsaved work.

<a id="q13"></a>
**Q13.** (Breakdown 9.1) When a region is rotated, what happens to what's inside?
- (a) The region's outline and the places of its contents turn, but boxes and text stay upright so
  they're readable. *(suggested)*
- (b) Everything turns, text included.
- (c) Only the outline turns.

> **Answer:** (a) The region's outline and the places of its contents turn, but boxes and text stay
> upright.

<a id="q14"></a>
**Q14.** (Breakdown 10.1) When a region is collapsed, links from the code into and out of its nodes
end at the region. How are they shown?
- (a) As a plain line with no pattern name, with today's breakdown of what's in it. That keeps them
  clearly apart from "depends on" and "results in calls to". *(suggested)*
- (b) As "depends on" lines.
- (c) They're hidden while the region is collapsed.

> **Answer:** (b) As "depends on" lines.

<a id="q15"></a>
**Q15.** (Breakdown 11.1) What happens to what's inside a region when it's removed?
- (a) Its nodes and nested regions are kept, and move out to the region around it, if any. No node is
  ever removed from the system. *(suggested, as Ungroup does for package groups)*
- (b) Its nested regions are removed with it, after asking. Its nodes are kept.

> **Answer:** (b) Its nested regions are removed with it, after asking. Its nodes are kept.

<a id="q16"></a>
**Q16.** (Breakdown 13.3) While a plan is open, does moving, rotating or recoloring a region count as
a plan change?
- (a) Color, position and rotation are saved in the plan but aren't listed or colored as changes, so
  reviewers see only changes to the architecture. *(suggested)*
- (b) They're plan changes like any other, and make the region modified.
- (c) They always go into the actual state, even while a plan is open.

> **Answer:** (b) They're plan changes like any other, and make the region modified. This includes
> resizing.

<a id="q17"></a>
**Q17.** (Breakdown 14.1) Request 032 lets a system keep what's read from its code on each machine
only. Where are placements of code-level items saved for such a system?
- (a) Always with the system, so the team shares them. A machine that hasn't read the code yet keeps
  them but can't show those nodes. *(suggested, since they're made by hand)*
- (b) With the code artifacts, on that machine only, as package groups are.

> **Answer:** (a) Always with the system, so the team shares them. A machine that hasn't read the
> code yet keeps them but can't show those nodes.

<a id="q18"></a>
**Q18.** (Breakdown 2.1.1) A whole component is placed in a region. When it's opened to see its build
units, is the region drawn around them there too?
- (a) No. A region is only drawn on levels showing a node placed in it directly. *(suggested)*
- (b) Yes, also around nodes that are only implicitly in it.

> **Answer:** (a) No.

<a id="q19"></a>
**Q19.** (Breakdown 4.5.1) A node is placed in a region while something inside it is already placed in
another. What happens?
- (a) The inner placement is dropped. *(suggested)*
- (b) It's refused, saying which items to take out first.
- (c) The product asks first, listing the items that would leave their regions.

> **Answer:** (c) It asks first.

<a id="q20"></a>
**Q20.** (Breakdown 6.3.1) A region is put inside one it's connected to. What happens?
- (a) It's refused, saying why. *(suggested)*
- (b) The connection is removed and the nesting goes ahead.

> **Answer:** (b), after a confirmation that says the connection will be dropped and the region will
> be nested inside the other one instead.

<a id="q21"></a>
**Q21.** (Breakdown 10.1.1) A collapsed region's "depends on" line from the code runs between the same
two boxes, the same way, as one made by hand. How are they shown?
- (a) As one line, whose breakdown tells them apart. *(suggested)*
- (b) As two lines.
- (c) Only the one made by hand.

> **Answer:** (a) As one line.

<a id="q22"></a>
**Q22.** (Breakdown 11.1) Where do the nodes of a removed region, and of those nested in it, go?
- (a) To the region around the removed one, or to none if there isn't one. *(suggested)*
- (b) Out of all regions.

> **Answer:** (a) To the region around it.

<a id="q23"></a>
**Q23.** (Breakdown 1.2) The feedback asks for hollow "squares, circles, hexagons, etc." Which shapes
does "etc." cover?
- (a) The three already chosen, each solid or hollow: six choices. A square is a rectangle with equal
  sides. *(suggested)*
- (b) Those, plus more shapes, such as an octagon or a triangle.

> **Answer:** (b) Those, plus octagon, triangle and oval, all solid or hollow. That's twelve choices.

<a id="q24"></a>
**Q24.** (Breakdown 1.2.2) Is something in a hollow region's open middle inside that region?
- (a) No. The middle isn't part of the region. A region there is a separate one that the hollow region
  only surrounds, so the two can be connected, as onion layers need. *(suggested)*
- (b) Yes, it's nested in the hollow region. By [Q9](#q9) the two then can't be connected.

> **Answer:** (a) No. The hollow region only surrounds it.

<a id="q25"></a>
**Q25.** (Breakdown 8) When the architect moves a hollow region, does what's in its middle go with
it?
- (a) Yes, everything wholly in the middle moves with it, so an onion moves as one. Moving an inner
  region moves only that region and what's in its own middle. *(suggested)*
- (b) No. The architect selects them all to move them together.

> **Answer:** ~~(b) No, only the ring and what's inside its band.~~ Changed to (a): moving an outer
> region moves the one it surrounds. Moving an inner region doesn't move the outer one, and ends their
> association.

<a id="q26"></a>
**Q26.** (Breakdown 2.3.1) How is the size of the band and the middle decided?
- (a) The architect can drag both the outer and the inner edge, and both are saved for each level. The
  band is never too thin for its nodes, and the middle grows to fit what's in it. *(suggested)*
- (b) Only the outer edge can be dragged. The band is as thin as its nodes allow.

> **Answer:** (a) Both edges can be dragged. Added later: a region and the one it surrounds resize
> together, so there's never a gap or an overlap.

<a id="q27"></a>
**Q27.** (Breakdown 10.2) How does a hollow region look when it's collapsed?
- (a) It stays a ring around its middle, with a thin band showing only its name. What's in the middle
  stays where it is. *(suggested)*
- (b) It becomes a small closed box, as a solid region does, and what's in the middle stays on the map.
- (c) As (b), but what's in the middle is hidden with it.

> **Answer:** (a) It stays a thin ring showing its name. Added later: when a surrounded region is
> collapsed, the inner edge of the one around it closes in to fill the space.

<a id="q28"></a>
**Q28.** (Breakdown 8.2.1) An onion of hollow regions is arranged on one level. How does it appear on a
level where those regions haven't been arranged, or after the layout is reset?
- (a) Still as an onion, taken from the level arranged most recently. If there's none, side by side.
  *(suggested)*
- (b) Side by side, until the architect arranges them there too.

> **Answer:** (a) Still as an onion. Later settled by [Q29](#q29): surrounding is true for the whole
> system, so no level has to be arranged first.

<a id="q29"></a>
**Q29.** (Breakdown 1.2.2.2) Is "surrounds" true for the whole system, or set on each map level?
- (a) The whole system. An onion made on one level is an onion on every level, and taking it apart on one
  level takes it apart on all. This replaces [Q28](#q28)'s "arranged most recently". *(suggested)*
- (b) Each level. An onion can be apart on one level and together on another.

> **Answer:** (a) The whole system.

<a id="q30"></a>
**Q30.** (Breakdown 1.2.2.3) How many regions can one middle hold?
- (a) One, since the two share an edge. Dropping a second one there is refused, saying why.
  *(suggested)*
- (b) One, and dropping a second one swaps it in.
- (c) Several, with the middle fitted around them all, which leaves gaps between them.

> **Answer:** (a) One. A second is refused.

<a id="q31"></a>
**Q31.** (Breakdown 2.3.2.1) What if the two shapes differ, such as a circle in a hollow hexagon?
- (a) The middle takes the inner region's shape: a hexagon outside with a circular middle.
  *(suggested)*
- (b) It's refused: only the same shape fits.
- (c) The middle keeps its shape and fits around the inner region, leaving gaps in the corners.

> **Answer:** (a) The middle takes the inner region's shape.

<a id="q32"></a>
**Q32.** (Breakdown 2.1.3 and 10.4) A middle layer of an onion has nothing to show on a level, or is hidden there. How do the other layers look?
- (a) They close up: the outer layer surrounds the next layer that is shown. *(suggested)*
- (b) If any layer shows on a level, they all do, empty ones included. A hidden one leaves a gap.

> **Answer:** (b) Every layer shows if any does, and a hidden one leaves a gap.

<a id="q33"></a>
**Q33.** (Breakdown 5.3.2) A sub-region is a slice of a solid circle, or a segment of a hollow region's
band. How is a solid rectangle divided?
- (a) Into full-width layers, stacked top to bottom. Other solid shapes are cut into slices from the
  center. *(suggested)*
- (b) As (a), but the architect picks layers or side-by-side columns.
- (c) Into slices from the center, as every other solid shape is.

> **Answer:** (c) Slices from the center, for every solid shape.

<a id="q34"></a>
**Q34.** (Breakdown 5.3.5) Can the architect change how much of the outer region a sub-region fills?
- (a) Yes, by dragging the border it shares with a neighbor or the free space. It's saved for each
  level and never smaller than its contents need. *(suggested)*
- (b) As (a), plus a menu item that shares the outer region equally between its sub-regions.
- (c) No, it always takes just the space its contents need.

> **Answer:** (b) By dragging, plus a menu item that shares it equally.

<a id="q35"></a>
**Q35.** (Breakdown 5.3.6 and 5.3.7) What happens when a sub-region is dragged?
- (a) Inside the outer region, its place among the other sub-regions changes and it stays fitted.
  Dragged out, it becomes an ordinary region. It turns only with the outer region. *(suggested)*
- (b) Any drag frees it from its fitted place.
- (c) It can't be dragged, only taken out from its menu.

> **Answer:** (a) It's reordered inside, and freed outside.

<a id="q36"></a>
**Q36.** (Breakdown 5.3.8) Is a region nested another way (dragged in, **Move to Region…**, or the
ordinary add) fitted too?
- (a) No, it's free. Only **Add sub-region** makes a fitted one. *(suggested)*
- (b) No, it's free, but a menu item turns it into a sub-region.
- (c) Yes, every nested region is fitted.

> **Answer:** (b) It's free, but can be turned into a sub-region.

<a id="q37"></a>
**Q37.** (Breakdown 2.1.5) On a level where only some of a region's sub-regions have nodes, which show?
- (a) All of them, empty ones included, as onion layers do. *(suggested)*
- (b) Only those with nodes. The others' space is free there.

> **Answer:** (b) Only those with nodes.

<a id="q38"></a>
**Q38.** (Breakdown 13.3) Does reordering sub-regions count as a plan change? This came up while the
plan was being designed.
- (a) Yes, it modifies the sub-region, like resizing it.
- (b) No. The new order is saved with the plan, but isn't shown as a change.

> **Answer:** (b) No, reordering isn't a diff.

<a id="q39"></a>
**Q39.** (Breakdown 5.3.2) After seeing drawings, should a solid rectangle still be cut into slices from
its center?
- (a) Yes, as in [Q33](#q33).
- (b) No, into smaller rectangles.

> **Answer:** (b) Into rectangles, left to right, with a new line after every three. This replaces Q33 for
> solid rectangles only.

<a id="q40"></a>
**Q40.** (Breakdown 2.3) How tightly should a solid region that isn't divided hold its nodes?
- (a) Tightly until it's turned. It gets bigger when turning starts, since its upright boxes then need
  more room. *(suggested)*
- (b) With enough room for any angle, so turning never changes its size.

> **Answer:** (a) Tight until turned.

<a id="q41"></a>
**Q41.** (Breakdown 5.3.5) What happens when equal parts are too small for a full sub-region?
- (a) The outer region grows, so the parts stay equal. *(suggested)*
- (b) Full sub-regions take room from emptier ones, so the parts may not be equal.

> **Answer:** (a) It grows, so they're equal.

<a id="q42"></a>
**Q42.** (Breakdown 7) How light is a region's background?
- (a) A lighter tone of its color.
- (b) A very, very light tone of it.

> **Answer:** (b), and lighter still after a second look: only a hint of the color.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and
  nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** the source and target integration points were added to the domain model and
domain changes, since region connections need points to start and end at. Map Window's rule that box
positions are never saved was added to **Domain changes**, because region positions break it. After
the open questions were answered, External System, External Package, Package Group, System Folder,
Code Artifacts Storage and Map Tab were added to **Domain changes**, and Q18 to Q22 were added and
answered.

**Reworked after the plan was designed:** hollow shapes and three more shapes were added (Q23 to Q28).
**Region**'s definition was changed to match.

**Reworked again:** a region in a hollow region's middle is now associated with it, sizing and moving
with it, as a relationship apart from nesting (Q29 to Q32). Q25 was changed, and Q26 to Q28 were
updated. The relationship is between two regions, so it belongs to the new **Region** concept and no
other domain change is needed.

**Reworked a third time:** a region can be divided into sub-regions (5.3, Q33 to Q37). **Region**'s
definition was changed to match. A sub-region is a kind of Region, so no other domain change is needed.
Q38 was added and answered while the design was updated, and **Plan Change**'s rule was changed to
match.
