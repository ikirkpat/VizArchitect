# Request 016: Diffs Only view

**Source:** reported directly

> As an agent or architect, I want to hide all nodes that don't have a diff in a plan so that I can
> focus on what matters in the plan and not get overwhelmed by all the extra stuff.
>
> The UX for this feature (all of this only applies to plan mode unless explicitly stated
> otherwise):
>
> A. Add a menu item in "View" called "Diffs Only" (available only when viewing a plan). This button
> will act as a toggle. When toggled on, all nodes that aren't diff nodes (ones that aren't
> added/modified/removed) or referenced directly by a diff node get hidden. Toggle it off to restore
> them to the state they were in before being hidden.
>
> B. Add a context menu on all nodes that have hidden nodes connected to them called "Show Connected
> Nodes". This unhides the nodes that have a connection to or from that node.

## Clarified terms

| Term in the request | What it means |
|---|---|
| "hide **all** nodes that don't have a diff" / "**all** nodes that aren't diff nodes … get hidden" | Every node, no exceptions, on every kind of level (the method flow included). Anything that isn't a diff node and isn't directly connected to one is hidden. |
| "a context menu on **all** nodes that have hidden nodes connected to them" | Only nodes with a connected node hidden by Diffs Only or by the box menu's Hide. A node left off the map by a View toggle (Show External Packages, Show Platform Libraries, Show Other Build Units) doesn't count. |
| "**all** of this **only** applies to plan mode unless explicitly stated otherwise" | Diffs Only is plan-only. Show Connected Nodes works outside plans too, because it also brings back nodes hidden with Hide. |
| "available **only** when viewing a plan" | The Diffs Only item isn't in the View menu at all unless a plan is open. Closing the plan turns Diffs Only off. |

Words used below:

- **Node**: a box on the map: a system, external system, component, build unit, external package,
  package group, namespace, code folder, code file, type or member, or a step in a method flow.
- **Diff node**: a node whose plan status in the open plan is new, removed, modified, renamed or
  moved, including one whose change is flagged ("⚠ Plan"). Any other node is not a diff node.
- **Connected**: joined by a line drawn on the level being viewed, in either direction, rolled up
  or not.
- **Changed line**: a line the open plan adds, removes or changes. A rolled-up line is changed when
  any link it stands for is. In a method flow, the joins between steps are never changed lines.

## Breakdown

### Desktop app

1. **How will the user turn Diffs Only on?**
   With a new **View → Diffs Only** menu item that works as an on/off toggle. While it's on, every
   level the user views is filtered, like the other View toggles. **(C)**
   1. **How will the user see whether Diffs Only is on?**
      The menu item shows a check mark while it's on, like the other View toggles. **(C)**
   2. **How will the menu item come and go with the plan?**
      It's in the View menu only while a plan is open. When the user closes the plan, the item goes
      away and Diffs Only turns off, bringing the hidden nodes back. **(C)**
      1. **How will Diffs Only behave when the user opens a different plan while it's on?**
         It stays on and filters by the new plan's diffs. *(Q1)* **(C)**

2. **How will the product decide which nodes are diff nodes?**
   A node is a diff node when the open plan marks it new, removed, modified, renamed or moved. The
   product already marks every node with its plan status and colors it on the map. Because a box is
   "modified" whenever the plan changes anything inside it, every box that holds a change is
   already a diff node, up to the system itself. **(A)**
   1. **How will a node with a flagged change ("⚠ Plan") be treated?**
      It counts as a diff node and stays visible, since it needs the planner's attention. *(Q2)*
      **(C)**
   2. **How will a changed line (a link the plan adds or removes) affect which nodes stay?**
      No special rule is needed. The product already marks a link's source node modified when the
      plan adds or removes the link, so the source is a diff node. The target isn't marked, but it
      stays because the changed line (a removed one stays drawn) connects it to the source (3). The
      target's other neighbors are hidden unless they're diffs themselves. *(Q3)* **(A)**

3. **How will the product decide which nodes are "referenced directly by a diff node"?**
   A node stays visible when a changed line drawn on the level joins it to a diff node. An
   unchanged node joined to a diff node only by unchanged lines is hidden. Only one step out: the
   neighbors of those neighbors are hidden unless they're diff nodes themselves. *(Q16)* **(C)**
   1. **Which direction of line counts?**
      Either direction: nodes the diff node uses and nodes that use it. *(Q4)* **(C)**
   2. **How will a rolled-up line count?** (On higher levels one line stands for many links between
      the things inside two boxes.)
      It counts when it's a changed line, that is, when any link it stands for is added, removed
      or changed. *(Q5, Q16)* **(C)**
   3. **How will steps in a method flow be treated?**
      The plan never changes the joins between steps, so only the changed steps and the steps
      holding them stay. *(Q16)* **(C)**

