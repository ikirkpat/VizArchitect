# Request: Scope into a method to see its method flow

**Source:** reported directly

> I want to scope into a method and be presented with a state diagram of it's exploded stack trace
> so that I can see all the code nodes involved in a method.
>
> This will render the following, laying it out in this order:
>
> 1. The method this scope
> 2. A branching out of each code reference (the connection line and node being referenced).
>    * If statements should be represented as decisions (1 shape for each condition in a whole
>      if...else if... else if... else sequence).
>    * Loops should be represented
>    * Members (methods, properties, etc) should be shown inside a box representing their class.
>      - The class will have it's context represented in it's label typed out instead of it being
>        nested in the sequence of parents like in other views.
>      - A class might be called (and therefor show up) multiple times in various parts of the
>        state diagram. Selecting a class will highlight all of it's boxes shown in the view so the
>        user can easily see where it's used. Do the same thing for all nodes in this view (i.e.
>        methods, properties, etc).
> 3. For each node being referenced, repeat steps 1 and 2 recursively.
>
> If a connection reaches an external node, don't try to evaluate that further. Treat that as a
> leaf node in the state diagram.

**Feedback** (added 2026-12-03): a low-fidelity sketch of the view ("exact shapes used are not
prescriptive"). It shows `DeleteItems` at the top, fanning out left to right to `GetItems`,
`ValidateItems` and a `Valid?` decision. `GetItems` leads to `GetItemsFromDB` inside a
`Database.ItemRepository` class box. `ValidateItems` leads to a `For Each Item` loop node, which
leads to `Validate` inside a `Business.ItemValidator` class box. The decision's branches lead to a
second `DeleteItems` (which leads to `DeleteItemsFromDB` inside another
`Database.ItemRepository` class box) and to `Return`. `GetItems`, `ValidateItems` and the second
`DeleteItems` belong to the same class as the scoped method, so they have no class box.

**Feedback** (added 2026-12-04):

> Make it so when you scope into a method, it starts with only calls made directly from the method
> you scoped into expanded. Everything else should be collapsed.
>
> Also, make it so if you double click a class in the method flow view, it scopes you to that class
> as on the other levels.
>
> Also, add a back and forward button like in a browser in the app that keeps track of where you've
> been so you can jump in and out of scopes easier.

The A/B/C marks describe the product before this request. Breakdown 3.9, 3.10 and 9 come from this
feedback.

**Terms used below**

- **Method flow**: the request's "state diagram of its exploded stack trace". The view an architect
  gets by scoping into a method. It's a tree: the scoped method at the top, its steps fanning out
  below it from left to right in the order the code is written, and each used method fanning out
  into its own steps, and so on down.
- **Step**: one node a method's flow fans out to: a member use, a decision, a loop, a try block or
  an exit.
- **Member use**: the request's "code reference". One spot in a method's code where it uses a
  member: calls a method or operator, creates an object, or reads or writes a property, field or
  event. A method that uses the same member three times has three member uses. This is not the same
  as a "calls" link (see **Watch out** in the domain model).
- **Decision**: one diamond standing for a whole `if … else if … else` chain, or a `switch`, `?:`,
  `?.` or `??`, with one branch per condition (and one for the `else` or default). It's also used
  for a call whose code isn't known until the program runs (an interface or overridable method),
  with one branch per implementation.
- **Loop**: a node standing for a part of a method's code that repeats. The repeated steps fan out
  from it.
- **Try block**: a node standing for a `try … catch … finally`, drawn differently from a decision,
  with the normal path and each catch (and the `finally`) as its branches.
- **Exit**: an end node where a method leaves early: `return`, `throw` or `break`.
- **Inner function**: a lambda, local function or query expression. In a method flow only, it's
  drawn as a member of the class it's written in, named with the method that declares it as a
  prefix, under the call it's passed to.
- **Class box**: a box in the method flow standing for the type that holds a used member. Its label
  spells out where the type lives, "Build unit › Namespace.Type" (or the external package and
  version in place of the build unit), instead of nesting it inside boxes for its component, build
  unit and namespace, as other levels do. Members of the scoped method's own type have no class
  box.
- **Copy**: the same item drawn more than once in one method flow. A type, member, decision, loop
  or other step can have many copies, because it's used, or its method is expanded, in several
  places.
- **Leaf**: a node in the method flow that isn't expanded any further.
- **Arrow back**: a line from a member use back up to an earlier copy of the same method higher up
  the same path, drawn instead of expanding it again, so recursion (A uses B uses A) stops.
- **Scope into**: the request's word for drilling into a box to see what's inside it, as the
  architect does today with systems, components and build units.
- **Place**: one level of the map the architect has gone to: the world view, a system, a component,
  a build unit, a namespace, folder or type scope, or a method flow (OQ33).
- **Back / Forward**: two buttons, as in a web browser, that take the architect to the place they
  were before, and then again to the place they came back from.
- **Shown / drawn now**: on screen right now, not hidden inside a branch the architect has
  collapsed.

**Absolute terms** (clarified with the user):

- "so that I can see **all** the code nodes involved in a method": only the **public** types and
  members, the same ones the rest of the map shows, plus inner functions (OQ7). Private and
  internal members aren't drawn as their own nodes; what they do appears in line (OQ6).
- "a branching out of **each** code reference": **every** use of a public member counts: each call
  to a method or operator, each object created, and each read or write of a property, field or
  event, every time it happens, in the order it's written. Using the same member twice gives two
  member uses.
- "highlight **all** of its boxes shown in the view": only the copies **drawn now**. Copies inside a
  branch the architect has collapsed aren't highlighted, and selecting doesn't open branches to
  reveal them.
- "Do the same thing for **all** nodes in this view": **every** kind of node, including decisions,
  loops, try blocks, exits and external leaves. Selecting any of them highlights every drawn copy of
  it.
- "For **each** node being referenced, repeat steps 1 and 2 recursively": every used method expands
  into its own flow, with **no depth limit**, except a method that is already further up the same
  path. That one gets an arrow back to its earlier copy instead (OQ14).
- "it starts with **only** calls made directly from the method you scoped into expanded.
  **Everything else** should be collapsed" (feedback 2026-12-04): the scoped method's own steps all
  show, including the steps inside its own decisions, loops, try blocks and inner functions. Each
  method, property with code or operator it uses is drawn as one collapsed node, with its own steps
  hidden until the architect opens it.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will an architect scope into a method?**
   1. **Where do they start?** From a method's box wherever it's shown on the map, by drilling into
      it the way they drill into a build unit today. **B** (today a member is the lowest level of
      the map and can't be drilled into)
   2. **Which members can be scoped into?** Methods, properties with code behind their getter or
      setter, and operators (OQ1). Constructors, plain properties, fields and events can't. **C**
   3. **What about a method with no code behind it?** Scoping in isn't offered on an interface or
      abstract method or a method in an external package (OQ2). A method a plan adds can be scoped
      into while that plan is open, starting with an empty flow (OQ22). **C**
   4. **What about a method whose build unit hasn't been read for method flows yet?** Scoping in
      isn't offered on that build unit's methods until it's refreshed (OQ8). **C**
   5. **How do they leave the method flow?** The same way they leave any level today: by going back
      up to the level they came from. They can also use Back (see 9). **A** for going up, **C** for
      Back
   6. **What happens when a plan is open?** The flow is read from the code as it is today, with the
      plan's changes applied, and every member and step the plan adds, changes, moves or removes
      takes its plan color (OQ3, OQ21). **C**
2. **How will the product know what happens inside a method?**
   1. **How will the order of member uses get into the system?** When a build unit is generated or
      refreshed, its language adapter reads the body of each method, property and operator that can
      be scoped into, and notes every use of a public member, in the order it's written, with the
      line it's on. **C** (today the adapter only notes that one member uses another, once, with no
      order, count or place)
   2. **How will decisions get into the system?** The same read notes each `if … else if … else`
      chain, `switch`, `?:`, `?.` and `??` as one decision, with one branch per condition plus the
      `else` or default, its condition text, and which steps sit on each branch (OQ4, OQ5). `&&` and
      `||` aren't decisions. **C**
   3. **How will loops get into the system?** The same read notes each loop (`for`, `foreach`,
      `while`, `do`) and which steps sit inside it. **C**
   4. **How will try blocks get into the system?** The same read notes each `try … catch … finally`
      with its normal path, each catch and the `finally`, and which steps sit in each (OQ4). **C**
   5. **How will exits get into the system?** The same read notes each `return`, `throw` and
      `break` as an exit, where it's written (OQ4). **C**
   6. **What about private or internal helper methods the public method calls?** They aren't drawn
      as their own nodes. Their own member uses, decisions, loops, try blocks and exits appear in
      line, where the helper is called, as if written there (OQ6). **C** (today a helper's uses are
      credited to the public member that calls it, which is the same idea for "calls" links)
   7. **What about lambdas, local functions and query expressions?** Each is read as an inner
      function: a member of the class it's written in, named with the declaring method as a prefix,
      whose own steps are read like a method's. It's placed under the call it's passed to (or where
      it's called, for a local function). Inner functions exist only in method flows, not on the
      rest of the map (OQ7). **C**
   8. **How will a call whose code isn't known until the program runs be read?** A call to an
      interface method or an overridable method is noted with every implementation of it the system
      knows of (OQ15). **C**
   9. **How will uses of members in external packages be known?** The same read notes them, in
      order, like any other member use. External packages already keep the types and members the
      system's code touches. **A** for the touched members, **C** for their order.
3. **How will the method flow be laid out?**
   1. **What comes first?** The scoped method, as the top node. **C**
   2. **How are the steps drawn?** Each step is a line from its method down to the step's node.
      A method's steps fan out side by side, left to right in the order the code is written (OQ9).
      Every member use is drawn, so a member used three times appears three times. **C**
   3. **How are decisions drawn?** One diamond per decision, labeled with its condition as written
      in the code. Each branch is a line labeled with its condition, or "else", leading to the steps
      on that branch, which fan out from it (OQ5). The branches never join back up: steps that come
      after the decision in the code are its siblings, to its right (OQ10). **C**
   4. **How are loops drawn?** As a loop node in the method's steps; the repeated steps fan out from
      it (OQ11). **C**
   5. **How are try blocks drawn?** As their own kind of node, distinct from a decision, with a
      branch for the normal path, each catch and the `finally` (OQ4). The exact shape is for the
      design. **C**
   6. **How are exits drawn?** As an end node, like `Return` in the sketch (OQ4). **C**
   7. **How are members drawn?** Inside a class box for the type that holds them. **C**
      1. **What does a class box's label say?** "Build unit › Namespace.Type"; for an external
         type, its package and version in place of the build unit (OQ12). **C**
      2. **When do uses share one class box?** Uses of the same type that come one after another in
         order share one class box. A use of a different type between them splits them into
         separate boxes; a decision, loop or try block between them doesn't (OQ13, OQ25). **C**
      3. **Which members have no class box?** Members of the scoped method's own type (from the
         sketch). **C**
   8. **How are inner functions drawn?** As a member inside its class's box (or without one, if
      it's the scoped method's own type), under the call it's passed to, with its own steps fanning
      out from it (OQ7). **C**
   9. **Can branches be collapsed?** The flow starts with only the scoped method's own steps open:
      every step written in it shows, including the steps inside its decisions, loops, try blocks
      and inner functions. Each method, property with code or operator it uses starts collapsed.
      The architect can open any collapsed node, and collapse any branch by hand (OQ14, feedback
      2026-12-04). What they open and collapse is kept while the system is open, so coming back to a
      flow (with Back, the path above the map, or by scoping in again) shows it as they left it
      (OQ31). **C**
   10. **Can a class box be scoped into?** Yes. Double-clicking a class box scopes to that type's
      level, showing its members, the same as double-clicking the type's box on the other levels of
      the map. Only the system's own types: double-clicking an external type's class box says why
      it can't be scoped into (OQ32). **C**
