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

**Terms used below**

- **Method flow**: the request's "state diagram of its exploded stack trace". The view an architect
  gets by scoping into a method. It starts at that method and shows, in the order the code is
  written, every member the method uses, with its decisions and loops. Each used method then shows
  its own flow, and so on down.
- **Member use**: the request's "code reference". One spot in a method's code where it uses a
  member: calls a method or constructor, or reads or writes a property, field or event. A method
  that uses the same member three times has three member uses. This is not the same as a "calls"
  link (see **Watch out** in the domain model).
- **Decision**: one shape standing for a whole `if … else if … else` chain, with one outgoing
  branch per condition (and one for the final `else`, if there is one).
- **Loop**: a part of a method's code that repeats.
- **Class box**: a box in the method flow standing for the type that holds a used member. Its label
  spells out where the type lives (its context), instead of nesting it inside boxes for its
  component, build unit and namespace, as other levels do.
- **Copy**: the same item drawn more than once in one method flow. A type, member, decision or loop
  can have many copies, because it's used, or its method is expanded, in several places.
- **Leaf**: a node in the method flow that isn't expanded any further.
- **Scope into**: the request's word for drilling into a box to see what's inside it, as the
  architect does today with systems, components and build units.
- **Shown / drawn now**: on screen right now, not hidden inside a collapsed branch.

**Absolute terms** (clarified with the user):

- "so that I can see **all** the code nodes involved in a method": only the **public** types and
  members, the same ones the rest of the map shows. Private and internal members aren't drawn as
  their own nodes.
- "a branching out of **each** code reference": **every** use of a public member counts: each call
  to a method or constructor and each read or write of a property, field or event, every time it
  happens, in the order it's written. Using the same member twice gives two member uses.
- "highlight **all** of its boxes shown in the view": only the copies **drawn now**. Copies inside a
  collapsed branch aren't highlighted, and selecting doesn't open branches to reveal them.
- "Do the same thing for **all** nodes in this view": **every** kind of node, including decisions,
  loops and external leaves. Selecting any of them highlights every drawn copy of it.
