# Request 027: Links Follow Removals and Signature Changes

**Source:** reported directly

> When I remove a node, then all connections to or from it get removed automatically so that I
> don't have to explicitly remove those connections.
>
> When I modify the signature of a member, then all connections targeting it, along with the node
> connecting to it, get marked as modified automatically so that i don't have to explicitly mark
> those changes.

## Clarified terms

| Term in the request | What it means |
|---|---|
| "**all** connections to or from it" (removing a node) | Every connection, without exception: of every kind (calls, inherits, implements, saved links, source and package references), in either direction, to or from the removed item or anything inside it. |
| "**all** connections targeting it" (a member's signature) | Every connection that ends at the member, of every kind and from anywhere, except connections the plan already removes. |

Words used below:

- **Node**: an item on the map: a component, build unit, external system, external package,
  package group, namespace, code folder, code file, type or member.
- **Connection**: a link between two items, whether made by hand (a saved link) or found in the
  code (calls, inherits, implements, source reference), drawn as a line between the boxes that
  hold its ends.
- **Caller**: the item at the start of a connection that ends at a member (for a "calls" link, the
  member or type that calls it).
- **Signature**: a member's name, kind, parameters and return type. Its description and any other
  details aren't part of it. *(Q3)*
- **Follows the change**: a mark the plan makes by itself because of another change. It isn't a
  change of its own: it isn't listed on its own in the change list and can't be reverted on its
  own; it comes and goes with the change that caused it. Links out of a removed node already
  behave this way today. *(Q1, Q5)*

## Breakdown

### Removing a node

1. **How will the user remove a node?**
   As today: Remove in a box's right-click menu, Delete or Backspace, Remove Selected for several,
   or the command-line app's remove commands. Outside a plan, only components, build units,
   external systems and package groups can be removed; under a plan, code items and external
   packages can be too. **(A)**

2. **How will the node's connections get removed?**
   By the removal itself, with nothing more for the user to do. Every connection to or from the
   removed node, or to or from anything inside it, is removed with it. *(clarified "all")* **(B)**
   1. **What happens outside a plan?**
      Removing a build unit, its component or an external system already removes every link to or
      from it. **(A)**
   2. **What happens under a plan?**
      Today a connection coming **out of** a removed node (or out of anything inside it) is
      already marked removed, because it belongs to its source. A connection coming **into** a
      removed node from somewhere else is left unchanged and still drawn as if nothing happened to
      it. It will be marked removed too, drawn red like any removed line. **(B)**
   3. **Which connections count?**
      Every kind, in either direction: calls, inherits and implements links found in the code,
      saved links, and source and package references between build units. A connection already
      removed by the plan stays as it is. *(clarified "all")* **(B)**
   4. **Are the removed connections changes of their own?**
      No. They follow the node's removal: they aren't listed on their own and can't be reverted on
      their own. *(Q1)* **(C)**
   5. **What happens to the method flows that use a removed member?**
      Every step in another method's flow that uses a removed member (or a member inside a removed
      node) is removed too, following the removal, so flows and "calls" links stay in step. It's
      drawn red in that flow, like any removed step. *(Q2)* **(C)**

3. **How will the user see what was removed?**
   As today: removed lines are drawn red under the open plan, Show Removed hides them while off,
   and the change list and the command-line app's plan status show them. **(A)**

4. **How will the user undo it?**
   By reverting the node's removal, which brings back the node, every connection removed with it
   and every flow step removed with it. None of them can be brought back on its own. *(Q1)*
   **(B)**

### Changing a member's signature

5. **How will the user change a member's signature?**
   As today, under a plan: Edit on a member's box, or the command-line app's code edit command,
   changing its name, kind, parameters or return type. Members can only be changed under a plan.
   **(A)**