4. **How will the method flow expand recursively?**
   1. **What expands?** Every used method, property with code and operator of the open system, and
      every inner function, expands into its own steps, drawn fanning out from its node, with no
      depth limit. **C**
   2. **What stops recursion?** A use of a method that is already further up the same path is drawn
      as an arrow back to that earlier copy instead of being expanded again (OQ14). **C**
   3. **What about external members?** A use that reaches a member in an external package is a leaf
      and isn't read any further. **C**
   4. **What about constructors, plain properties, fields and events?** They're leaves (OQ1). **C**
   5. **What about a call to an interface or overridable method?** It's drawn as a decision whose
      branches are each implementation the system knows of, each expanding into its own flow. With
      no known implementation, it's a leaf (OQ15). **C**
   6. **What about platform libraries?** Their uses follow View → Show Platform Libraries: hidden
      unless it's turned on, as elsewhere on the map (OQ16). **B** (the setting exists, and now
      also applies to method flows)
5. **How will the architect see everywhere a node is used?**
   1. **How do they find every copy of a type?** Selecting a class box highlights every copy of
      that type's class box drawn now. **C**
   2. **How do they find every copy of a member, decision, loop or other step?** Selecting any node
      highlights every copy of it drawn now. A decision's or loop's copies are the same decision or
      loop in the same method's code, drawn again because that method is expanded in more than one
      place. **C**
   3. **What about copies in collapsed branches?** They aren't highlighted, and selecting doesn't
      open the branch. **C**
   4. **Does selecting a member also highlight its type's class boxes?** No, only that member's
      copies (OQ17). **C**
