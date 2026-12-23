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
- **Code item**: a namespace, code folder, code file, type or member.
- **Field**: a piece of information a custom pattern asks each of its connections to record.

**Today:** every pattern and point is built in and fixed. By hand, an architect can only connect two
build units with "package reference", or two systems with "calls out to". In a plan, they can also
connect types and members with "calls", "inherits" and "implements".

## Clarified terms

None. The request has no absolute terms.

## Breakdown

Marks: **A** is already in the product, **B** is there but needs to change, **C** is new.

1. **How will custom patterns and points get into the system?**
   An architect defines them by hand for the open system. They're never found in the code. **C**
   1. **How will the architect get to them in the desktop app?**
      From a new entry in the Edit menu, **Integration Patterns…**, next to the system's other
      settings. It lists the system's patterns, source points and target points, and lets the
      architect add, edit and remove custom ones. **C**
   2. **How will built-in ones be treated there?**
      They're listed so the architect can see and pick them, but they can't be changed or
      removed. **B**
   3. **How will custom definitions be brought in from another system?**
      They won't, in this request. Each system defines its own. **C** (later) — Answered:
      [Q15](#q15).

2. **How will the architect define a source or target point?**
   By giving it an ID, a name, an icon, the kinds of item it can be on, and how it gets onto those
   items. **C**
   1. **How will IDs and names be checked?**
      By the usual rules: lowercase letters, digits and hyphens for the ID, starting with a letter,
      and a name that isn't blank. Both must be unique among the system's points of the same side
      (source or target), built-in ones included, and names ignore capital letters. A refusal says
      why. **C**
   2. **Which kinds of item can a custom point be on?**
      Every kind: the open system, external systems, components, build units, external packages,
      package groups, namespaces, code folders, code files, types and members. The architect picks
      which for each point. **C** — Answered: [Q2](#q2).
      1. **What does a point on an external package belong to?**
         To the package by its name, whatever the version, as package groups do. The same goes for
         anything inside a package. Upgrading a package keeps its points and connections. **C** —
         Answered: [Q20](#q20).
   3. **How will a point get onto an item?**
      The architect picks one of two ways for each point: on every item of its kinds automatically,
      as built-in points are, or only on the items it's added to by hand. **C** — Answered:
      [Q1](#q1).
      1. **How will the architect add a point to one item?**
         From the item's right-click menu, picking from the custom points allowed on that kind of
         item, or while drawing a connection to it (4.3). **C**
      2. **How will it be named there?**
         The architect can give it its own name on that item, such as "POST /orders". Without one,
         it shows the point's usual name. **C** — Answered: [Q1](#q1).
      3. **How many of the same point can one item have?**
         Any number, as long as each shows a different name there, ignoring capital letters. An
         automatic point is on an item once and can't be named there. **C** — Answered: [Q1](#q1).
      4. **How will they rename it or take it off?**
         From the same menu. Renaming keeps its connections. If connections use it, taking it off
         asks first (8.1) and removes them too. An automatic point can't be taken off one item, as
         today. **C**
      5. **What happens to it when the item changes?**
         It stays through a rename or move made in the product, and goes when the item is removed.
         A change found by reading the code is covered in 6. **C**
   4. **How will the architect pick the icon?**
      From a set that comes with the product, bigger than today's five, or by bringing in their own
      image. An image that can't be read is refused, saying why. The system keeps its own copy, so
      everyone who gets the system sees it. **C** — Answered: [Q11](#q11).

3. **How will the architect define a pattern?**
   By giving it an ID, a name, an optional description, the point pairs it connects, whether it
   blocks loops, what it rolls up into, whether it's roll-up only, its fields, and how its lines
   look. **C**
   1. **How will IDs and names be checked?**
      As for points (2.1), among the system's patterns, built-in ones included. **C**
   2. **How will the architect pick its pairs?**
      By choosing a source point and a target point for each. A pattern needs at least one pair, and
      one source point can pair with several target points. **C**
      1. **Which points can it pair?**
         Custom and built-in ones. Built-in points keep their own rules: the kinds of item they're
         on, being automatic, and blocking loops. **C** — Answered: [Q8](#q8).
      2. **How does that affect built-in patterns?**
         They don't change. An icon that only offered a built-in pattern may now offer custom ones
         too (4.2). "Referrer", which is never offered today, is offered once a pattern that can be
         drawn uses it. **B**
   3. **How will loops be handled?**
      The architect chooses whether the pattern blocks loops; a new one doesn't. If it does, or its
      source point does, a connection that would lead back to its source is refused with today's
      message. The check looks only at connections of the same pattern, as today. **B**
   4. **How will the architect choose what it rolls up into?**
      They name one other pattern, built-in or custom, or none. A chain of roll-ups can't lead back
      to where it started, and that's refused, saying why. The rule exists today, but only for
      built-in patterns. **B**
      1. **Can the architect make a pattern that's only for rolled-up lines?**
         Yes, by marking it roll-up only, as "references" is. No connection can be made with it. It
         has no fields. **C** — Answered: [Q9](#q9).
   5. **How will its lines look?**
      The architect picks the arrowhead (open or hollow) and the line (solid, dashed or dotted).
      There's no color choice, since green, yellow and red mean plan changes. **C** — Answered:
      [Q11](#q11).
   6. **How will the architect define its fields?**
      By adding any number of them, each with a name that's unique in the pattern, a kind, and
      whether it's required. The kinds are text, number, yes/no, a choice from a list the architect
      writes, or an item on the map. **C** — Answered: [Q7](#q7) and [Q17](#q17).

4. **How will the architect make a connection with a custom pattern?**
   The way connections are made today: hover over an item, then drag or click from one of its source
   point icons to another item. Items that can be the target show their target point's icon; others
   show why not. An item with several named points shows each, with its name on hover. **B**
   1. **What can the two ends be?**
      Two different items, of the same kind or not, such as a component and an external system.
      Today both must be build units, systems, or types and members. **B** — Answered:
      [Q3](#q3).
   2. **What if more than one pattern or target point fits?**
      The product asks which one, showing the pattern and target point names. Today only one ever
      fits, so it never asks. **C**
   3. **What if the target could have the point but it hasn't been added there?**
      The item can still be picked. The product offers to add the point as part of making the
      connection, and lets the architect name it. If they back out, nothing is added. **C** —
      Answered: [Q18](#q18).
      1. **What if the item has the point already, but the architect needs another, such as a second
         endpoint?**
         The choice in 4.2 also offers adding a new one. **C**
   4. **How many connections can join the same two items?**
      One for each pattern and pair of points in each direction. Two named points on an item count as
      different points. A pattern that blocks loops allows only one direction. **B**
   5. **Can code items be connected outside a plan?**
      Yes, with custom patterns. These connections describe what the code can't show, such as a web
      page calling an endpoint over HTTP. "Calls", "inherits" and "implements" can still only be made
      by hand in a plan. **B** — Answered: [Q5](#q5).
   6. **What will a connection record besides its pattern and points?**
      An optional name, an optional description, and a value for each of the pattern's fields. This
      is for custom patterns only; built-in connections record nothing more, as today. **C** —
      Answered: [Q7](#q7).
      1. **When are they filled in?**
         If the pattern has required fields, the product asks for them before the connection is made,
         and backing out makes nothing. The rest can be filled in then or later. **C** — Answered:
         [Q17](#q17).
      2. **How will the architect see and change them?**
         With **Edit** in the line's right-click menu. When this app can't change the system, the
         same place shows them read-only. A required field can't be saved empty. The connection's
         name shows on the line after the pattern's name. **C**
      3. **What if a field points to an item on the map that's later removed?**
         The value is emptied. If the field is required, the connection shows the warning in
         7.2. **C**
   7. **How will the architect remove a connection?**
      From its right-click menu, or by selecting it and pressing Delete. It doesn't ask first. The
      points it used stay. **A**

5. **How will custom connections be shown on the map?**
   As a line with an arrowhead from source to target, labeled with the pattern's name. **B**
   1. **What if one end isn't shown on the level being viewed?**
      The outside item is drawn as a box beside the level's own items, as other build units and
      external packages already are when viewing a build unit's code. An example is an external
      system beside the components it connects to. **B** — Answered: [Q4](#q4).
      1. **What if the item belongs to the grouping the window isn't using?**
         A connection to a namespace isn't drawn on code levels grouped by folder, and one to a code
         folder or file isn't drawn on those grouped by namespace. Higher levels, where it's hidden
         inside a closed box, show it either way. **C**
   2. **What if an end is hidden inside a closed box?**
      The line ends at the closed box. It keeps its own pattern if that pattern's points are allowed
      on both shown boxes. If not, it follows the roll-up chain as today, ending as a plain line when
      nothing in the chain fits. **B** — Answered: [Q10](#q10).
      1. **Can a custom connection cause the "missing package reference" warning?**
         No. That warning means the code uses a build unit no "package reference" joins. A connection
         made by hand says nothing about that. **B**
   3. **How will the architect see what's in a rolled-up line?**
      With today's breakdown, which lists custom patterns and their counts too. **B**
   4. **How will the architect hide a custom pattern's labels?**
      With today's label toggles in the View menu, which list every pattern. **B**

6. **How will custom connections stay right when the code is read again?**
   A refresh never adds or changes one. **B**
   1. **What if a connected item is gone after a refresh?**
      The connection is removed, with its name, description and field values. Custom points added to
      that item go too. This covers code items, external packages the code no longer uses, and
      package groups a refresh empties. **C** — Answered: [Q6](#q6).
      1. **How will the architect find out?**
         Not decided yet. **C** — Open: [Q19](#q19).
      2. **Does an item renamed or moved in the code count as gone?**
         It does today, for everything read from the code. The architect wants to reconsider this, so
         it isn't decided. The answer may change 6.1. **B** — Open: [Q21](#q21).

7. **How will the architect change a definition?**
   By editing it in the same place. Every connection that uses it shows the change, and changing an
   ID keeps its connections. **C**
   1. **What if the change would break connections already made?**
      The product asks first, listing what would go (8.1.1). If the architect continues, the
      connections that no longer fit are removed. Examples are dropping a pair or an item kind in
      use, making the pattern roll-up only, or blocking loops when there's already one, which removes
      every connection that's part of a loop. **C** — Answered: [Q13](#q13).
   2. **What if a new or changed field is required, and existing connections have no value for it?**
      They're kept and show a warning until it's filled in. **C** — Answered: [Q17](#q17).
   3. **What if a field in use is removed, changes kind, or loses one of its choices?**
      The product asks first, in the same way. If the architect continues, the values that no longer
      fit are dropped and the connections are kept. **C** — Answered: [Q13](#q13).

8. **How will the architect remove a definition?**
   From the same place. **C**
   1. **What if it's in use?**
      The product asks first, listing the connections that would go. If the architect continues, they
      are removed too. Removing a point also drops its pairs, and is refused if that would leave a
      pattern with none. Patterns that rolled up into a removed pattern roll up into
      nothing. **C** — Answered: [Q12](#q12).
      1. **How long can the list get?**
         It shows at most 5 connections, then how many more there are. Every question in this request
         that lists connections does the same. **C** — Answered: [Q12](#q12).
   2. **What about removing an item that has custom connections?**
      They go with it, both ways. Removals that already ask list them by pattern, as today.
      Ungrouping a package group, which doesn't ask today, asks when it has custom
      connections. **B**

9. **How will all this work with plans?**
   While a plan is open, changes go into the plan; otherwise they go into the actual state. This
   covers patterns, points, points added to items, and connections. **B**
   1. **How will custom connections in a plan be shown?**
      With today's plan colors, change list entries and Revert Change. One whose name, description or
      field values the plan changes is modified. **B**
   2. **How will changed definitions be shown?**
      In the change list, in a part of its own, since they aren't on the map. Each can be
      reverted. **C**
      1. **Will connections that follow a changed pattern be marked as changed?**
         No. Only the pattern is listed. Connections the change removes are shown as removed.
         **C** — Answered: [Q14](#q14).
   3. **How will adding, renaming or taking off a point on an item be shown?**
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
       Custom connections and points on code items, external packages and package groups are still
       saved with the system, because they're made by hand. A machine that hasn't read that code, or
       doesn't have that package group, keeps them but doesn't show them. They go only when a machine
       that had the item finds it gone. This follows the answer request 033 got for nodes placed in
       regions. **C**

11. **How will the command-line app work with them?**
    1. **How will it define them?**
       It can list, add, edit, remove and revert custom patterns, their fields and points, and add,
       rename and take off points on items, with the same rules. It doesn't stop to ask; it reports
       everything that was removed along the way. **C** — Answered: [Q16](#q16).
    2. **How will it make connections with them?**
       With today's link commands, which already take a pattern and points. They'd accept custom
       ones, the new kinds of ends, a name for a point to add, and the connection's name, description
       and field values. A missing required value is refused, saying which. **B**
    3. **How will it list them?**
       Today's pattern list includes custom ones, with their fields, and says which are custom.
       **B**

## Domain model

### Concepts

| Concept | Status |
| --- | --- |
| Pattern Field | **new** |
| Integration Pattern | documented (gains custom ones) |
| Source Integration Point, Target Integration Point | documented (gain custom ones) |
| Integration | documented (the request's "connection") |
| System, External System, Component, Build Unit | documented |
| External Package, Package Group | documented |
| Namespace, Code Folder, Code File, Type, Member | documented |
| Actual State | documented |
| Plan, Plan Change | documented |
| System Folder, Code Artifacts Storage, Edit Lock | documented |

"Custom" and "built-in" are two origins of the same concept, not concepts of their own. A
connection's name, description and field values are its details. So is the name a point has on one
item.

### Behavior

**Define a point** (1, 2)
- Relationships: an architect defines a source or target point *for* a system. It can be *on* the
  kinds of item it names.
- Policies: ID and name are unique on their side, built-in ones included. A point is on an item only
  if it's allowed on that kind. Built-in points can't be changed.
- Events: when an automatic point is defined, every item of its kinds has it.

**Add a point to an item** (2.3, 4.3)
- Relationships: an architect adds a custom point *to* an item, or takes it *off* one.
- Policies: only points that aren't automatic can be added, named or taken off. An item can have the
  same point several times, if each shows a different name. A point on an external package belongs to
  every version.
- Events: when a connection is drawn to an item without its target point, the product offers to add
  it. When a point in use is taken off, its connections there go too, after asking. When the item is
  removed, its points go.

**Define a pattern** (3)
- Relationships: a pattern pairs source points *with* target points, rolls up *into* at most one
  other pattern, and has any number of fields. It belongs *to* a system.
- Policies: it needs at least one pair, of custom or built-in points. A roll-up chain can't loop. If
  the pattern or source point blocks loops, no connection may lead back to its source through that
  pattern. If it's roll-up only, no connection can be made with it.

**Connect two items** (4)
- Relationships: a connection goes *from* a source point on one item *to* a target point on another,
  *following* a pattern. It holds a value *for* each of the pattern's fields.
- Policies: the pattern must pair the two points. The ends are different items, of any kinds. There's
  at most one per pattern, pair of points and direction. If more than one fits, the architect picks.
  It's only made once its required fields are filled in.
- Events: when either end is removed, the connection goes. When an item a field points to is removed,
  that value is emptied.

**Show a connection** (5)
- Relationships: a connection is drawn *between* the boxes that show its ends.
- Policies: if an end is outside the level, it's drawn as a box beside it. If an end is hidden, the
  line ends at the closed box around it, with its own pattern if that fits. Custom connections never
  cause a missing "package reference" warning.

**Read the code again** (6)
- Policies: a refresh never adds or changes a custom connection.
- Events: when a refresh finds an end gone, the connection and the points added there go. How the
  architect is told ([Q19](#q19)) and whether a renamed item counts as gone ([Q21](#q21)) are open.

**Change or remove a definition** (7, 8)
- Relationships: connections follow the pattern being changed.
- Policies: if connections or field values would be lost, the product asks first, listing at most 5
  connections and how many more. If a required field has no value, the connection shows a warning.
- Events: when the architect continues, those connections or values go.

**Plan and save** (9, 10)
- Relationships: a plan holds changes *to* patterns, points and connections. The system folder holds
  the custom ones.
- Policies: if a plan is open, changes go into it. Only the app holding the edit lock can make them.
- Events: when a plan is opened, its changes are checked against the actual state.

## Domain changes

The refresh rules below (marked *open*) may change with the answers to [Q19](#q19) and [Q21](#q21).

### Adds

- **Pattern Field** (`Integration`) — a piece of information a custom integration pattern asks each
  of its connections to record, with a name, a kind (text, number, yes/no, a choice, or an item on
  the map) and whether it's required. From breakdown 3.6, 4.6 and 7.
  `/mich-docs-init-domain-concept "Pattern Field" Integration`

### Renames, retires

None.

### Redefines

Relationships to Pattern Field in `ontology.ttl` are added by the concept skill.

- **Integration Pattern** — `integration/integration-pattern.md`. From breakdown 1, 3, 5.2, 7, 8 and
  9.
  - **Concept doc**:
    - Description: replace "They aren't saved with a system and can't be changed; patterns users
      define themselves come later" with "Built-in patterns aren't saved with a system and can't be
      changed. An architect can also define custom patterns for a system, giving each an ID, a name,
      an optional description, its point pairs, whether it blocks loops, what it rolls up into,
      whether it's roll-up only, its fields, and its arrowhead and line style."
    - Rules: replace "users can't see, change or remove them" with "users can see them but not change
      or remove them". Replace the rule on roll-ups arriving later with "A custom pattern's creator
      picks its roll-up." Add:
      - "A custom pattern's ID and name are unique among the system's patterns, built-in ones
        included."
      - "It needs at least one pair, and can pair custom and built-in points."
      - "A hidden custom connection keeps its own pattern if the pattern's points are allowed on both
        shown boxes; otherwise it follows the roll-up chain."
      - "Removing one in use, or changing it so existing connections no longer fit, asks first,
        listing at most 5 connections and how many more, then removes them."
    - Watch out: say custom patterns and their fields are now stored per system, that a connection
      fills the fields in rather than an integration point as the product notes describe, and that
      importing patterns isn't built.
    - Related: add **has many** Pattern Field (custom ones), **belongs to** System (custom ones),
      **is part of** Actual State (custom ones defined outside a plan), **is part of** Plan, **is
      changed by** Plan Change.
  - **`README.md`**: after the built-in list, add "; an architect can define custom ones for a
    system".
  - **`ontology.ttl`**: add the same to `:IntegrationPattern`'s `rdfs:comment`.

- **Source Integration Point** and **Target Integration Point** —
  `integration/source-integration-point.md` and `integration/target-integration-point.md`. From
  breakdown 2, 3.2, 4.3, 7 and 8.
  - **Concept doc** (each):
    - Description: add "An architect can also define custom points for a system, each with an ID, a
      name, an icon (from the product's set or their own image) and the kinds of item it can be on."
    - Rules: add:
      - "A custom point can be set up for any kind of item."
      - "It's either automatic, or only on the items it's added to by hand. One added by hand can
        have its own name there, and an item can have several of the same point with different names."
      - "Its ID and name are unique among the system's points of its side, built-in ones included."
      - "On an external package, it belongs to every version."
      - "Taking it off an item, or removing it, asks first if connections use it, and removes them."
      - "Custom patterns can pair built-in points, which keep their own rules."
    - Rules, source point only: replace '"referrer" is never offered' with '"referrer" is offered
      only when a custom pattern that isn't roll-up only uses it'.
    - Rules, target point only: change the rule that "referenced" and "package" on a package group
      are used only when lines roll up to add "or by custom patterns". Add "Drawing a connection to
      an item that could have the point but doesn't offers to add it."
    - Watch out: say that a custom point named on an item is the named place the product notes
      describe, but its fields are on the connection.
    - Related: add **is on** Component, External Package, Namespace, Code Folder and Code File;
      **belongs to** System (custom ones); **is part of** Actual State (custom ones defined outside a
      plan); **is part of** Plan; **is changed by** Plan Change.
  - **`README.md`**: add "; an architect can define custom ones" to each entry.
  - **`ontology.ttl`**: add the same to each class's `rdfs:comment`.

- **Integration** — `integration/integration.md`. From breakdown 4, 5, 6 and 10.
  - **Concept doc**:
    - Description: add that an architect can also make one with a custom pattern, between any two
      items whose points it pairs.
    - Also known as: add "connection".
    - Rules:
      - Change the rule on both ends to add "A custom connection can join any two different items, of
        any kinds."
      - Replace "It has no name or other details of its own" with "One made with a custom pattern can
        have a name and a description, and a value for each of the pattern's fields. Required fields
        must be filled in before it's made; one left without a value by a later change shows a
        warning."
      - Change "at most one link per pair" to add "a custom connection may go each way, unless loops
        are blocked, and differently named points count as different points".
      - Change "no saved link ends at a group" to add "except a custom connection".
      - Change "It's saved in its source build unit's file" to "It's always saved with the system
        when made by hand".
      - Add "A custom connection between code items can be made outside a plan. A refresh never adds
        or changes one, and removes it if an end is gone." (*open*)
      - Add "An end that isn't on the level shown is drawn as a box beside it, unless it belongs to
        the grouping the window isn't using."
      - Add "A custom connection never causes a missing 'package reference' warning."
    - Watch out: replace "how hand-drawn links fit a refresh is still to be decided" with the refresh
      rule above. (*open*)
    - Related: add **starts at** and **ends at** Component, External Package, Package Group,
      Namespace, Code Folder and Code File. Add **has a value for** Pattern Field.
  - **`README.md`**: add "or between any two items with a custom pattern" to its entry.
  - **`ontology.ttl`**: update `:Integration`'s `rdfs:comment` the same way. Add a "starts at" and an
    "ends at" relationship to each of those six kinds, named as today's are (such as
    `:startsAtComponent`).

- **Component** — `map/component.md`. From breakdown 2.2 and 4.1.
  - **Concept doc**:
    - Rules: add "It can have custom integration points, and be either end of a custom connection.
      Removing it removes those connections."
    - Related: add **has many** Source Integration Point, **has many** Target Integration Point,
      **is the source of** Integration, **is the target of** Integration.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add `:componentHasSourceIntegrationPoints` and
    `:componentHasTargetIntegrationPoints`.

- **Build Unit**, **Namespace**, **Code Folder**, **Code File**, **Type** and **Member** —
  `map/build-unit.md`, `map/code/namespace.md`, `map/code/code-folder.md`, `map/code/code-file.md`,
  `map/code/type.md` and `map/code/member.md`. From breakdown 2.2, 4.1, 5.1.1 and 6.
  - **Concept doc** (each):
    - Rules: add "It can also have custom integration points, and be either end of a custom
      connection, inside or outside a plan." For all but Build Unit, add "If a refresh finds it gone,
      its custom points and connections go too." (*open*) For Namespace, Code Folder and Code File,
      add "Its custom connections are drawn on code levels only in windows using its grouping."
    - Related: extend the notes on its points and connections to mention custom ones. For Namespace,
      Code Folder and Code File, add **is the source of** and **is the target of** Integration.
  - **`README.md`**, **`ontology.ttl`**: no change.

- **External Package** and **Package Group** — `map/external-package.md` and
  `map/package-group.md`. From breakdown 2.2, 6.1, 8.2 and 10.1.
  - **Concept doc** (each):
    - Rules: change "No saved link ends at one" (External Package) and "No saved link ends at a
      group" (Package Group) to add "except a custom connection". Add "It can have custom integration
      points, saved with the system even when code artifacts are kept on each machine only." For
      External Package, add "They belong to the package by its name, so to every version, and go when
      the code no longer uses the package." (*open*) For Package Group, change "Ungroup doesn't ask
      first" to add "unless it has custom connections, which go with it".
    - Related: extend the notes on its points to mention custom ones. Add **is the source of** and
      **is the target of** Integration.
  - **`README.md`**, **`ontology.ttl`**: no change.

- **External System** — `map/external-system.md`. From breakdown 2.2, 4.1 and 5.1.
  - **Concept doc**:
    - Rules: add "It can have custom integration points, and be either end of a custom connection
      with any other item. It's then drawn beside the other end on that item's level."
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

- **Actual State** — `map/actual-state.md`. From breakdown 6, 9 and 10.
  - **Concept doc**:
    - Description: add custom patterns and points, and the points added to items.
    - Rules: change "Built-in integration patterns and points aren't" to add "custom ones defined
      outside a plan are". Add "A refresh that finds an item gone removes its custom points and
      connections." (*open*)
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
      Connections that follow a changed pattern aren't marked, unless the change removes them." Add
      "An item is modified when the plan adds a custom point to it, renames one there or takes one
      off." Add "A custom connection is modified when the plan changes its name, description or field
      values." Change "links that touch types and members" in the rule on plan-only changes to
      "'calls', 'inherits' and 'implements' links".
    - Related: add **changes** Integration Pattern, Source Integration Point and Target Integration
      Point.
  - **`README.md`**: add "or changes in the system's custom patterns and points" to its entry.
  - **`ontology.ttl`**: add `:changesIntegrationPattern`, `:changesSourceIntegrationPoint` and
    `:changesTargetIntegrationPoint`.

- **System Folder** — `storage/system-folder.md`. From breakdown 2.4 and 10.
  - **Concept doc**:
    - Description: add custom patterns, points (with any icons brought in) and connections to what it
      holds.
    - Related: add **holds many** Integration Pattern, Source Integration Point and Target
      Integration Point (custom ones).
  - **`README.md`**: no change.
  - **`ontology.ttl`**: add `:systemFolderHoldsIntegrationPatterns`,
    `:systemFolderHoldsSourceIntegrationPoints` and `:systemFolderHoldsTargetIntegrationPoints`.

- **Code Artifacts Storage** — `storage/code-artifacts-storage.md`. From breakdown 10.1.
  - **Concept doc**:
    - Rules: add custom patterns and points, points added to any item, and custom connections to
      what's always kept in the system folder. Add "A machine without the item at one end keeps them
      but doesn't show them."
    - Related: no change.
  - **`README.md`**, **`ontology.ttl`**: no change.

## Non-functional requirements

None. The request doesn't state any, and none is clearly implied.

## Open questions

Each has a suggested answer, to make it quick to agree or disagree. Q17 to Q21
came up while answering the first 16. [Q19](#q19) and [Q21](#q21) are still open.

<a id="q1"></a>
**Q1.** (Breakdown 2.3) How does a custom point get onto items, and can it be named per item? The
early product notes picture a named point on one item, such as an endpoint.
- (a) Each point is either automatic on every item of its kinds, or added to items one at a time. It
  has the same name everywhere. *(suggested)*
- (b) As (a), and a point added by hand can be given its own name there, such as "POST /orders". An
  item can then have several of the same point.
- (c) Always automatic, as built-in points are.

> **Answer:** (b) As (a), and a point added by hand can be given its own name there.

<a id="q2"></a>
**Q2.** (Breakdown 2.2) Which kinds of item can custom points be on?
- (a) The open system, external systems, components, build units, types and members. *(suggested)*
- (b) As (a), plus namespaces, code folders, code files, external packages and package groups.
- (c) Only systems, components and build units. Nothing at code level.

> **Answer:** (b) Every kind of item.

<a id="q3"></a>
**Q3.** (Breakdown 4.1) Can a custom connection join two different kinds of item, such as a component
and an external system?
- (a) Yes, whenever the pattern pairs points the two items have. *(suggested, since "within and
  around my system" seems to need it)*
- (b) No, both ends must be the same kind, or both systems, as today.

> **Answer:** (a) Yes, whenever the pattern pairs points the two items have.

<a id="q4"></a>
**Q4.** (Breakdown 5.1) If Q3 is (a), how does a level show a connection to something that isn't on
it, such as an external system on the level showing components?
- (a) The outside item is drawn as a box beside the level's own items. *(suggested)*
- (b) It isn't drawn there, only on the level where both ends, or closed boxes holding them, are
  shown.

> **Answer:** (a) The outside item is drawn as a box beside the level's own items.

<a id="q5"></a>
**Q5.** (Breakdown 4.4) Can custom connections between code items be made outside a plan?
- (a) Yes. They describe the system as it is, in ways the code can't show. *(suggested)*
- (b) No, only in a plan, like other changes to code items.

> **Answer:** (a) Yes, outside a plan too.

<a id="q6"></a>
**Q6.** (Breakdown 6.1) A refresh finds that a connected code item is gone. What happens to the custom
connection?
- (a) It's kept with a warning until the architect removes it. *(suggested, so handmade work is never
  lost without notice)*
- (b) It's removed.

> **Answer:** (b) It's removed. This may be revisited with [Q21](#q21).

<a id="q7"></a>
**Q7.** (Breakdown 4.5) "Configure custom connections" could mean each connection has details of its
own. What can one record?
- (a) An optional name and description. *(suggested)*
- (b) Nothing beyond its pattern and points, as today.
- (c) As (a), plus fields the pattern defines (text, number, yes/no, a choice, or an item on the map),
  as the early product notes describe. This is a much bigger request.

> **Answer:** (c) A name, a description, and fields the pattern defines.

<a id="q8"></a>
**Q8.** (Breakdown 3.2.1) Can a custom pattern pair built-in points, such as "system dependency"?
- (a) No, only custom points. *(suggested, since it keeps built-in connections as they are)*
- (b) Yes. Fewer points to define, but the built-in icons would then ask which pattern to use.

> **Answer:** (b) Yes, built-in points too.

<a id="q9"></a>
**Q9.** (Breakdown 3.4.1) Can an architect make a pattern that's only used for rolled-up lines?
- (a) No. *(suggested)*
- (b) Yes.

> **Answer:** (b) Yes.

<a id="q10"></a>
**Q10.** (Breakdown 5.2) An end of a custom connection is hidden inside a closed box. Which pattern is
the line drawn with? Built-in patterns always move on to the pattern they roll up into.
- (a) Its own, if its points are allowed on both shown boxes; otherwise the roll-up chain.
  *(suggested, so "publishes events to" still reads that way higher up)*
- (b) Always the roll-up chain, as for built-in patterns.

> **Answer:** (a) Its own, if its points are allowed on both shown boxes; otherwise the roll-up chain.

<a id="q11"></a>
**Q11.** (Breakdown 2.4 and 3.5) How much can the architect choose about how points and lines look?
- (a) An icon from a set that comes with the product, the arrowhead, and a solid, dashed or dotted
  line. No color, since green, yellow and red mean plan changes. *(suggested)*
- (b) As (a), plus a line color.
- (c) As (a), plus their own icon images.
- (d) Only the icon, from today's five.

> **Answer:** (c) An icon from the product's set or their own image, the arrowhead, and the line style.
> No color.

<a id="q12"></a>
**Q12.** (Breakdown 8.1) What happens when a definition in use is removed?
- (a) The product asks first, listing the connections, then removes them too. *(suggested)*
- (b) It's refused until nothing uses it.

> **Answer:** (a) It asks first, then removes them too. If there are more than 5 connections, the list
> shows 5 of them and how many more there are.

<a id="q13"></a>
**Q13.** (Breakdown 7.1) What happens when a change to a definition would break existing connections?
- (a) It's refused, listing them. *(suggested)*
- (b) The product asks first, then removes them.
- (c) It's allowed, and they show a warning.

> **Answer:** (b) It asks first, then removes them.

<a id="q14"></a>
**Q14.** (Breakdown 9.2.1) A plan changes a pattern, such as its name. Are the connections that follow
it marked as changed on the map?
- (a) No, only the pattern is listed as changed. *(suggested)*
- (b) Yes, they're all modified.

> **Answer:** (a) No, only the pattern is listed as changed.

<a id="q15"></a>
**Q15.** (Breakdown 1.3) Should an architect be able to copy custom patterns and points in from
another system? The early product notes plan for it.
- (a) Later, as its own request. *(suggested)*
- (b) Yes, now.

> **Answer:** (a) Later, as its own request.

<a id="q16"></a>
**Q16.** (Breakdown 11.1) Can the command-line app define custom patterns and points, or only use
them?
- (a) It can define and use them, as the desktop app can. *(suggested)*
- (b) It can only list and use them.

> **Answer:** (a) It can define and use them.

<a id="q17"></a>
**Q17.** (Breakdown 3.6, 4.6.1 and 7.2) Can a pattern's field be required?
- (a) No, fields are always optional. *(suggested)*
- (b) Yes. Drawing a connection asks for required fields before it's made. Existing connections with a
  newly required field empty show a warning.

> **Answer:** (b) Yes, a field can be required.

<a id="q18"></a>
**Q18.** (Breakdown 4.3) A connection is drawn to an item that could have the target point, but nobody
has added it there. What happens?
- (a) The product offers to add the point as part of making the connection, and lets the architect
  name it. *(suggested)*
- (b) It's refused. The architect adds the point first.

> **Answer:** (a) It offers to add the point.

<a id="q19"></a>
**Q19.** (Breakdown 6.1.1) A refresh removes custom connections whose item is gone. How is the
architect told? Decide [Q21](#q21) first, since it changes what gets removed.
- (a) Afterwards: the product lists what went, at most 5 and how many more. In the desktop app it's
  unsaved work, so it can still be discarded. *(suggested)*
- (b) Before: the refresh asks, and saying no cancels it.
- (c) Not at all.

> **Answer:**
>
> Put off by the architect, to reconsider first whether a renamed item counts as gone.

<a id="q20"></a>
**Q20.** (Breakdown 2.2.1) The map shows one box per version of an external package. Does a custom
connection belong to the package or to one version?
- (a) The package, by name. If several versions are shown, the line goes to each. *(suggested)*
- (b) One version. Upgrading the package removes the connection.

> **Answer:** (a) The package, whatever the version.

<a id="q21"></a>
**Q21.** (Breakdown 6.1.2) Does an item renamed or moved in the code count as gone? Today it does: a
refresh sees one item gone and a new one, so its custom connections, named points and field values
would be lost.
- (a) No, when the product can tell. If a refresh finds an item with custom points or connections gone
  and a likely match among the new ones, it asks whether they're the same, and carries everything over
  if so. *(suggested)*
- (b) No. Whatever was attached to a missing item is kept with a warning, and the architect moves it
  to another item or removes it. This would replace the answer to [Q6](#q6).
- (c) Yes, as today.

> **Answer:**

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and
  nothing else is.
- [ ] C4 every open question has an answer. [Q19](#q19) and [Q21](#q21) are unanswered.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** Pattern Field was added as a new concept, since fields are now defined,
filled in and changed on their own. External Package, Package Group, Namespace, Code Folder and Code
File were added to the domain model and **Domain changes**, because custom points can be on every kind
of item. The documented rules that no saved link ends at a package or package group, and that
ungrouping never asks, were changed to allow custom connections. Q21 was split out of Q19.