- "For **each** node being referenced, repeat steps 1 and 2 recursively": every used method expands
  into its own flow, with **no depth limit**, except a method that is already being expanded higher
  up the same branch. That one is drawn as a leaf marked as a loop back, so recursion
  (A uses B uses A) stops.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will an architect scope into a method?**
   1. **Where do they start?** From a method's box wherever it's shown on the map, by drilling into
      it the way they drill into a build unit today. **B** (today a member is the lowest level of
      the map and can't be drilled into)
   2. **Which members can be scoped into?** Methods, as the request says. Whether constructors,
      operators, and properties with code behind them can be too is open (OQ1). **C**
   3. **What about a method with no code behind it?** An interface or abstract method, a method in
      an external package, or a method a plan adds that isn't written yet has nothing to show. What
      the architect sees then is open (OQ2). **C**
   4. **How do they leave the method flow?** The same way they leave any level today: by going
      back up to the level they came from. **A**
   5. **What happens when a plan is open?** Open (OQ3). The method flow is read from the code, and a
      plan's changes to members aren't written yet. **C**
2. **How will the product know what happens inside a method?**
   1. **How will the order of member uses get into the system?** When a build unit is generated or
      refreshed, its language adapter reads the body of each public method and notes every use of a
      public member, in the order it's written, with the line it's on. **C** (today the adapter
      only notes that one member uses another, once, with no order, count or place)
   2. **How will decisions get into the system?** The same read notes each
      `if … else if … else` chain as one decision, with one branch per condition plus the `else`,
      and which member uses sit on each branch. **C**
      1. **What about other kinds of branching**, such as `switch`, the `?:` shorthand, `&&`/`||`
         that skip their right side, `??`, and `try`/`catch`? Open (OQ4). **C**
      2. **What label does a decision and each of its branches carry?** Open (OQ5); the condition as
         written in the code is the likely answer. **C**
   3. **How will loops get into the system?** The same read notes each loop (`for`, `foreach`,
      `while`, `do`) and which member uses and decisions sit inside it. **C**
   4. **What about private or internal helper methods the public method calls?** They aren't drawn
      as their own nodes (public only). Today their uses are credited to the public member that
      calls them. In the method flow, the working answer is that the helper's own member uses,
      decisions and loops appear in line, where the helper is called, as if written there. To
      confirm (OQ6). **C**
   5. **What about code that runs later or elsewhere**, such as lambdas, local functions and query
      expressions? Open (OQ7). **C**
   6. **What about a build unit generated before this existed?** It has no method flows yet, so it
      must be refreshed first, as with Open in Editor today. What the architect sees until then is
      open (OQ8). **C**
   7. **How will uses of members in external packages be known?** The same read notes them, in
      order, like any other member use. External packages already keep the types and members the
      system's code touches. **A** for the touched members, **C** for their order.
3. **How will the method flow be laid out?**
   1. **What comes first?** The scoped method, as the starting node. **C**
   2. **How are the member uses drawn?** Each member use is a line from the step before it to a box
      for the used member, in the order the code is written. Every use is drawn, so a member used
      three times appears three times. Whether the uses follow one another in a chain (like a state
      diagram's steps) or all fan out from the method's node is open (OQ9). **C**
   3. **How are decisions drawn?** One decision shape per whole `if … else if … else` chain, with
      one outgoing branch per condition and one for the `else`. Whether the branches join back up
      after the decision is open (OQ10). **C**
   4. **How are loops drawn?** As a loop in the flow. The shape (a frame around the repeated part,
      or a line back to the loop's start) is open (OQ11). **C**
   5. **How are members drawn?** Inside a class box for the type that holds them. **C**
      1. **What does a class box's label say?** The type's full context spelled out in one label
         instead of nested boxes: for an owned type, its component, build unit and namespace (or
         folder); for an external type, its package and version. The exact format is open (OQ12).
         **C**
      2. **Do several uses of the same type next to each other share one class box?** Open (OQ13).
         **C**
   6. **Can branches be collapsed?** Yes, implied by the answer for "highlight all of its boxes
      shown in the view": copies in a collapsed branch aren't highlighted. Which branches start
      collapsed, and how the architect opens and closes them, is open (OQ14). **C**
4. **How will the method flow expand recursively?**
   1. **What expands?** Every used method of the open system expands into its own method flow,
      drawn branching out from its box, with no depth limit. **C**
   2. **What stops recursion?** A method that is already being expanded higher up the same branch
      is drawn as a leaf, marked as a loop back to that earlier copy. **C**
   3. **What about external members?** A use that reaches a member in an external package is a leaf
      and isn't read any further. **C**
   4. **What about properties, fields and events?** Fields have no code behind them, so they're
      leaves. Whether a property with code behind its getter or setter expands is open (OQ1). **C**
   5. **What about a call to an interface or overridable method**, where the method that actually
      runs isn't known until the program runs? Open (OQ15). The working answer is that it's a leaf.
      **C**
   6. **What about platform libraries?** Open (OQ16): whether uses of them follow
      View → Show Platform Libraries, as they do elsewhere on the map. **C**
5. **How will the architect see everywhere a node is used?**
   1. **How do they find every copy of a type?** Selecting a class box highlights every copy of that
      type's class box drawn now. **C**
   2. **How do they find every copy of a member, decision, loop or external leaf?** Selecting any
      node highlights every copy of it drawn now. A decision or loop's copies are the same decision
      or loop in the same method's code, drawn again because that method is expanded in more than
      one place. **C**
   3. **What about copies in collapsed branches?** They aren't highlighted, and selecting doesn't
      open the branch. **C**
   4. **Does selecting a member also highlight its type's other class boxes?** Open (OQ17). **C**
6. **What else can the architect do in the method flow?**
   1. **Can they open a node's code?** Open in Editor already works on type and member boxes at the
      line where they're declared. Whether it works on a member use, decision or loop, opening at
      the line where it's written, is open (OQ18). **B** if yes, **A** otherwise.
   2. **Can they change anything here?** The working answer is no: the method flow is read-only,
      because it's read from the code. To confirm (OQ19). **C**
   3. **Can the command-line app show a method flow too?** Open (OQ20). **C**

## Domain model

**Concepts**

| Concept | Status |
|---|---|
| Method Flow | new |
| Member Use | new |
| Decision | new |
| Loop | new |
| Member | documented |
| Type | documented |
| External Package | documented |
| Build Unit | documented |
| Language Adapter | documented |
| Integration | documented |
| Plan | documented |
| Code Editor | documented |

**Watch out:** a member use is not a "calls" integration. A "calls" link says one member uses
another, once, whatever the number of uses, and rolls up to higher levels of the map. A member use
is one spot in a method's code, in order, and there may be many between the same two members.
The request's "code reference" is a member use; it isn't the "reference" source point or the
"references" roll-up pattern.

**Behavior**

- **Scope into a method** (1)
  - Relationships: the architect scopes into a Member (a method) to open its Method Flow. A Method
    Flow belongs to one method.
  - Policies: only methods (OQ1); only methods with code behind them (OQ2).
  - Events: when the architect drills into a method's box, its method flow is shown.
- **Read a method's flow** (2)
  - Relationships: the Language Adapter reads a Member's body into Member Uses, Decisions and
    Loops. A Member Use is made by one method and uses one Member. A Decision has branches; a Loop
    holds member uses and decisions; a Decision's branch holds member uses, decisions and loops.
  - Policies: only uses of public members count. A private helper's uses appear in line where it's
    called (OQ6). Order is the order the code is written.
  - Events: when a Build Unit is generated or refreshed. A build unit not refreshed since this
    existed has no method flows until it is.
- **Lay out the method flow** (3)
  - Relationships: each used Member is drawn inside a class box for its Type, labeled with its
    context (Build Unit, namespace, Component; or External Package and version).
  - Policies: every member use is drawn, in written order; one decision shape per whole
    `if … else if … else` chain.
- **Expand recursively** (4)
  - Relationships: a used method's own Method Flow branches out from its box.
  - Policies: expand every used method of the open system, with no depth limit, unless it's already
    being expanded higher up the same branch (then it's a loop-back leaf). A member in an External
    Package is always a leaf.
- **Highlight copies** (5)
  - Relationships: a Type, Member, Decision or Loop can have many copies in one Method Flow.
  - Policies: selecting any node highlights every copy drawn now, and only those.
  - Events: when the architect selects a node.
- **Open in Editor** (6.1)
  - Relationships: a Member or Type is opened in the Code Editor; perhaps a Member Use, Decision or
    Loop too (OQ18).

## Domain changes

**Adds**

- **Method Flow** (`Map/Code/Flow`): what happens when a method runs, shown by scoping into it: its
  member uses in written order with its decisions and loops, each used method expanding into its
  own flow until it reaches an external member or loops back. From breakdown 1 and 3–5.
  `/mich-docs-init-domain-concept "Method Flow" Map/Code/Flow`
- **Member Use** (`Map/Code/Flow`): one spot in a method's code where it calls a method or
  constructor, or reads or writes a property, field or event, in the order it's written. From
  breakdown 2.1. `/mich-docs-init-domain-concept "Member Use" Map/Code/Flow`
- **Decision** (`Map/Code/Flow`): one whole `if … else if … else` chain in a method's code, with a
  branch per condition and one for the `else`. From breakdown 2.2.
  `/mich-docs-init-domain-concept "Decision" Map/Code/Flow`
- **Loop** (`Map/Code/Flow`): a part of a method's code that repeats, holding the member uses and
  decisions inside it. From breakdown 2.3. `/mich-docs-init-domain-concept "Loop" Map/Code/Flow`

**Redefines**

- **Member** (`map/code/member.md`), from breakdown 1.1 and 4.1. It's no longer true that a member
  can't be drilled into: a method can be scoped into to see its method flow.
  - **Concept doc**
    - Description: replace "It's the lowest level of the map: nothing is below it, so it can't be
      drilled into or expanded." with "It's the lowest level of the map: nothing is below it, so it
      can't be expanded. A method can be scoped into to see its
      [Method Flow](flow/method-flow.md): the members it uses, in order, with its decisions and
      loops."
    - Rules: replace "Nothing is below a member." with "Nothing is below a member on the map. A
      method can be scoped into to see its method flow, read when its build unit is generated or
      refreshed." Add: "A method's member uses, decisions and loops are noted only when its build
      unit is generated or refreshed."
    - Related: add "**has one** [Method Flow](flow/method-flow.md) — methods only", "**makes many**
      [Member Use](flow/member-use.md) — the uses in its code", "**is used by**
      [Member Use](flow/member-use.md)", "**has many** [Decision](flow/decision.md)" and
      "**has many** [Loop](flow/loop.md)".
  - **Related concept docs**
    - `map/code/type.md`: add "**is shown in** [Method Flow](flow/method-flow.md) — as a class box
      around each used member".
    - `map/external-package.md`: add "**is shown in** [Method Flow](code/flow/method-flow.md) — its
      members are leaves".
  - **`README.md`**: change Member's entry to "something public inside a type, such as a method,
    property, field, constructor, event, indexer, operator or enum value, which can call and be
    called and has nothing below it on the map, though a method can be scoped into to see its
    method flow."
  - **`ontology.ttl`**: change `:Member`'s `rdfs:comment` to match the new README entry. The
    relationships to `:MethodFlow`, `:MemberUse`, `:Decision` and `:Loop` are added with those
    concepts.
- **Language Adapter** (`adapters/language-adapter.md`), from breakdown 2.1–2.4. It now also reads
  what happens inside each public method.
  - **Concept doc**
    - Description: after "It also notes where each type and member is written: its file and the
      line where it's declared.", add "It also reads the body of each public method into its member
      uses, in the order they're written, and its decisions and loops, for its
      [Method Flow](../map/code/flow/method-flow.md)."
    - Rules: add "Only uses of public members are noted as member uses. A private or internal
      helper's member uses, decisions and loops are noted in line where it's called (OQ6)." and "A
      use of an external member is noted, but the external member's own code isn't read."
    - Related: add "**finds** [Member Use](../map/code/flow/member-use.md)",
      "**finds** [Decision](../map/code/flow/decision.md)" and
      "**finds** [Loop](../map/code/flow/loop.md)".
  - **Related concept docs**: none beyond the new concepts' own docs.
  - **`README.md`**: change Language Adapter's entry to "the part of the product, picked for each
    build unit, that reads one language's code into the namespaces or folders, files, types and
    members below the build unit, finds the links between them, notes where each type and member
    is written, and reads each public method's member uses, decisions and loops; C# is the first."
  - **`ontology.ttl`**: change `:LanguageAdapter`'s `rdfs:comment` to match the new README entry.
    The "finds" relationships are added with the new concepts.

## Non-functional requirements

None.

## Open questions

- **OQ1** (breakdown 1.2, 4.4): Besides methods, can constructors, operators and properties with
  code behind their getter or setter be scoped into, and do they expand when used inside a flow?
- **OQ2** (breakdown 1.3): What does the architect see when scoping into a method with no code
  behind it (interface or abstract method, external method, method a plan adds)? Is scoping in not
  offered, or is a flow with only the method shown?
- **OQ3** (breakdown 1.5): With a plan open, what does the method flow show: the actual code only,
  plan colors on members the plan changes, or nothing for planned members?
- **OQ4** (breakdown 2.2.1): Which other kinds of branching are drawn as decisions: `switch`
  (statement and expression), `?:`, `&&`/`||` that skip their right side, `??`, and
  `try`/`catch`/`finally`? Are early exits (`return`, `throw`, `break`, `continue`) shown?
- **OQ5** (breakdown 2.2.2): What label does a decision and each of its branches carry: the
  condition as written in the code, a shortened version, or nothing?
- **OQ6** (breakdown 2.4): Confirm that a private or internal helper's member uses, decisions and
  loops appear in line where the public method calls it.
- **OQ7** (breakdown 2.5): How are lambdas, local functions and query expressions shown? Their code
  may run later or not at all.
- **OQ8** (breakdown 2.6): What does the architect see when scoping into a method whose build unit
  hasn't been refreshed since method flows existed: a message asking them to refresh, as with Open
  in Editor?
- **OQ9** (breakdown 3.2): Do a method's member uses follow one another in a chain (step 1, then
  step 2, …, like a state diagram), or all branch out from the method's node, numbered in order?
- **OQ10** (breakdown 3.3): After a decision's branches, does the flow join back up into the steps
  that come after the `if` chain?
- **OQ11** (breakdown 3.4): How is a loop drawn: a frame around the repeated part, a loop shape with
  a line back to its start, or something else?
- **OQ12** (breakdown 3.5.1): What exactly does a class box's label say, and in what format (for
  example "Component › Build Unit › Namespace.Type", or the package and version for an external
  type)?
- **OQ13** (breakdown 3.5.2): When several uses in a row are members of the same type, do they share
  one class box or does each get its own?
- **OQ14** (breakdown 3.6): Which branches start collapsed, if any, and how does the architect open
  and close them? With no depth limit, a large method may draw a very large flow.
- **OQ15** (breakdown 4.5): A call to an interface or overridable method: is it a leaf, or does it
  expand into every known implementation, each as its own branch?
- **OQ16** (breakdown 4.6): Do uses of platform library members follow View → Show Platform
  Libraries (hidden unless turned on), as elsewhere on the map?
- **OQ17** (breakdown 5.4): Does selecting a member highlight only that member's copies, or also
  every copy of its type's class box?
- **OQ18** (breakdown 6.1): Does Open in Editor work on a member use, decision or loop, opening the
  file at the line where it's written?
- **OQ19** (breakdown 6.2): Confirm the method flow is read-only: nothing can be added, changed or
  removed from it.
- **OQ20** (breakdown 6.3): Should the command-line app also be able to report a method's flow?

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [ ] C4 every open question has an answer. OQ1–OQ20 are unanswered; run
  `/mich-clarify-request specs/015-method-flow-diagram`.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** C2: added Plan and Code Editor to the domain model (used in 1.5 and
6.1). C3: kept Type and External Package out of **Domain changes**. They only gain a **Related**
entry, which is listed under Member's change. C5: replaced references to how calls are found today
with what the product shows ("only notes that one member uses another, once").