6. **How will the architect open a node's code?** Open in Editor works on every node in a method
   flow. A type or member opens at the line where it's declared, as today; a member use, decision,
   loop, try block, exit or inner function opens at the line where it's written (OQ18). **B**
7. **How will the architect plan changes to a method's flow?**
   1. **When can they?** Only while a plan is open; with no plan open, the flow is read-only
      (OQ19). **C**
   2. **What can they change?** Add and remove member uses, decisions, loops, try blocks and exits
      (with their conditions and labels); reorder a method's steps; and move steps between branches,
      such as into a decision's branch or a loop (OQ21). **C**
   3. **How will a planned method get a flow?** The architect scopes into a method the plan adds
      and builds its flow from empty (OQ22). **C**
   4. **How will planned flow changes show?** In the flow, each added, moved or removed step takes
      its plan color. On the map and in the plan's change list, they count like any other change to
      a member: the method is modified and its type is listed as modified (OQ23). **B** (members
      can already be changed in a plan; their flow is new)
   5. **How will planned flow changes keep the map's links in step?** Adding a method's first use of
      a member also adds a planned "calls" link between them; removing its last use of a member
      also removes the "calls" link. Those show in plan colors on the map like any planned link
      (OQ27). **B** (a plan can already add and remove "calls" links)
   6. **What if the code changes after the plan was made?** A planned flow change that no longer
      lines up with the code (for example the step it was placed after is gone) is flagged, like
      other plan changes (OQ24). **B** (plan changes are already flagged this way)
8. **How will the command-line app work with method flows?**
   1. **How will it report a method's flow?** It can report the flow of any method that can be
      scoped into, with the same steps, order, decisions, loops, try blocks, exits, inner
      functions and arrows back as the desktop app shows (OQ20). **C**
   2. **How will it change a method's flow?** With a plan open, it can make the same changes as the
      desktop app (OQ21, OQ26). As today, the command-line app saves straight away. **C**
