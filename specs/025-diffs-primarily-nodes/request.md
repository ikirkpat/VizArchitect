# Request 025: Diffs menu with Primarily Nodes

**Source:** reported directly

> I want to hide every unchanged neighbor, including lines that end with unchanged neighbors (even
> if the line itself is changed).
>
> UX:
>
> - Turn "Diffs Only" into a menu called "Diffs" with 1 action and 1 toggleable item:
>   - The current version of "Diffs Only" becomes the action under it called "Show Only Diffs".
>   - Add a toggleable item called "Primarily Nodes". This will make it so "Show Only Diffs" hides
>     even changed lines if their target is unchanged. Untoggled, the behavior will be that those
>     changed lines show with their target even if the target is unchanged.

Added later (reported directly):

> Add another modifier toggler under "Diffs" that hides removed nodes and connections. This will
> be called "Show Removed". Default is on; turn off to hide the nodes and connections that are
> marked as removed.

(The request first named the toggle "Reduce Noise" and said it changes "Primarily Nodes". The user
corrected it to the wording above.)

## Clarified terms

| Term in the request | What it means |
|---|---|
| "hide **every** unchanged neighbor" | Only while Primarily Nodes is on, and only the unchanged **target** of a changed line coming from a diff node (Q4). That target is hidden along with the line. An unchanged node that is the **source** of a changed line into a diff node still stays. With Primarily Nodes off, Show Only Diffs keeps today's Diffs Only behavior. |

Words used below (same as request 016):

- **Node**: a box on the map, or a step in a method flow.
- **Diff node**: a node the open plan marks new, removed, modified, renamed or moved, or whose
  change is flagged ("⚠ Plan"). A box holding a change is itself modified, so it's a diff node.
- **Changed line**: a line the open plan adds, removes or changes. This includes lines that change
  only because the box at one end is added, removed or moved. A rolled-up line is changed when any
  link it stands for is changed.
- **Unchanged neighbor**: a node that isn't a diff node, but a changed line joins it to a diff node.
  Today Diffs Only keeps these on screen.
- **Unchanged target**: an unchanged neighbor at the far end of a changed line that starts at a
  diff node. For example, the plan removes a class, and an untouched class it called is the
  unchanged target of each removed call.

## Breakdown

### Desktop app

1. **How will the user find the Diffs Only features?**
   In a new **Diffs** submenu of the View menu. It takes the place of the Diffs Only item, like the
   Layout submenu, and holds **Show Only Diffs**, **Primarily Nodes** and **Show Removed**. *(Q1)* **(B)**
   1. **When will the Diffs submenu be available?**
      Only while a plan is open, the same as Diffs Only today. With no plan open, the whole submenu
      isn't in the View menu. *(Q2)* **(B)**

2. **How will the user show only the diffs?**
   With **Show Only Diffs**, which is today's Diffs Only under a new name. It hides every node that
   isn't a diff node, and keeps unchanged neighbors according to Primarily Nodes (3). **(B)**
   1. **How will the user see whether it's on, and turn it off?**
      It stays an on/off toggle with a check mark, like Diffs Only today. Clicking it again brings
      back the nodes it hid. *(Q3)* **(A)**
   2. **How will everything else about it behave?**
      The same as Diffs Only today. It applies to every level and updates right away when the plan
      changes. An empty level shows "Nothing in this plan changes here." It keeps nodes the user
      hid or brought back by hand. It works with Show Hidden… and Show All Hidden, and it turns off
      when the plan closes. **(A)**

3. **How will the user choose whether unchanged targets stay?**
   With **Primarily Nodes**, an on/off item in the Diffs submenu with a check mark while it's on.
   **(C)**
   1. **What will Show Only Diffs keep while Primarily Nodes is on?**
      Diff nodes, plus any unchanged node that is the source of a changed line into a diff node.
      Every unchanged target is hidden, even though a changed line joins it to a diff node. The
      changed line goes with it, the way a line to a hidden node goes today. *(Q4)* **(C)**
      1. **What about an unchanged node at the source end of a changed line?** (For example, an
         untouched class that calls a class the plan removes.)
         It stays, with the line, as it does today. Primarily Nodes only hides targets. *(Q4)*
         **(A)**
      2. **How will the user find what was left out?**
         The same way as today. A kept node with a hidden neighbor offers **Show Connected Nodes**,
         which brings the neighbor and the line back. **(A)**
   2. **What will Show Only Diffs keep while Primarily Nodes is off?**
      Today's Diffs Only result: diff nodes, plus every unchanged neighbor that a changed line joins
      to a diff node (in either direction), with that line. **(A)**
   3. **How will turning Primarily Nodes on or off change the map?**
      If Show Only Diffs is on, the map updates right away, the same as when the plan changes. If
      it's off, nothing changes on screen, and the setting applies the next time Show Only Diffs is
      turned on. *(Q5)* **(C)**
   4. **Is Primarily Nodes on or off at first, and how long is it remembered?**
      It starts off. The choice lasts while the app is open, across plans, and isn't saved when the
      app closes. *(Q6)* **(C)**