6. **How will the connections to the member get marked?**
   By the signature change itself, with nothing more for the user to do. Every connection that
   ends at the member is marked modified, except one the plan already removes.
   *(clarified "all")* **(C)**
   1. **Which edits count as a signature change?**
      Changing its name, kind, parameters or return type. Changing only its description or other
      details marks nothing. *(Q3)* **(C)**
   2. **What happens to a connection the plan adds?**
      It stays new, as any edit after an add does. **(A)**
   3. **What happens when the signature goes back to how it is in the code?**
      The member's change is dropped, as today, and every mark it made goes with it. The same
      happens when the member's change is reverted. *(Q5)* **(B)**

7. **How will the callers get marked?**
   The item at the start of each marked connection, its caller, is marked modified too, and so,
   as today, is every box holding it. A caller the plan adds stays new; one the plan removes
   stays removed (its connections are already removed). **(C)**
   1. **What happens to the caller's method flow?**
      Each step in the caller's method flow that uses the member is marked modified too, so the
      user sees exactly where the call needs changing. *(Q4)* **(C)**
   2. **Are the marks changes of their own?**
      No. The marked connections, callers and flow steps follow the member's change: they aren't
      listed on their own and can't be reverted on their own. A caller with a change of its own
      keeps it when the mark goes. *(Q5)* **(C)**

8. **How will the user see the marks?**
   As today for modified items: drawn yellow under the open plan, picked up by Show Only Diffs,
   and shown in the command-line app's plan status. In the change list, only the member's change
   is listed; the marks follow it. *(Q5)* **(A)**

### Command-line app

9. **Will agents get the same behavior?**
   Yes. Removing a node or changing a member's signature through the command-line app removes or
   marks the same connections, callers and flow steps, and its output shows them with their plan
   status.
   **(B)**

## Domain model

| Concept | Status |
|---|---|
| [Plan](../../docs/domain/planning/plan.md) | documented |
| [Plan Change](../../docs/domain/planning/plan-change.md), with its plan status | documented |
| [Integration](../../docs/domain/integration/integration.md) (a connection) | documented |
| [Member](../../docs/domain/map/code/member.md), and its signature | documented; the signature is part of what a planned member is named with |
| Caller | documented, as a "calls" [Integration](../../docs/domain/integration/integration.md)'s source |
| [Member Use](../../docs/domain/map/code/flow/member-use.md) and [Method Flow](../../docs/domain/map/code/flow/method-flow.md) | documented |
| [Component](../../docs/domain/map/component.md), [Build Unit](../../docs/domain/map/build-unit.md), [External System](../../docs/domain/map/external-system.md), [External Package](../../docs/domain/map/external-package.md), [Package Group](../../docs/domain/map/package-group.md), [Namespace](../../docs/domain/map/code/namespace.md), [Code Folder](../../docs/domain/map/code/code-folder.md), [Code File](../../docs/domain/map/code/code-file.md), [Type](../../docs/domain/map/code/type.md) | documented |
| [Actual State](../../docs/domain/map/actual-state.md) | documented |
| Remove, Revert Change, the change list, Show Removed, Show Only Diffs | in the product; actions and views, not domain concepts |

**Remove a node** (1, 2, 4)
- Relationships: the user removes a node *from* the system or *in* a plan. Its connections, *to*
  or *from* it or anything inside it, are removed *with* it, and so are the flow steps in other
  methods that use a removed member.
- Business policies: **every** connection goes, of every kind, in either direction. Outside a plan
  this is already so. A connection or step the plan already removes stays as it is. What's removed
  with the node **follows** its removal: it isn't listed or reverted on its own.
- Business events: **when** the node is removed, its connections and the steps using it are removed
  at the same time. **When** the removal is reverted, they come back.

**Change a member's signature** (5, 6, 7)
- Relationships: the user changes a member *in* a plan. Each connection ending *at* the member is
  marked, and so is its caller, *from* which the connection starts, and each step *in* the caller's
  method flow that uses the member.
- Business policies: **only** a change to the name, kind, parameters or return type marks them.
  **Every** connection ending at the member is marked **except** one the plan removes. A new
  connection, caller or step stays new; a removed one stays removed. The marks **follow** the
  member's change: they aren't listed or reverted on their own, and a caller's own change stays.