9. **How will the architect move back and forward between places they've been?** In the desktop app
   only; the command-line app has no places to move between. **C**
   1. **How will places get into the history?** Each time the architect goes to a different level,
      it's added to the history: by double-clicking into a box, the path above the map, jumping to
      an item from Find, or going to the world view. Opening or closing a plan doesn't add a place
      (OQ33). **C**
   2. **How will they go back?** The Back button takes them to the place they were before. It's
      turned off when there's no earlier place. **C**
   3. **How will they go forward?** The Forward button takes them to the place they went back from.
      It's turned off when they haven't gone back. Going to a new place after going back clears the
      forward places, as in a web browser. **C**
   4. **What comes back with a place?** The level, what was selected, and where the architect was
      zoomed and scrolled to. A method flow also keeps what was opened and collapsed (OQ31, OQ34).
      **C**
   5. **When is the history cleared?** When the system closes. Each open system has its own
      history; opening another system or closing the app starts an empty one. Going up to the world
      view and back into the same system keeps it (OQ35). **C**
   6. **What if a place no longer exists?** For example its component was removed, or the plan that
      added its method was closed. If the app already knows it's gone, Back or Forward stops there.
      Otherwise the place may show for a moment before the app finds out. Either way, the
      architect ends up back where they were, with the same selection, zoom and scroll, and a
      message says the place no longer exists. The missing place is then dropped, so the next Back
      or Forward moves past it (OQ36, OQ38). **C**
   7. **Are there other ways to go back and forward?** Yes: the mouse's back and forward buttons,
      and keyboard shortcuts such as Alt+Left and Alt+Right (OQ37). **C**
   8. **How will the architect jump back several places at once?** A drop-down sits next to the
      Back button, as one control with it. The Back part goes back one place; the drop-down part
      opens a list of the earlier places, and picking one goes straight to it. A missing place
      picked from the list is handled as in 9.6 (OQ37). **C**

## Domain model

**Concepts**

| Concept | Status |
|---|---|
| Method Flow | new |
| Member Use | new |
| Decision | new |
| Loop | new |
| Try Block | new |
| Exit | new |
| Inner Function | new |
| Member | documented |
| Type | documented |
| External Package | documented |
| Build Unit | documented |
| Language Adapter | documented |
| Integration | documented |
| Plan | documented |
| Plan Change | documented |
| Code Editor | documented |

**Watch out:** a member use is not a "calls" integration. A "calls" link says one member uses
another, once, whatever the number of uses, and rolls up to higher levels of the map. A member use
is one spot in a method's code, in order, and there may be many between the same two members. In a
plan, adding the first use or removing the last one keeps the "calls" link in step (OQ27). The
request's "code reference" is a member use; it isn't the "reference" source point or the
"references" roll-up pattern. Likewise, an inner function is shown as a member only inside method
flows; it isn't a member of the map.

**Not a domain concept:** the Back and Forward history (breakdown 9) is how the desktop app moves
between levels, like the path of names above the map today. It isn't part of the system being
mapped, so it has no domain doc.

**Behavior**

- **Scope into a method** (1)
  - Relationships: the architect scopes into a Member (a method, property with code, or operator)
    to open its Method Flow. A Method Flow belongs to one member.
  - Policies: only members with code behind them, whose Build Unit has been read for method flows;
    or, while a Plan is open, a method that plan adds. Not offered on interface, abstract or
    external methods, constructors, plain properties, fields or events.
  - Events: when the architect drills into the member's box, its method flow is shown.
- **Read a method's flow** (2)
  - Relationships: the Language Adapter reads a Member's body into its steps: Member Uses,
    Decisions, Loops, Try Blocks, Exits and Inner Functions. A Member Use is made by one member and
    uses one Member. A Decision, Loop and Try Block each hold steps on their branches. An Inner
    Function belongs to the Type it's written in and is declared by one Member.
  - Policies: only uses of public members count. A private helper's steps appear in line where it's
    called. Order is the order the code is written. `&&` and `||` aren't decisions. A call to an
    interface or overridable method is a Decision over its known implementations.
  - Events: when a Build Unit is generated or refreshed.
- **Lay out the method flow** (3)
  - Relationships: each used Member is drawn inside a class box for its Type, labeled
    "Build unit › Namespace.Type" (or External Package and version in place of the build unit),
    except members of the scoped method's own Type.
  - Policies: steps fan out left to right in written order; one decision per whole chain; branches
    never rejoin; uses of the same type one after another share a class box unless a use of another
    type comes between them. The flow starts with only the scoped member's own steps open; each
    member it uses starts collapsed. Branches can be opened and collapsed by hand.
  - Events: when the architect double-clicks a class box of the system's own Type, the map scopes
    to that Type's level; for an external Type, it says why it can't.
  - Policies (collapse): what's opened and collapsed in a flow is kept while the system is open.
- **Expand recursively** (4)
  - Relationships: a used member's own Method Flow fans out from its node.
  - Policies: expand every used method, property with code, operator and inner function of the
    open system, with no depth limit, unless it's already further up the same path (then an arrow
    back). A member in an External Package is always a leaf. Platform libraries follow
    View → Show Platform Libraries.
- **Highlight copies** (5)
  - Relationships: a Type, Member or step can have many copies in one Method Flow.
  - Policies: selecting any node highlights every copy of that same node drawn now, and only those;
    selecting a member doesn't highlight its type's class boxes.
  - Events: when the architect selects a node.
- **Open in Editor** (6)
  - Relationships: every node in a Method Flow is opened in the Code Editor at the line where it's
    declared (Type, Member) or written (every step).
- **Plan a method's flow** (7)
  - Relationships: a Plan Change changes a Member's Method Flow: it adds, removes, reorders or moves
    its steps. Adding the first or removing the last Member Use of a member also adds or removes a
    planned "calls" Integration.
  - Policies: only while a Plan is open. Counted as a change to the Member, so its Type is listed as
    modified. A change that no longer lines up with the code is flagged.
  - Events: when the architect edits the flow; when a refresh changes the code under a planned
    change.