4. **How will a method flow be treated?**
   No change. The joins between steps are never changed lines, so a method flow already shows only
   changed steps and the steps holding them. Primarily Nodes makes no difference there. **(A)**

5. **How will the user hide what the plan removes?**
   With **Show Removed**, a third item in the Diffs submenu, on/off with a check mark. It starts
   on. Turned off, the map hides every removed node and removed line, whenever a plan is open,
   whether or not Show Only Diffs is on. *(Q8)* **(C)**
   1. **Which nodes count as removed?**
      Every node the plan marks removed, which includes everything inside a removed node, and
      removed steps in a method flow. **(A)**
   2. **Which lines count as removed?**
      A line the plan marks removed. A rolled-up line is removed only when every link it stands
      for is removed; one still carrying a link that isn't removed stays. *(Q9)* **(C)**
   3. **What happens to boxes Show Only Diffs kept only because of a removal?**
      An unchanged box joined to a diff node only by removed lines goes too. A box that counts as
      changed only because it holds a removed item stays, so the user can still see where
      something was removed. *(Q10)* **(C)**
   4. **How will turning Show Removed on or off change the map?**
      Right away, on every level, the same as the other Diffs items. **(C)**
   5. **How will the user get a hidden removed node back?**
      The same ways as a node Show Only Diffs hides: Show Hidden… lists it, and Show Connected
      Nodes brings it back with its lines. A node brought back stays shown while Show Removed stays
      off. Turning Show Removed on forgets which were brought back. *(Q11)* **(B)**
   6. **How will Show All Hidden treat it?**
      Show All Hidden brings back every hidden node, so it also turns Show Removed back on, as it
      turns Show Only Diffs off. *(Q14)* **(B)**
   7. **How long is Show Removed remembered?**
      Like Primarily Nodes: per window, copied to a new window, kept across plans, never saved.
      *(Q12)* **(C)**
   8. **What does a level show when everything on it is removed?**
      Its normal empty hint, as for any level with nothing to show, or "Nothing in this plan
      changes here." while Show Only Diffs is on. **(A)**

### Command-line app

6. **How will an agent read a level as diffs only?**
   As it does today. The command-line diffs-only read doesn't get a Primarily Nodes option. This
   request is for the desktop app only, Show Removed included. *(Q7, Q13)* **(A)**

## Domain model

| Concept | Status |
|---|---|
| [Plan](../../docs/domain/planning/plan.md) | documented |
| [Plan Change](../../docs/domain/planning/plan-change.md), with its plan status and flags | documented |
| Diff node | documented, as the plan status of a [Plan Change](../../docs/domain/planning/plan-change.md) |
| Unchanged neighbor, unchanged target | the request's words for nodes that aren't diff nodes but that a changed line joins to one; not domain concepts |
| Node: [System](../../docs/domain/map/system.md), [External System](../../docs/domain/map/external-system.md), [Component](../../docs/domain/map/component.md), [Build Unit](../../docs/domain/map/build-unit.md), [External Package](../../docs/domain/map/external-package.md), [Package Group](../../docs/domain/map/package-group.md), the code concepts under [map/code](../../docs/domain/map/code/) | documented |
| [Method Flow](../../docs/domain/map/code/flow/method-flow.md) and its steps | documented |
| Changed line: an [Integration](../../docs/domain/integration/integration.md) the plan changes, with its source and target | documented |
| Diffs submenu | new; a menu in the desktop app, not a domain concept |
| Show Only Diffs | renamed from Diffs Only; a view setting, not a domain concept |
| Primarily Nodes | new; a view setting, not a domain concept |
| Show Removed | new; a view setting, not a domain concept |
| Removed node, removed line | documented, as the "removed" plan status of a [Plan Change](../../docs/domain/planning/plan-change.md) |
| Show Connected Nodes, Show Hidden…, Show All Hidden | in the product; view actions, not domain concepts |

**Show only diffs** (2)
- Relationships: the user shows only the diffs *of* the open plan. It hides nodes *on* every level
  based *on* their plan status and on the changed lines joining them *to* diff nodes.
- Business policies: available **only** while a plan is open. An unchanged target stays **only
  if** Primarily Nodes is off. An unchanged source of a changed line into a diff node always stays.
- Business events: **when** turned on, the non-diff nodes are hidden. **When** the plan changes,
  the map updates. **When** the plan closes, it turns off. Both work the same as Diffs Only today.

