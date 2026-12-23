# Request: Configure custom connections, integration points and patterns

**Source:** reported directly

> As an architect, I want to configure custom connections, integration points and patterns so that I
> can use them to represent connections within and around my system.

**Terms used below**

- **Connection**: a link between two items on the map (the domain docs call it an Integration).
- **Pattern**: how two items work together, such as "publishes events to". Its name is the label on
  each connection that follows it.
- **Source point / target point**: where a connection starts and ends on an item. A pattern pairs
  source points with target points.
- **Built-in**: comes with the product, such as the "package reference" pattern.
- **Custom**: set up by an architect for one system.
- **Code item**: a type or member, unless said otherwise.

**Today:** every pattern and point is built in and fixed. By hand, an architect can only connect two
build units with "package reference", or two systems with "calls out to". In a plan, they can also
connect types and members with "calls", "inherits" and "implements".

## Clarified terms

None. The request has no absolute terms.

## Breakdown

Marks: **A** is already in the product, **B** is there but needs to change, **C** is new. Answers
marked *Suggested* wait on the open question they name.

1. **How will custom patterns and points get into the system?**
   An architect defines them by hand for the open system. They're never found in the code. **C**
   1. **How will the architect get to them in the desktop app?**
      From a new entry in the Edit menu, **Integration Patterns…**, next to the system's other
      settings. It lists the system's patterns, source points and target points, and lets the
      architect add, edit and remove custom ones. **C**
   2. **How will built-in ones be treated there?**
      They're listed so the architect can see what exists, but they can't be changed or
      removed. **B**
   3. **How will custom definitions be brought in from another system?**
      *Suggested:* not in this request. Each system defines its own. **C** — [Q15](#q15)

2. **How will the architect define a source or target point?**
   By giving it an ID, a name, an icon, the kinds of item it can be on, and how it gets onto those
   items. **C**
   1. **How will IDs and names be checked?**
      By the usual rules: lowercase letters, digits and hyphens for the ID, starting with a letter,
      and a name that isn't blank. Both must be unique among the system's points of the same side
      (source or target), built-in ones included, and names ignore capital letters. A refusal says
      why. **C**
   2. **Which kinds of item can a custom point be on?**
      *Suggested:* the open system, external systems, components, build units, types and
      members. **C** — [Q2](#q2)
   3. **How will a point get onto an item?**
      *Suggested:* the architect picks one of two ways for each point: on every item of its kinds
      automatically, as built-in points are, or only on the items the architect adds it to. Every
      place it's on shows the same name. **C** — [Q1](#q1)
      1. **How will the architect add a point to one item?**
         From the item's right-click menu, picking from the custom points allowed on that kind of
         item. **C**
      2. **How will they take it off again?**
         From the same menu. If connections use it there, the product asks first, listing them, and
         removes them too. An automatic point can't be taken off one item, as today. **C**
      3. **What happens to it when the item changes?**
         It stays through a rename or move, and goes when the item is removed. **C**
   4. **How will the architect pick the icon?**
      *Suggested:* from a set that comes with the product, bigger than today's five. **C** —
      [Q11](#q11)

3. **How will the architect define a pattern?**
   By giving it an ID, a name, an optional description, the point pairs it connects, whether it
   blocks loops, what it rolls up into, and how its lines look. **C**
   1. **How will IDs and names be checked?**
      As for points (2.1), among the system's patterns, built-in ones included. **C**
   2. **How will the architect pick its pairs?**
      By choosing a source point and a target point for each. A pattern needs at least one pair, and
      one source point can pair with several target points. **C**
      1. **Which points can it pair?**
         *Suggested:* only custom ones. Built-in points stay with built-in patterns. **C** —
         [Q8](#q8)
   3. **How will loops be handled?**
      The architect chooses whether the pattern blocks loops; a new one doesn't. If it does, a
      connection that would lead back to its source is refused with today's message. The check looks
      only at connections of the same pattern, as today. **B**
   4. **How will the architect choose what it rolls up into?**
      They name one other pattern, built-in or custom, or none. A chain of roll-ups can't lead back
      to where it started, and that's refused, saying why. The rule exists today, but only for
      built-in patterns. **B**
      1. **Can the architect make a pattern that's only for rolled-up lines, as "references" is?**
         *Suggested:* no. Connections can always be made with a custom pattern. **C** — [Q9](#q9)
   5. **How will its lines look?**
      *Suggested:* the architect picks the arrowhead (open or hollow) and the line (solid, dashed or
      dotted). Colors stay for plans. **C** — [Q11](#q11)

4. **How will the architect make a connection with a custom pattern?**
   The way connections are made today: hover over an item, then drag or click from one of its source
   point icons to another item. Items that can be the target show their target point's icon; others
   show why not. **B**
   1. **What can the two ends be?**
      Two different items, each having the point the pattern pairs. *Suggested:* they can be of
      different kinds, such as a component and an external system. Today both must be build units,
      both systems, or both code items. **B** — [Q3](#q3)
   2. **What if more than one pattern or target point fits?**
      The product asks which one, showing the pattern and target point names. Today only one ever
      fits, so it never asks. **C**
   3. **How many connections can join the same two items?**
      One for each pattern and point pair in each direction. A pattern that blocks loops allows only
      one direction. **B**
   4. **Can code items be connected outside a plan?**
      *Suggested:* yes, with custom patterns. These connections describe what the code can't show,
      such as a web page calling an endpoint over HTTP. "Calls", "inherits" and "implements" can
      still only be made by hand in a plan. **B** — [Q5](#q5)
   5. **What will a connection record besides its pattern and points?**
      *Suggested:* an optional name and description, such as "POST /orders". Today it records
      nothing else. **C** — [Q7](#q7)
      1. **How will the architect set or change them?**
         With **Edit** in the line's right-click menu. The name shows on the line after the pattern's
         name. **C**
   6. **How will the architect remove a connection?**
      From its right-click menu, or by selecting it and pressing Delete. It doesn't ask first. **A**

5. **How will custom connections be shown on the map?**
   As a line with an arrowhead from source to target, labeled with the pattern's name. **B**
   1. **What if one end isn't shown on the level being viewed?**
      *Suggested:* the outside item is drawn as a box beside the level's own items, as other build
      units and external packages already are when viewing a build unit's code. An example is an
      external system beside the components it connects to. **B** — [Q4](#q4)
   2. **What if an end is hidden inside a closed box?**
      The line ends at the closed box. *Suggested:* it keeps its own pattern if that pattern's points
      are allowed on both shown boxes. If not, it follows the roll-up chain as today, ending as a
      plain line when nothing in the chain fits. **B** — [Q10](#q10)
      1. **Can a custom connection cause the "missing package reference" warning?**
         No. That warning means the code uses a build unit no "package reference" joins. A connection
         made by hand says nothing about that. **B**
   3. **How will the architect see what's in a rolled-up line?**
      With today's breakdown, which lists custom patterns and their counts too. **B**
   4. **How will the architect hide a custom pattern's labels?**
      With today's label toggles in the View menu, which list every pattern. **B**

6. **How will custom connections stay right when the code is read again?**
   A refresh never adds, changes or removes one. **B**
   1. **What if a connected code item is gone after a refresh?**
      *Suggested:* the connection is kept and shown with a warning naming the missing item, until the
      architect removes it. A custom point added to that item is kept the same way. **B** —
      [Q6](#q6)

7. **How will the architect change a definition?**
   By editing it in the same place. Every connection that uses it shows the change, and changing an
   ID keeps its connections. **C**
   1. **What if the change would break connections already made?**
      Examples are dropping a pair in use, dropping an item kind in use, or blocking loops when
      there's already one. *Suggested:* it's refused, listing the connections in the way. **C** —
      [Q13](#q13)

8. **How will the architect remove a definition?**
   From the same place. **C**
   1. **What if it's in use?**
      *Suggested:* the product asks first, listing what will go. If the architect continues,
      connections using it are removed. Removing a point also drops its pairs, and is refused if that
      would leave a pattern with none. Patterns that rolled up into a removed pattern roll up into
      nothing. **C** — [Q12](#q12)

9. **How will all this work with plans?**
   While a plan is open, changes go into the plan; otherwise they go into the actual state. This
   covers patterns, points, points added to items, and connections. **B**
   1. **How will custom connections in a plan be shown?**
      With today's plan colors, change list entries and Revert Change. **B**
   2. **How will changed definitions be shown?**
      In the change list, in a part of its own, since they aren't on the map. Each can be
      reverted. **C**
      1. **Will connections that follow a changed pattern be marked as changed?**
         *Suggested:* no. Only the pattern is listed. **C** — [Q14](#q14)
   3. **How will adding a point to an item be shown?**
      The item is modified. **C**
   4. **What if a plan uses a pattern or point the actual state no longer has?**
      The plan's change is flagged with the reason and left out of the planned view, as today. The
      same happens when a plan is opened against another system that doesn't have it. **B**
   5. **What if a definition the plan added is reverted while planned connections use it?**
      It follows the same rule as removing one (8.1). **C**

10. **How will custom definitions and connections be saved?**
    With the system, so everyone who gets the system folder has them. They're unsaved work until
    File → Save, and need the edit lock, as today. **B**
    1. **What if the system keeps code artifacts on each machine only?**
       Custom connections and points on code items are still saved with the system, because they're
       made by hand. A machine that hasn't read that code yet keeps them but doesn't show them or
       warn. This follows the answer request 033 got for nodes placed in regions. **C**

11. **How will the command-line app work with them?**
    1. **How will it define them?**
       *Suggested:* it can list, add, edit, remove and revert custom patterns and points, and add
       points to items, with the same rules. It doesn't stop to ask; it reports what was removed
       along the way. **C** — [Q16](#q16)
    2. **How will it make connections with them?**
       With today's link commands, which already take a pattern and points. They'd accept custom
       ones, the new kinds of ends, and a name and description. **B**
    3. **How will it list them?**
       Today's pattern list includes custom ones and says which are custom. **B**

## Domain model

### Concepts

| Concept | Status |
| --- | --- |
| Integration Pattern | documented (gains custom ones) |
| Source Integration Point, Target Integration Point | documented (gain custom ones) |
| Integration | documented (the request's "connection") |
| System, External System, Component, Build Unit | documented |
| Type, Member | documented |
| External Package | documented (can't be an end of a custom connection) |
| Actual State | documented |
| Plan, Plan Change | documented |
| System Folder, Code Artifacts Storage, Edit Lock | documented |

"Custom" and "built-in" are two origins of the same concept, not concepts of their own. A
connection's name and description are its details.

### Behavior

**Define a point** (1, 2)
- Relationships: an architect defines a source or target point *for* a system. It can be *on* the
  kinds of item it names.
- Policies: ID and name are unique on their side, built-in ones included. A point is on an item only
  if it's allowed on that kind. Built-in points can't be changed.
- Events: when an automatic point is defined, every item of its kinds has it.

**Add a point to an item** (2.3)
- Relationships: an architect adds a custom point *to* an item, or takes it *off* one.
- Policies: only points that aren't automatic can be added or taken off.
- Events: when a point in use is taken off, its connections there go too, after asking. When the item
  is removed, its points go.

**Define a pattern** (3)
- Relationships: a pattern pairs source points *with* target points, and rolls up *into* at most one
  other pattern. It belongs *to* a system.
- Policies: it needs at least one pair. A roll-up chain can't loop. If it blocks loops, no connection
  may lead back to its source through that pattern.

**Connect two items** (4)
- Relationships: a connection goes *from* a source point on one item *to* a target point on another,
  *following* a pattern.
- Policies: the pattern must pair the two points, and both items must have them. The ends are
  different items. There's at most one per pattern, point pair and direction. If more than one fits,
  the architect picks.
- Events: when either end is removed by hand, the connection goes.

**Show a connection** (5)
- Relationships: a connection is drawn *between* the boxes that show its ends.
- Policies: if an end is hidden, the line ends at the closed box around it. Custom connections never
  cause a missing "package reference" warning.

**Read the code again** (6)
- Policies: a refresh never changes a custom connection.
- Events: when a refresh finds an end gone, the connection is kept with a warning.

**Change or remove a definition** (7, 8)
- Relationships: connections follow the pattern being changed.
- Policies: a change that would break existing connections is refused.
- Events: when a definition in use is removed, its connections go with it, after asking.

**Plan and save** (9, 10)
- Relationships: a plan holds changes *to* patterns, points and connections. The system folder holds
  the custom ones.
- Policies: if a plan is open, changes go into it. Only the app holding the edit lock can make them.
- Events: when a plan is opened, its changes are checked against the actual state.

## Domain changes

These are written from the suggested answers. If an answer differs, the changes it touches must be
updated.

### Adds, renames, retires

None.

### Redefines

- **Integration Pattern** — `integration/integration-pattern.md`. From breakdown 1, 3, 7, 8 and 9.
  - **Concept doc**:
    - Description: replace "They aren't saved with a system and can't be changed; patterns users
      define themselves come later" with "Built-in patterns aren't saved with a system and can't be
      changed. An architect can also define custom patterns for a system, giving each an ID, a name,
      an optional description, its point pairs, whether it blocks loops, what it rolls up into, and
      its arrowhead and line style."
    - Rules: replace "users can't see, change or remove them" with "users can see them but not change
      or remove them". Replace the rule on roll-ups arriving later with "A custom pattern's creator
      picks its roll-up." Add:
      - "A custom pattern's ID and name are unique among the system's patterns, built-in ones
        included."
      - "It needs at least one pair, and pairs only custom points."
      - "It's never roll-up only."
      - "A hidden custom connection keeps its own pattern if the pattern's points are allowed on both
        shown boxes; otherwise it follows the roll-up chain."
      - "A change that would break existing connections is refused. Removing one in use asks first,
        and removes its connections."
    - Watch out: say custom patterns are now stored per system, but have no fields of their own,
      unlike the product notes.
    - Related: add **belongs to** System (custom ones), **is part of** Actual State (custom ones
      defined outside a plan), **is part of** Plan, **is changed by** Plan Change.
  - **`README.md`**: after the built-in list, add "; an architect can define custom ones for a
    system".
  - **`ontology.ttl`**: add the same to `:IntegrationPattern`'s `rdfs:comment`.

- **Source Integration Point** and **Target Integration Point** —
  `integration/source-integration-point.md` and `integration/target-integration-point.md`. From
  breakdown 2, 7 and 8.
  - **Concept doc** (each):
    - Description: add "An architect can also define custom points for a system, each with an ID, a
      name, an icon and the kinds of item it can be on."
    - Rules: add:
      - "A custom point can be on the open system, external systems, components, build units, types
        and members."
      - "It's either automatic, or only on the items an architect adds it to."
      - "Its ID and name are unique among the system's points of its side, built-in ones included."
      - "Taking it off an item, or removing it, asks first if connections use it, and removes them."
    - Watch out: say that a custom point added to one item is closer to the product notes' idea of an
      integration point, but keeps one name everywhere.
    - Related: add **is on** Component, **belongs to** System (custom ones), **is part of** Actual
      State (custom ones defined outside a plan), **is part of** Plan, **is changed by** Plan Change.
  - **`README.md`**: add "; an architect can define custom ones" to each entry.
  - **`ontology.ttl`**: add the same to each class's `rdfs:comment`.

- **Integration** — `integration/integration.md`. From breakdown 4, 5, 6 and 10.
  - **Concept doc**:
    - Description: add that an architect can also make one with a custom pattern, between any two
      items whose points it pairs.
    - Also known as: add "connection".
    - Rules:
      - Change the rule on both ends to add "A custom connection can join different kinds of item:
        the open system, external systems, components, build units, types and members."
      - Replace "It has no name or other details of its own" with "It can have a name and a
        description."
      - Change "at most one link per pair" to add "a custom connection may go each way, unless its
        pattern blocks loops".
      - Change "It's saved in its source build unit's file" to "It's always saved with the system
        when made by hand".
      - Add "A custom connection between code items can be made outside a plan. A refresh never
        changes it; if an end is gone, it's kept with a warning."
      - Add "An end that isn't on the level shown is drawn as a box beside it."
      - Add "A custom connection never causes a missing 'package reference' warning."
    - Watch out: replace "how hand-drawn links fit a refresh is still to be decided" with the refresh
      rule above.
    - Related: add **starts at** Component and **ends at** Component.
  - **`README.md`**: add "or between other items with a custom pattern" to its entry.
  - **`ontology.ttl`**: update `:Integration`'s `rdfs:comment` the same way. Add `:startsAtComponent`
    and `:endsAtComponent`.

- **Component** — `map/component.md`. From breakdown 2.2 and 4.1.
  - **Concept doc**:
    - Rules: add "It can have custom integration points, and be either end of a custom connection.
      Removing it removes those connections."
    - Related: add **has many** Source Integration Point, **has many** Target Integration Point,
      **is the source of** Integration, **is the target of** Integration.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add `:componentHasSourceIntegrationPoints` and
    `:componentHasTargetIntegrationPoints`.

- **Build Unit**, **Type** and **Member** — `map/build-unit.md`, `map/code/type.md` and
  `map/code/member.md`. From breakdown 2.2, 4.1 and 6.
  - **Concept doc** (each):
    - Rules: add "It can also have custom integration points, and be either end of a custom
      connection, inside or outside a plan." For Type and Member, add "If a refresh finds it gone,
      its custom connections are kept with a warning."
    - Related: extend the notes on its points and connections to mention custom ones.
  - **`README.md`**, **`ontology.ttl`**: no change.

- **External System** — `map/external-system.md`. From breakdown 2.2, 4.1 and 5.1.
  - **Concept doc**:
    - Rules: add "It can have custom integration points, and be either end of a custom connection
      with a system, component, build unit, type or member. It's then drawn beside the other end on
      that item's level."
    - Related: extend the notes on its points and connections to mention custom ones.
  - **`README.md`**, **`ontology.ttl`**: no change.

- **System** — `map/system.md`. From breakdown 1, 2.2 and 4.1.
  - **Concept doc**:
    - Rules: add "It can have custom patterns and points, defined by an architect for this system
      only." and "It can be either end of a custom connection."
    - Related: add **defines** Integration Pattern, **defines** Source Integration Point and
      **defines** Target Integration Point.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add `:definesIntegrationPatterns`, `:definesSourceIntegrationPoints` and
    `:definesTargetIntegrationPoints`, each labeled "defines", from `:System`.

- **Actual State** — `map/actual-state.md`. From breakdown 9 and 10.
  - **Concept doc**:
    - Description: add custom patterns and points, and the points added to items.
    - Rules: change "Built-in integration patterns and points aren't" to add "custom ones defined
      outside a plan are".
    - Related: add **has many** Integration Pattern, Source Integration Point and Target Integration
      Point (custom ones defined outside a plan).
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add `:actualStateHasIntegrationPatterns`,
    `:actualStateHasSourceIntegrationPoints` and `:actualStateHasTargetIntegrationPoints`.

- **Plan** — `planning/plan.md`. From breakdown 9.
  - **Concept doc**:
    - Description: add custom patterns and points to what a planner can change.
    - Related: add Integration Pattern, Source Integration Point and Target Integration Point to what
      it **holds**.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add `:planHoldsIntegrationPatterns`, `:planHoldsSourceIntegrationPoints` and
    `:planHoldsTargetIntegrationPoints`.

- **Plan Change** — `planning/plan-change.md`. From breakdown 9.
  - **Concept doc**:
    - Description: add that a change can also be about a custom pattern or point, which isn't on the
      map.
    - Rules: add "Changed patterns and points are listed in their own part of the change list.
      Connections that follow a changed pattern aren't marked." and "An item the plan adds a custom
      point to, or takes one off, is modified." Change "links that touch types and members" in the
      rule on plan-only changes to "'calls', 'inherits' and 'implements' links".
    - Related: add **changes** Integration Pattern, Source Integration Point and Target Integration
      Point.
  - **`README.md`**: add "or changes in the system's custom patterns and points" to its entry.
  - **`ontology.ttl`**: add `:changesIntegrationPattern`, `:changesSourceIntegrationPoint` and
    `:changesTargetIntegrationPoint`.

- **System Folder** — `storage/system-folder.md`. From breakdown 10.
  - **Concept doc**:
    - Description: add custom patterns, points and connections to what it holds.
    - Related: add **holds many** Integration Pattern, Source Integration Point and Target
      Integration Point (custom ones).
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add `:systemFolderHoldsIntegrationPatterns`,
    `:systemFolderHoldsSourceIntegrationPoints` and `:systemFolderHoldsTargetIntegrationPoints`.

- **Code Artifacts Storage** — `storage/code-artifacts-storage.md`. From breakdown 10.1.
  - **Concept doc**:
    - Rules: add custom patterns and points, points added to code items, and custom connections
      between code items to what's always kept in the system folder. Add "A machine that hasn't read
      the code keeps them but doesn't show them."
    - Related: no change.
  - **`README.md`**, **`ontology.ttl`**: no change.

## Non-functional requirements

None. The request doesn't state any, and none is clearly implied.

## Open questions

Each has a suggested answer, to make it quick to agree or disagree. [Q1](#q1), [Q3](#q3) and
[Q7](#q7) shape the feature the most.

<a id="q1"></a>
**Q1.** (Breakdown 2.3) How does a custom point get onto items, and can it be named per item? The
early product notes picture a named point on one item, such as an endpoint.
- (a) Each point is either automatic on every item of its kinds, or added to items one at a time. It
  has the same name everywhere. *(suggested)*
- (b) As (a), and a point added by hand can be given its own name there, such as "POST /orders". An
  item can then have several of the same point.
- (c) Always automatic, as built-in points are.

> **Answer:**

<a id="q2"></a>
**Q2.** (Breakdown 2.2) Which kinds of item can custom points be on?
- (a) The open system, external systems, components, build units, types and members. *(suggested)*
- (b) As (a), plus namespaces, code folders, code files, external packages and package groups.
- (c) Only systems, components and build units. Nothing at code level.

> **Answer:**

<a id="q3"></a>
**Q3.** (Breakdown 4.1) Can a custom connection join two different kinds of item, such as a component
and an external system?
- (a) Yes, whenever the pattern pairs points the two items have. *(suggested, since "within and
  around my system" seems to need it)*
- (b) No, both ends must be the same kind, or both systems, as today.

> **Answer:**

<a id="q4"></a>
**Q4.** (Breakdown 5.1) If Q3 is (a), how does a level show a connection to something that isn't on
it, such as an external system on the level showing components?
- (a) The outside item is drawn as a box beside the level's own items. *(suggested)*
- (b) It isn't drawn there, only on the level where both ends, or closed boxes holding them, are
  shown.

> **Answer:**

<a id="q5"></a>
**Q5.** (Breakdown 4.4) Can custom connections between code items be made outside a plan?
- (a) Yes. They describe the system as it is, in ways the code can't show. *(suggested)*
- (b) No, only in a plan, like other changes to code items.

> **Answer:**

<a id="q6"></a>
**Q6.** (Breakdown 6.1) A refresh finds that a connected code item is gone. What happens to the custom
connection?
- (a) It's kept with a warning until the architect removes it. *(suggested, so handmade work is never
  lost without notice)*
- (b) It's removed.

> **Answer:**

<a id="q7"></a>
**Q7.** (Breakdown 4.5) "Configure custom connections" could mean each connection has details of its
own. What can one record?
- (a) An optional name and description. *(suggested)*
- (b) Nothing beyond its pattern and points, as today.
- (c) As (a), plus fields the pattern defines (text, number, yes/no, a choice, or an item on the map),
  as the early product notes describe. This is a much bigger request.

> **Answer:**

<a id="q8"></a>
**Q8.** (Breakdown 3.2.1) Can a custom pattern pair built-in points, such as "system dependency"?
- (a) No, only custom points. *(suggested, since it keeps built-in connections as they are)*
- (b) Yes. Fewer points to define, but the built-in icons would then ask which pattern to use.

> **Answer:**

<a id="q9"></a>
**Q9.** (Breakdown 3.4.1) Can an architect make a pattern that's only used for rolled-up lines?
- (a) No. *(suggested)*
- (b) Yes.

> **Answer:**

<a id="q10"></a>
**Q10.** (Breakdown 5.2) An end of a custom connection is hidden inside a closed box. Which pattern is
the line drawn with? Built-in patterns always move on to the pattern they roll up into.
- (a) Its own, if its points are allowed on both shown boxes; otherwise the roll-up chain.
  *(suggested, so "publishes events to" still reads that way higher up)*
- (b) Always the roll-up chain, as for built-in patterns.

> **Answer:**

<a id="q11"></a>
**Q11.** (Breakdown 2.4 and 3.5) How much can the architect choose about how points and lines look?
- (a) An icon from a set that comes with the product, the arrowhead, and a solid, dashed or dotted
  line. No color, since green, yellow and red mean plan changes. *(suggested)*
- (b) As (a), plus a line color.
- (c) As (a), plus their own icon images.
- (d) Only the icon, from today's five.

> **Answer:**

<a id="q12"></a>
**Q12.** (Breakdown 8.1) What happens when a definition in use is removed?
- (a) The product asks first, listing the connections, then removes them too. *(suggested)*
- (b) It's refused until nothing uses it.

> **Answer:**

<a id="q13"></a>
**Q13.** (Breakdown 7.1) What happens when a change to a definition would break existing connections?
- (a) It's refused, listing them. *(suggested)*
- (b) The product asks first, then removes them.
- (c) It's allowed, and they show a warning.

> **Answer:**

<a id="q14"></a>
**Q14.** (Breakdown 9.2.1) A plan changes a pattern, such as its name. Are the connections that follow
it marked as changed on the map?
- (a) No, only the pattern is listed as changed. *(suggested)*
- (b) Yes, they're all modified.

> **Answer:**

<a id="q15"></a>
**Q15.** (Breakdown 1.3) Should an architect be able to copy custom patterns and points in from
another system? The early product notes plan for it.
- (a) Later, as its own request. *(suggested)*
- (b) Yes, now.

> **Answer:**

<a id="q16"></a>
**Q16.** (Breakdown 11.1) Can the command-line app define custom patterns and points, or only use
them?
- (a) It can define and use them, as the desktop app can. *(suggested)*
- (b) It can only list and use them.

> **Answer:**

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and
  nothing else is.
- [ ] C4 every open question has an answer. Q1 to Q16 are unanswered; `/mich-clarify-request` asks
  them.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** Component was added to **Domain changes**, since it becomes an end of
connections for the first time. Code Artifacts Storage was added to **Domain changes** because
custom connections between code items are saved with the system. Plan Change's rule on what can only
be done in a plan was corrected, because custom connections between code items would break it.