4. **How will the non-diff nodes be hidden?**
   The same way the box menu's Hide works today: the node, and the lines to it, are taken off the
   map. The difference is that Diffs Only hides them all at once, on every level. **(B)** Today
   Hide works on the world view, the System level, a component's level and the code level, but not
   in a method flow; Diffs Only also hides steps in a method flow. **(C)**
   1. **How far does Diffs Only reach?**
      Every level the user views while it's on, not only the one on screen when it was turned on.
      *(Q6)* **(C)**
   2. **How will nodes inside other nodes (an expanded box's contents) be treated?**
      The same as any node: hidden unless it's a diff node or connected to one. A box that holds a
      diff node is itself modified, so it stays. **(C)**
   3. **How will the map change when the plan changes while Diffs Only is on** (the planner adds,
      edits or reverts a change)?
      Right away: a new change shows its node and its neighbors, and a reverted change hides them
      again (unless the user brought them back by hand). *(Q7)* **(C)**
   4. **What will the user see on a level where nothing is left to show?**
      An empty map with a short message, such as "Nothing in this plan changes here." *(Q8)*
      **(C)**

5. **How will the user turn Diffs Only off and get the map back?**
   By clicking View → Diffs Only again (or by closing the plan). Every node Diffs Only hid comes
   back. A node the user had hidden by hand before turning Diffs Only on stays hidden. **(C)**
   1. **How will nodes the user hides by hand, or brings back, while Diffs Only is on be treated
      when it's turned off?**
      Hand-made changes are kept. Turning Diffs Only off only undoes its own hiding: a node the
      user hid with Hide while it was on stays hidden, and a node the user brought back while it
      was on stays shown, even one that had been hidden by hand before. *(Q9)* **(C)**
   2. **How will Show Hidden… and Show All Hidden treat nodes Diffs Only hid?**
      Show Hidden… lists them along with hand-hidden nodes, and a node shown from it stays shown
      while Diffs Only stays on. Show All Hidden brings back every hidden node and also turns Diffs
      Only off. *(Q10)* **(B)**
   3. **How long is Diffs Only remembered?**
      Only while a plan stays open. Hidden boxes today are kept while the system is open and never
      saved, and the open plan is never saved either. **(A)**

6. **How will the user find the nodes that have hidden neighbors?**
   Right-clicking a node shows **Show Connected Nodes** in its box menu only when at least one node
   connected to it (a line to it or from it) is hidden by Diffs Only or by Hide. Nodes left off by
   the View toggles don't count. **(C)**
   1. **How will the product know a hidden node is connected?**
      Through the lines between them on the level being viewed, which the product already knows
      even while one end is hidden. **(C)**
   2. **When will Show Connected Nodes be offered?**
      With or without a plan open, on every level where a node can be hidden: the world view, the
      System level, a component's level and the code level, plus the method flow while Diffs Only
      is on. **(C)**

7. **How will Show Connected Nodes bring nodes back?**
   It shows every node with a line to or from the chosen node that's hidden by Diffs Only or Hide,
   with their lines. It goes one step out only. Nodes left off by the View toggles stay off.
   **(C)**
   1. **How will the brought-back nodes behave if Diffs Only is still on?**
      They stay shown, even after Diffs Only is turned off (see 5.1). **(C)**
   2. **How will their lines show if the user has used Hide All Connections?**
      The lines between the chosen node and the nodes it brings back come back too, the way Show
      Connections To/From This brings back lines today. *(Q11)* **(B)**

### Command-line app

8. **How will an agent ask for only a plan's diffs?** *(Q12)*
   When reading a level of the map under a plan, the agent can ask for diffs only. The answer then
   holds only diff nodes and the nodes directly connected to them, by the same rules as the desktop
   (2, 3, 4.2). This includes reading a method flow, which is a level of the map. **(C)**
   1. **Which reads offer diffs only?**
      Only reads of a map level (and a method flow). Finding items by name and the plain lists
      don't. *(Q13)* **(C)**
   2. **How will the agent know that items were left out?**
      Each item in the answer says whether it has connected items that were left out, so the agent
      knows to read the level again without diffs only when it needs them. *(Q14)* **(C)**
   3. **What happens if the agent asks for diffs only without naming a plan?**
      The read fails with a clear message that diffs only needs a plan to be named. *(Q15)* **(C)**
   4. **How will the agent see the whole level again?**
      By reading the level without asking for diffs only. Each read stands on its own, so nothing
      is remembered between reads. **(A)**

## Domain model

| Concept | Status |
|---|---|
| [Plan](../../docs/domain/planning/plan.md) | documented |
| [Plan Change](../../docs/domain/planning/plan-change.md), with its plan status and flags | documented |
| Diff node (a node with a plan change, flagged or not) | documented, as the plan status of a [Plan Change](../../docs/domain/planning/plan-change.md); "diff node" is the request's word for it |
| Node: [System](../../docs/domain/map/system.md), [External System](../../docs/domain/map/external-system.md), [Component](../../docs/domain/map/component.md), [Build Unit](../../docs/domain/map/build-unit.md), [External Package](../../docs/domain/map/external-package.md), [Package Group](../../docs/domain/map/package-group.md), [Namespace](../../docs/domain/map/code/namespace.md), [Code Folder](../../docs/domain/map/code/code-folder.md), [Code File](../../docs/domain/map/code/code-file.md), [Type](../../docs/domain/map/code/type.md), [Member](../../docs/domain/map/code/member.md) | documented |
| [Method Flow](../../docs/domain/map/code/flow/method-flow.md) and its steps | documented |
| Connection: [Integration](../../docs/domain/integration/integration.md) (a line on the map, rolled up or not) | documented |
| Hidden node | in the product today (Hide, Show Hidden…, Show All Hidden), but screen state, not a domain concept; not documented |
| Diffs Only | new; a view setting in the desktop app and a read option in the command-line app, not a domain concept |
| Show Connected Nodes | new; a view action, not a domain concept |

**Turn Diffs Only on** (1, 2, 3, 4)
- Relationships: the user turns Diffs Only on *for* the open plan; it hides nodes *on* every level
  based *on* each node's plan status *in* that plan and its lines *to or from* diff nodes.
- Business policies: available **only** while a plan is open. A node stays **only if** it's a diff
  node (flagged changes included) or joined to one by a changed line drawn on the level. The target of a
  changed link isn't a diff node; it stays as the neighbor of the link's source, which the plan
  marks modified. No exceptions, on every kind of level.
- Business events: **when** the user turns it on, the non-diff nodes are hidden on every level.

**Change the plan while Diffs Only is on** (4.3)
- Relationships: a plan change shows or hides its node and neighbors.
- Business policies: nodes the user brought back by hand stay shown.
- Business events: **when** a change is added, edited or reverted, the map updates right away.

**Open a different plan** (1.2.1)
- Relationships: Diffs Only filters *by* the newly open plan.
- Business events: **when** another plan opens, Diffs Only stays on and refilters.

**Close the plan** (1.2)
- Relationships: closing the plan turns Diffs Only *off*.
- Business policies: the menu item is shown **only if** a plan is open.
- Business events: **when** the plan closes, Diffs Only turns off and the nodes it hid come back.

**Turn Diffs Only off** (5)
- Relationships: the user turns it off; it brings back the nodes it hid.
- Business policies: only Diffs Only's own hiding is undone; nodes hidden by hand stay hidden,
  and nodes brought back by hand stay shown.
- Business events: **when** turned off, the nodes Diffs Only hid come back.

**Show hidden nodes** (5.2)
- Relationships: Show Hidden… and Show All Hidden work on nodes hidden by Diffs Only as well as
  by Hide.
- Business policies: a node shown from Show Hidden… stays shown while Diffs Only stays on.
- Business events: **when** the user picks Show All Hidden, every hidden node comes back and
  Diffs Only turns off.

**Show Connected Nodes** (6, 7)
- Relationships: the user shows connected nodes *from* one node; it brings back nodes joined
  *to* or *from* it by a line, and those lines.
- Business policies: offered **only if** the node has a connected node hidden by Diffs Only or
  Hide; nodes left off by View toggles don't count. Works with or without a plan open. One step
  out only. The lines come back even if connections are hidden.
- Business events: **when** chosen, those nodes and their lines come back.

**Read a level as diffs only** (8)
- Relationships: an agent reads a level of the map *under* a plan; the answer holds diff nodes and
  nodes connected to them, and marks each item that has connected items left out.
- Business policies: offered **only** on map-level and method flow reads. Refused **if** no plan
  is named.
- Business events: none; each read stands on its own.

## Domain changes

None. Diff node is the request's name for a node with a plan status other than "unchanged", which [Plan Change](../../docs/domain/planning/plan-change.md) already
defines. Hiding nodes, Diffs Only and Show Connected Nodes are screen state, view actions and a
read option, like the existing Hide and View toggles, which the domain docs don't cover.

## Non-functional requirements

- Diffs Only and Show Connected Nodes only change what's on screen, and a diffs-only read only
  reads: none of them change the plan or the system, so they work while another app holds the edit
  lock (implied by the request treating them as View actions that hide and show).

## Open questions

- **Q1** (1.2.1): If Diffs Only is on and the user opens a different plan, should it stay on and
  recompute for the new plan, or turn off?
  - **Answer:** Stay on and filter by the new plan's diffs.
- **Q2** (2.1): Does a node whose change is flagged ("⚠ Plan", no longer lines up with the code)
  count as a diff node and stay visible?
  - **Answer:** Yes, it stays visible.
- **Q3** (2.2): When the plan adds or removes a link between two nodes, should both ends stay
  visible?
  - **Answer:** Yes, both ends stay, but through rules the request already has, not a special
    one. The plan already marks a changed link's source modified, so it's a diff node; the target
    stays because the changed line connects it to the source (Q4). The target isn't a diff node,
    so its other neighbors are hidden. (First answered "both ends count as diff nodes"; changed so
    popular targets don't pull their other neighbors back onto the map.)
- **Q4** (3.1): Does "referenced directly by a diff node" mean only lines that start at the diff
  node, or lines in either direction?
  - **Answer:** Either direction.
- **Q5** (3.2): On levels where one line rolls up many links, does a node joined to a diff node by
  a rolled-up line count as directly connected?
  - **Answer:** Yes, when the line is a changed line (Q16). (First answered "any line drawn on the
    level counts"; changed because a box holding one change kept every box it uses on screen.)
- **Q6** (4.1): Does Diffs Only apply only to the level on screen when it's turned on, or to every
  level the user visits while it's on?
  - **Answer:** Every level, like the other View toggles.
- **Q7** (4.3): While Diffs Only is on, should the map update straight away when the plan changes,
  or stay as it was until the user turns it off and on again?
  - **Answer:** Update right away.
- **Q8** (4.4): On a level with no diff nodes, should the map just be empty, or show a message?
  - **Answer:** Show a message, such as "Nothing in this plan changes here."
- **Q9** (5.1): When Diffs Only is turned off, what happens to nodes the user hid by hand while it
  was on, and to nodes the user brought back while it was on?
  - **Answer:** Keep hand-made changes: turning it off only undoes Diffs Only's own hiding.
- **Q10** (5.2): Should Show Hidden… list, and Show All Hidden bring back, the nodes Diffs Only
  hid? If so, does Diffs Only stay on afterward?
  - **Answer:** Yes, and Show All Hidden also turns Diffs Only off.
- **Q11** (7.2): If the user has used Hide All Connections, should Show Connected Nodes also
  bring back the lines to the nodes it shows?
  - **Answer:** Yes, bring those lines back.
- **Q12** (8): Should the command-line app also let an agent ask for only the diff items and their
  direct neighbors, or is this request for the desktop app only?
  - **Answer:** Include the command-line app.
- **Q13** (8.1): In the command-line app, which reads should offer diffs only?
  - **Answer:** Map reads only (reading a level of the map), not find or the plain lists.
- **Q14** (8.2): What should a diffs-only read tell the agent about items it left out?
  - **Answer:** Each shown item says whether it has connected items that were left out.
- **Q15** (8.3): What should happen if an agent asks for a diffs-only read without naming a plan?
  - **Answer:** Refuse with a clear failure saying diffs only needs a plan.
- **Q16** (3, 3.2, 3.3): Should an unchanged node stay just because a line joins it to a diff node?
  - **Answer:** No. It stays only when that line is itself added, removed or changed by the plan.
    An unchanged node joined to diff nodes only by unchanged lines is hidden. In a method flow,
    only the changed steps and the steps holding them stay. (Asked after trying the app: on a plan
    that removes authorization, a build unit holding one change kept every namespace it uses on
    screen.)

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

Fixed while checking: added the "Show hidden nodes", "Change the plan", "Open a different plan"
and "Read a level as diffs only" actions to the Domain model (C2), and noted the command-line read
option under Diffs Only (C2).