- Business events: **when** the signature changes, the connections, callers and steps are marked
  modified at the same time. **When** the member's change is reverted, or its signature goes back
  to how it is in the code, the marks go.

**See and undo** (3, 4, 8)
- Relationships: removals and marks show *on* the map, *in* method flows and *in* the command-line
  app; the change list lists only the change that caused them.
- Business policies: shown like any other removed or modified item.

## Domain changes

- **Redefines** [Integration](../../docs/domain/integration/integration.md) (from 2 and 6),
  `integration/integration.md`:
  - **Concept doc, Rules:** add "Under a plan, removing an item removes every link to or from it or
    anything inside it, of every kind, not only the links out of it; the links follow the removal,
    so they aren't listed or reverted on their own." and "Under a plan, changing a member's name,
    kind, parameters or return type marks every link ending at it modified, except one the plan
    removes; a new link stays new. The marks follow the member's change and go when it's reverted
    or changed back."
  - **Related concept docs:** none change.
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change.
- **Redefines** [Plan Change](../../docs/domain/planning/plan-change.md) (from 2, 4, 6 and 7),
  `planning/plan-change.md`:
  - **Concept doc, Rules:** add "A removal takes with it every link into or out of the removed item
    or anything inside it, and every member use of a removed member in another method flow; they
    follow the removal and come back when it's reverted." and "A change to a member's name, kind,
    parameters or return type marks every link ending at it, each caller at the start of one, and
    each member use of it in a caller's method flow modified; the marks follow the member's change,
    aren't listed or reverted on their own, and go when it's reverted or changed back."
  - **Related concept docs:** none change.
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change.
- **Redefines** [Member](../../docs/domain/map/code/member.md) (from 5 and 6),
  `map/code/member.md`:
  - **Concept doc, Rules:** add "A member's signature is its name, kind, parameters and return
    type. Changing it in a plan marks every link ending at the member, the caller at the start of
    each, and each use of it in the callers' method flows modified. Removing a member in a plan
    removes its links and every use of it in other method flows."
  - **Related concept docs:** none change.
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change.
- **Redefines** [Member Use](../../docs/domain/map/code/flow/member-use.md) (from 2.5 and 7.1),
  `map/code/flow/member-use.md`:
  - **Concept doc, Rules:** add "Under a plan, a member use of a removed member is removed with it,
    and one of a member whose signature changes is marked modified; both follow the member's
    change."
  - **Related concept docs:** none change.
  - **`README.md`:** no change.
  - **`ontology.ttl`:** no change.

## Non-functional requirements

None.

## Open questions

- **Q1** (2.4, 4): Are the connections removed with a node changes of their own, each listed in the
  change list and reverted on its own, or do they only follow the node's removal, coming back when
  it's reverted and never reverted apart from it (as the connections out of a removed node do
  today)?
  - **Answer:** They follow the removal.
- **Q2** (2.5): When a plan removes a member, are the steps in other methods' flows that use it
  removed too, as the "calls" links to it are?
  - **Answer:** Remove them too.
- **Q3** (6.1): Which edits to a member count as a signature change: its name, kind, parameters,
  return type? Does changing its description or other details count?
  - **Answer:** Name, parameters, return type and kind. Not the description or other details.
- **Q4** (7.1): Is the step in a caller's method flow that uses the member marked modified too?
  - **Answer:** Yes, mark the step.
- **Q5** (6.3, 7.2): Are the marked connections and callers changes of their own, each listed and
  reverted on its own, or do they only follow the member's change, going away when it's reverted
  or changed back?
  - **Answer:** They follow the member's change.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

Fixed while checking: added Caller and Member Use to the Domain model (C2); restated "held by its
source" as "belongs to its source" in domain terms (C5). After clarifying: added Member Use to
Domain changes, since its uses are now removed or marked with the member (C3); added "follows the
change" to the words used (C2).