- **Command-line app** (8)
  - Policies: it reports any method flow, and changes one in a Plan the same way the desktop app
    does, saving straight away.
- **Go back and forward** (9)
  - Relationships: the history holds the places the architect has gone to: a System, Component,
    Build Unit, Namespace, Code Folder, Type or Method Flow, or the world view.
  - Policies: Back is off with no earlier place; Forward is off unless the architect has gone back;
    going to a new place after going back clears the forward places. Opening or closing a plan
    isn't a move. A place that no longer exists ends the move back where the architect was (it may
    show for a moment first), with a message, and is dropped. Each
    open system has its own history. Desktop app only.
  - Events: when the architect goes to a different level, it's added to the history; when the
    system closes, the history is cleared. Going back brings back the level, the selection, and the
    zoom and scroll.

## Domain changes

**Adds**

- **Method Flow** (`Map/Code/Flow`): what happens when a method, property with code or operator
  runs, shown by scoping into it: its steps fanning out in written order, each used member
  expanding into its own flow until it reaches an external member or arrows back to one further up
  the same path; editable in a plan. From breakdown 1 and 3–8.
  `/mich-docs-init-domain-concept "Method Flow" Map/Code/Flow`
  - Its doc already exists. From feedback 2026-12-04 (breakdown 3.9, 3.10), in
    `map/code/flow/method-flow.md` **Rules**, replace "The flow starts fully drawn. The architect can
    collapse a node's branches by hand and open them again; what's collapsed is kept while the
    system is open." with "The flow starts with only the scoped member's own steps open, including
    the steps inside its decisions, loops, try blocks and inner functions; each member it uses
    starts collapsed. The architect can open and collapse any node's branches by hand; what's
    opened and collapsed is kept while the system is open." Add "Double-clicking a class box of the
    system's own type scopes to that type's level, as on the other levels of the map. An external
    type's class box can't be scoped into; double-clicking it says why."
- **Member Use** (`Map/Code/Flow`): one spot in a method's code where it calls a method or
  operator, creates an object, or reads or writes a property, field or event, in the order it's
  written. From breakdown 2.1. `/mich-docs-init-domain-concept "Member Use" Map/Code/Flow`
- **Decision** (`Map/Code/Flow`): one whole `if … else if … else` chain, `switch`, `?:`, `?.` or
  `??` in a method's code, or a call to an interface or overridable method, with a branch per
  condition or implementation. From breakdown 2.2 and 2.8.
  `/mich-docs-init-domain-concept "Decision" Map/Code/Flow`
- **Loop** (`Map/Code/Flow`): a part of a method's code that repeats, holding the steps inside it.
  From breakdown 2.3. `/mich-docs-init-domain-concept "Loop" Map/Code/Flow`
- **Try Block** (`Map/Code/Flow`): a `try … catch … finally` in a method's code, with the normal
  path, each catch and the `finally` as its branches. From breakdown 2.4.
  `/mich-docs-init-domain-concept "Try Block" Map/Code/Flow`
- **Exit** (`Map/Code/Flow`): a spot where a method leaves early, through `return`, `throw` or
  `break`. From breakdown 2.5. `/mich-docs-init-domain-concept "Exit" Map/Code/Flow`
- **Inner Function** (`Map/Code/Flow`): a lambda, local function or query expression, shown only in
  method flows as a member of the type it's written in, named with its declaring method as a
  prefix. From breakdown 2.7. `/mich-docs-init-domain-concept "Inner Function" Map/Code/Flow`

**Redefines**

- **Member** (`map/code/member.md`), from breakdown 1.1, 1.2 and 7. It's no longer true that a
  member can't be drilled into: a method, property with code or operator can be scoped into to see
  its method flow, and a plan can change that flow.
  - **Concept doc**
    - Description: replace "It's the lowest level of the map: nothing is below it, so it can't be
      drilled into or expanded." with "It's the lowest level of the map: nothing is below it, so it
      can't be expanded. A method, a property with code behind it, or an operator can be scoped into
      to see its [Method Flow](flow/method-flow.md): the members it uses, in order, with its
      decisions, loops, try blocks and exits."
    - Rules: replace "Nothing is below a member." with "Nothing is below a member on the map. A
      method, property with code or operator can be scoped into to see its method flow, once its
      build unit has been generated or refreshed since method flows were added; a method a plan adds
      can be scoped into while that plan is open. Interface, abstract and external methods,
      constructors, plain properties, fields and events can't." Add: "A member's method flow is
      read only when its build unit is generated or refreshed." Change the plan rule to: "A plan can
      add, change, rename, move or remove one, or change its method flow, needing only a name, plus
      any extra details its language has."
    - Related: add "**has one** [Method Flow](flow/method-flow.md) — methods, properties with code
      and operators", "**makes many** [Member Use](flow/member-use.md) — the uses in its code",
      "**is used by** [Member Use](flow/member-use.md)" and "**declares many**
      [Inner Function](flow/inner-function.md)".
  - **Related concept docs**
    - `map/code/type.md`: add "**is shown in** [Method Flow](flow/method-flow.md) — as a class box
      around its used members, which scopes to the type's level when double-clicked (the system's
      own types only)" and "**has many** [Inner Function](flow/inner-function.md) — in
      method flows only".
    - `map/external-package.md`: add "**is shown in** [Method Flow](code/flow/method-flow.md) — its
      members are leaves".
  - **`README.md`**: change Member's entry to "something public inside a type, such as a method,
    property, field, constructor, event, indexer, operator or enum value, which can call and be
    called and has nothing below it on the map, though a method, property with code or operator can
    be scoped into to see its method flow."
  - **`ontology.ttl`**: change `:Member`'s `rdfs:comment` to match the new README entry. The
    relationships to `:MethodFlow`, `:MemberUse` and `:InnerFunction` are added with those concepts.