**Turn Primarily Nodes on or off** (3)
- Relationships: Primarily Nodes changes what Show Only Diffs keeps.
- Business policies: **if** it's on, unchanged targets of changed lines from diff nodes are hidden,
  along with those lines. **If** it's off, they stay. It starts off and isn't saved when the app
  closes.
- Business events: **when** it's turned on or off while Show Only Diffs is on, the map updates
  right away.

**Turn Show Removed on or off** (5)
- Relationships: Show Removed hides the nodes and lines the open plan marks removed, on every
  level, with or without Show Only Diffs.
- Business policies: available **only** while a plan is open. **If** off, removed nodes (and
  everything inside them), removed steps, and lines whose every link is removed are hidden. **If**
  Show Only Diffs is on too, an unchanged box kept only by removed lines goes as well; a box
  changed only by holding a removed item stays. It starts on, and lasts per window across plans,
  never saved.
- Business events: **when** turned on or off, the map updates right away. **When** turned on, it
  forgets which removed nodes were brought back by hand.

**Show hidden nodes** (5.5, 5.6)
- Relationships: Show Hidden… and Show Connected Nodes bring back removed nodes Show Removed hid.
- Business policies: a node brought back stays shown while Show Removed stays off.
- Business events: **when** the user picks Show All Hidden, Show Only Diffs turns off and Show
  Removed turns on.

**Show connected nodes** (3.1.2)
- Relationships: brings back the unchanged targets Primarily Nodes hid, with their lines.
- Business policies: unchanged from today.

## Domain changes

None. The Diffs submenu, Show Only Diffs, Primarily Nodes and Show Removed are menus and view settings, like the
existing View toggles, which the domain docs don't cover. Plan statuses and changed lines keep
their meaning, "removed" included.

## Non-functional requirements

- Show Only Diffs, Primarily Nodes and Show Removed only change what's on screen. They don't change the plan or
  the system, so they work while another app holds the edit lock. (Carried over from request 016,
  since these replace Diffs Only.)

## Open questions

- **Q1** (1): Is Diffs a submenu of View (where Diffs Only is now), or a new menu on the menu bar
  next to View?
  - **Answer:** A submenu of View.
- **Q2** (1.1): Is the Diffs menu, including Primarily Nodes, shown only while a plan is open, as
  Diffs Only is today?
  - **Answer:** Yes, only while a plan is open.
- **Q3** (2.1): Does Show Only Diffs stay an on/off toggle with a check mark, or become a one-time
  action?
  - **Answer:** It stays a toggle, the same as Diffs Only today.
- **Q4** (3.1, 3.1.1): With Primarily Nodes on, is an unchanged node hidden when it's the source of
  a changed line to a diff node, not only when it's the target?
  - **Answer:** No, targets only. An unchanged source of a changed line into a diff node stays.
- **Q5** (3.3): While Show Only Diffs is on, does turning Primarily Nodes on or off update the map
  right away?
  - **Answer:** Yes, right away.
- **Q6** (3.4): Is Primarily Nodes on or off when the user first opens a plan, and is the choice
  remembered after the plan or the app closes?
  - **Answer:** It starts off. The choice lasts while the app is open, across plans, and isn't
    saved.
- **Q7** (6): Should the command-line app's diffs-only read also offer Primarily Nodes?
  - **Answer:** No, this request is for the desktop app only.

- **Q8** (5): Does Show Removed hide removed nodes and lines only while Show Only Diffs is on,
  like Primarily Nodes, or whenever a plan is open?
  - **Answer:** Whenever a plan is open.
- **Q9** (5.2): Is a rolled-up line hidden only when every link it stands for is removed, or when
  any of them is?
  - **Answer:** Only when every link it stands for is removed.
- **Q10** (5.3): With Show Removed off, do boxes kept only because of a removed item also go: an
  unchanged box joined to a changed one only by a removed line, and a box that counts as changed
  only because it holds a removed item?
  - **Answer:** Only the first goes. A box changed only by holding a removed item stays.
- **Q11** (5.5): Can Show Connected Nodes and Show Hidden… bring back a removed node that Show
  Removed hid?
  - **Answer:** Yes, like any other hidden node.
- **Q12** (5.7): Is Show Removed remembered like Primarily Nodes (per window, copied to new
  windows, kept across plans, never saved)?
  - **Answer:** Yes, like Primarily Nodes.
- **Q13** (6): Is Show Removed desktop only, like Primarily Nodes?
  - **Answer:** Yes, desktop only.
- **Q14** (5.6): Should Show All Hidden also turn Show Removed back on, so removed nodes come back
  too?
  - **Answer:** Yes. Show All Hidden turns Show Only Diffs off and Show Removed on.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

Fixed while checking: added "Unchanged target", and Show Hidden… and Show All Hidden, to the Domain
model (C2). Added Show Removed, removed nodes and lines, and the "Show hidden nodes" action for
Show Removed to the Domain model (C2).