- **Language Adapter** (`adapters/language-adapter.md`), from breakdown 2. It now also reads what
  happens inside each member that can be scoped into.
  - **Concept doc**
    - Description: after "It also notes where each type and member is written: its file and the
      line where it's declared.", add "It also reads the body of each method, property with code and
      operator into its [Method Flow](../map/code/flow/method-flow.md): its member uses in the order
      they're written, its decisions, loops, try blocks and exits, and its inner functions."
    - Rules: add "Only uses of public members are noted as member uses. A private or internal
      helper's steps are noted in line where it's called.", "A use of an external member is noted,
      but the external member's own code isn't read.", "`&&` and `||` aren't read as decisions." and
      "A call to an interface or overridable method is read as a decision over every implementation
      the system knows of."
    - Related: add "**finds** [Member Use](../map/code/flow/member-use.md)",
      "**finds** [Decision](../map/code/flow/decision.md)",
      "**finds** [Loop](../map/code/flow/loop.md)",
      "**finds** [Try Block](../map/code/flow/try-block.md)",
      "**finds** [Exit](../map/code/flow/exit.md)" and
      "**finds** [Inner Function](../map/code/flow/inner-function.md)".
  - **Related concept docs**: none beyond the new concepts' own docs.
  - **`README.md`**: change Language Adapter's entry to "the part of the product, picked for each
    build unit, that reads one language's code into the namespaces or folders, files, types and
    members below the build unit, finds the links between them, notes where each type and member
    is written, and reads each method's flow; C# is the first."
  - **`ontology.ttl`**: change `:LanguageAdapter`'s `rdfs:comment` to match the new README entry.
    The "finds" relationships are added with the new concepts.
- **Plan Change** (`planning/plan-change.md`), from breakdown 7. A plan change can now change a
  member's method flow.
  - **Concept doc**
    - Description: add "It can also change a method's [Method Flow](../map/code/flow/method-flow.md):
      add or remove member uses, decisions, loops, try blocks and exits, reorder its steps, or move
      steps between branches."
    - Rules: add "A change to a method flow counts as a change to its member: the member is
      modified, and its type is listed as modified.", "In the flow, each added, moved or removed
      step is shown in its plan status's color.", "Adding a method's first use of a member adds a
      planned 'calls' link; removing its last use removes it." and "A flow change that no longer
      lines up with the code is flagged, like any other plan change."
    - Related: add "**changes** [Method Flow](../map/code/flow/method-flow.md)".
  - **Related concept docs**: none beyond Method Flow's own doc.
  - **`README.md`**: change Plan Change's entry to "one thing a plan adds, removes, modifies,
    renames or moves on the map, or changes in a method's flow, marked by its plan status, shown in
    that status's color on the map and in the plan's change list, and flagged when it no longer
    lines up with the actual state."
  - **`ontology.ttl`**: change `:PlanChange`'s `rdfs:comment` to match the new README entry. The
    "changes" relationship to `:MethodFlow` is added with Method Flow.
- **Integration** (`integration/integration.md`), from breakdown 7.5. Planned "calls" links can now
  come from method flow edits.
  - **Concept doc**
    - Rules: change "A plan can add or remove a link, including a 'calls', 'inherits' or
      'implements' link;" to start "A plan can add or remove a link, including a 'calls',
      'inherits' or 'implements' link, and adding a method's first use of a member to its method
      flow, or removing its last, adds or removes the 'calls' link between them;".
    - Related: add "**is kept in step with** [Member Use](../map/code/flow/member-use.md) — in a
      plan, for 'calls' links".
  - **Related concept docs**: none beyond Member Use's own doc.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: the relationship to `:MemberUse` is added with Member Use.

## Non-functional requirements

From feedback (added 2026-12-03), clarified in OQ28–OQ30. All times are measured in a release build.

- **Finishing an action:** every action in this feature finishes in under 1 second, for a method
  flow of up to 200 nodes. This covers scoping into a method, collapsing and opening branches,
  selecting and highlighting copies, Open in Editor, and every planned flow edit (adding, removing,
  reordering and moving steps). It doesn't cover generating or refreshing a build unit (OQ28).
- **Starting an action:** the first response to a click that starts an action, such as starting to
  drag a step to move it, comes in under 0.5 seconds.
- **Progress:** whenever an action takes longer than 0.25 seconds, whatever the flow's size, the
  architect sees that it's in progress (OQ29).
- **Back and Forward:** going back or forward to a method flow is scoping into it, so the same
  1-second limit applies. No limit was given for going back or forward to the other levels.
- **Command-line app:** each method flow command (reporting a flow, editing one in a plan) finishes
  in under 1 second for a flow of up to 200 nodes (OQ30).

## Open questions

- **OQ1** (breakdown 1.2, 4.4): Besides methods, can constructors, operators and properties with
  code behind their getter or setter be scoped into, and do they expand when used inside a flow?
  - **Answer:** Properties with code behind them and operators can be scoped into and expand.
    Constructors can't, and are leaves.
- **OQ2** (breakdown 1.3): What does the architect see when scoping into a method with no code
  behind it (interface or abstract method, external method, method a plan adds)? Is scoping in not
  offered, or is a flow with only the method shown?
  - **Answer:** Not offered. (OQ22 later allows a method a plan adds, while that plan is open.)
- **OQ3** (breakdown 1.6): With a plan open, what does the method flow show: the actual code only,
  plan colors on members the plan changes, or nothing for planned members?
  - **Answer:** The actual code, with plan colors on what the plan changes.
- **OQ4** (breakdown 2.2–2.5): Which other kinds of branching are drawn as decisions: `switch`
  (statement and expression), `?:`, `&&`/`||` that skip their right side, `??`, and
  `try`/`catch`/`finally`? Are early exits (`return`, `throw`, `break`, `continue`) shown?
  - **Answer:** `switch`, `?:`, `?.` and `??` are the same kind of thing as an if/else-if/else, so
    they're decisions. `try`/`catch` has its own distinct representation. `return`, `throw` and
    `break` are shown as exits. `&&`/`||` aren't decisions.
- **OQ5** (breakdown 2.2, 3.3): What label does a decision and each of its branches carry: the
  condition as written in the code, a shortened version, or nothing?
  - **Answer:** The decision shows its condition as written in the code, and each branch is labeled
    with its condition, or "else".
- **OQ6** (breakdown 2.6): Confirm that a private or internal helper's member uses, decisions and
  loops appear in line where the public method calls it.
  - **Answer:** Yes, in line.
- **OQ7** (breakdown 2.7, 3.8): How are lambdas, local functions and query expressions shown? Their
  code may run later or not at all.
  - **Answer:** As a sub-node, represented as another public member on the class it was declared
    in, its name prefixed with the method that declared it. Follow-up: these exist in method flows
    only, not on the regular map.
- **OQ8** (breakdown 1.4): What does the architect see when scoping into a method whose build unit
  hasn't been refreshed since method flows existed?
  - **Answer:** Scoping in isn't offered until the build unit is refreshed.
- **OQ9** (breakdown 3.2): Do a method's member uses follow one another in a chain, or all branch
  out from the method's node, in order?
  - **Answer:** From the sketch, confirmed with the user: they fan out from the method's node, left
    to right in the order the code is written.
- **OQ10** (breakdown 3.3): After a decision's branches, does the flow join back up into the steps
  that come after the `if` chain?
  - **Answer:** No. It's a tree: steps after the decision are siblings to its right, and the
    branches just end.
- **OQ11** (breakdown 3.4): How is a loop drawn?
  - **Answer:** As in the sketch: a loop node in the method's steps, with the repeated steps fanning
    out from it.
- **OQ12** (breakdown 3.7.1): What exactly does a class box's label say, and in what format?
  - **Answer:** "Build unit › Namespace.Type". For an external type, its package and version take
    the build unit's place.
- **OQ13** (breakdown 3.7.2): When several uses in a row are members of the same type, do they
  share one class box or does each get its own?
  - **Answer:** If two or more nodes of the same class come right after each other in sequence, they
    share a single class box. If calls to other classes separate them, they get separate boxes.
- **OQ14** (breakdown 3.9, 4.2): Which branches start collapsed, if any, and how does the architect
  open and close them? With no depth limit, a large method may draw a very large flow.
  - **Answer:** If a call is to a method that already appears further up the path, draw an arrow
    back to it instead. Follow-up: the flow starts fully drawn, and the architect can collapse a
    branch by hand.
- **OQ15** (breakdown 2.8, 4.5): A call to an interface or overridable method: is it a leaf, or does
  it expand into every known implementation?
  - **Answer:** A decision over its implementations.
- **OQ16** (breakdown 4.6): Do uses of platform library members follow View → Show Platform
  Libraries?
  - **Answer:** Yes, follow the setting.
- **OQ17** (breakdown 5.4): Does selecting a member highlight only that member's copies, or also
  every copy of its type's class box?
  - **Answer:** That member's copies only.
- **OQ18** (breakdown 6): Does Open in Editor work on a member use, decision or loop, opening the
  file at the line where it's written?
  - **Answer:** Yes, every node opens at its line.
- **OQ19** (breakdown 7.1): Confirm the method flow is read-only.
  - **Answer:** No: it's editable in a plan. With no plan open, it's read-only.
- **OQ20** (breakdown 8.1): Should the command-line app also be able to report a method's flow?
  - **Answer:** Yes.
- **OQ21** (breakdown 7.2, from OQ19): With a plan open, what can the architect change in a method
  flow?
  - **Answer:** Add and remove member uses; add and remove decisions and loops (including try blocks
    and exits); reorder steps; move steps between branches.
- **OQ22** (breakdown 1.3, 7.3, from OQ19): Can the architect scope into a method a plan adds, to
  plan its flow from scratch?
  - **Answer:** Yes, for planned methods, while that plan is open. Interface, abstract and external
    methods stay not offered.
- **OQ23** (breakdown 7.4, from OQ19): How do planned changes to a method's flow show up?
  - **Answer:** Like other member changes: the method is modified and its type is listed as
    modified; in the flow, each added, moved or removed step takes its plan color.
- **OQ24** (breakdown 7.6, from OQ19): Is a planned flow change flagged when the code no longer
  lines up with it?
  - **Answer:** Yes, like other plan changes.
- **OQ25** (breakdown 3.7.2, from OQ13): Two uses of the same type are next to each other except a
  decision, loop or try block sits between them. Do they share one class box?
  - **Answer:** Yes, they share one box. Only a use of a different type splits them.
- **OQ26** (breakdown 8.2, from OQ19 and OQ20): Can the command-line app edit a method flow in a
  plan, or only report it?
  - **Answer:** Report and edit in a plan.
- **OQ27** (breakdown 7.5, from OQ19): Should flow edits in a plan keep the map's "calls" links in
  step?
  - **Answer:** Yes. Adding a method's first use of a member adds a planned "calls" link; removing
    its last use removes it.
- **OQ28** (non-functional requirements, from feedback): Does the 1-second limit on "any completion
  of an action" cover generating or refreshing a build unit, which now also reads every method's
  flow?
  - **Answer:** No. Generate and refresh are excluded.
- **OQ29** (non-functional requirements, from feedback): Does the 1-second limit hold however big
  the flow is?
  - **Answer:** Up to a flow with 200 nodes. In every case, show progress after 0.25 seconds if it
    takes longer.
- **OQ30** (non-functional requirements, breakdown 8, from feedback): Do the time limits also apply
  to the command-line app's method flow commands?
  - **Answer:** Yes, the same limits.
- **OQ31** (breakdown 3.9, from feedback 2026-12-04): When the architect comes back to a method flow
  they've already opened (with Back, the path above the map, or by scoping in again), does it start
  again with only the method's own steps open, or keep what they opened and collapsed last time?
  - **Answer:** Keep what they opened and collapsed last time, for as long as the system is open.
- **OQ32** (breakdown 3.10, from feedback 2026-12-04): Can an external type's class box be
  double-clicked to scope to that type inside its external package, as on the other levels? Or only
  class boxes for the system's own types?
  - **Answer:** Only class boxes for the system's own types. An external type's class box can't be
    scoped into; double-clicking it says why instead of doing nothing, as the flow does elsewhere.
- **OQ33** (breakdown 9.1, from feedback 2026-12-04): Which moves add a place to the history: only
  double-clicking into a box and using the path above the map, or also jumping to an item from Find,
  and opening or closing a plan?
  - **Answer:** Every move that shows a different level counts: double-clicking into a box, the
    path above the map, jumping to an item from Find, and going to the world view. Opening or
    closing a plan doesn't, because the level stays the same.
- **OQ34** (breakdown 9.4, from feedback 2026-12-04): Going back or forward to a place, does the
  architect get back what they had selected and where they were zoomed and scrolled to, or only the
  level?
  - **Answer:** All of it: the level, what was selected, and where they were zoomed and scrolled to.
- **OQ35** (breakdown 9.5, from feedback 2026-12-04): When is the history cleared: when another
  system is opened, only when the app closes, or never (kept between runs)?
  - **Answer:** When the system closes. Each open system has its own history; opening another
    system or closing the app starts an empty one. Going up to the world view and back into the same
    system keeps it.
- **OQ36** (breakdown 9.6, from feedback 2026-12-04): If a place in the history no longer exists,
  does Back or Forward skip over it, or stop and say why?
  - **Answer:** Stop, say the place no longer exists, and stay where they are (see OQ38).
    Refined 2026-12-04, with design decision D7: the place may show for a moment before the app
    finds out it's gone. Then the app returns the architect to where they were, with the same
    selection, zoom and scroll, and says so. A place the app already knows is gone isn't shown at
    all.
- **OQ37** (breakdown 9.7, from feedback 2026-12-04): Besides the two buttons, should the mouse's
  back and forward buttons, keyboard shortcuts, or a list of past places (like holding down a
  browser's Back button) also work?
  - **Answer:** All three. The mouse's back and forward buttons, and keyboard shortcuts (such as
    Alt+Left and Alt+Right). The list of past places is a drop-down next to the Back button: the
    two sit together as one control, where the Back part goes back one place and the drop-down part
    opens the list.
- **OQ38** (breakdown 9.6, from OQ36): After Back stops on a place that no longer exists, what does
  pressing Back again do?
  - **Answer:** The missing place is dropped from the history once the message is shown, so pressing
    Back again goes to the place before it.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking (2026-12-04):** C1: breakdown 9.8 added for the drop-down list of past
places (from OQ37). C3: the Back and Forward history is noted as not a domain concept, since it's
how the app moves between levels; Method Flow's existing doc and Type's **Related** entry get the
feedback's changes.

**Fixed while checking (earlier):** Non-functional requirements: stated as business needs (times the
architect sees), not as solutions; the feedback's "any" was clarified in OQ28–OQ30. C2: added Plan Change (breakdown 7) and Try Block, Exit and Inner Function
(breakdown 2.4, 2.5, 2.7) to the domain model. C3: added Plan Change and Integration to
**Domain changes**, since plans can now change method flows and those changes add and remove
"calls" links. Type and External Package only gain **Related** entries, listed under Member's
change. Earlier: C5: replaced references to how calls are found today with what the product shows.
