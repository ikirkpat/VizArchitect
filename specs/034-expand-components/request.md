# Request 034: Expand a component in place

**Source:** reported directly

> I want to expand a component so that I can view the build units and code inside of it in the
> context of it's neighbors

## Clarified terms

The request has no absolute terms ("all", "only", "never" and so on), so there was nothing to
clarify.

Words used below:

- **Open a component**: go to the component's own level of the map (double-click, or Open in its
  menu). The other components leave the screen, except where a link reaches them.
- **Expand a box**: show what's inside a box in place, with everything around it staying on the map.
  An **expanded** box shows its contents; a **closed** one shows only its name.
- **Neighbors**: the other components on the System level, next to the one being expanded
  ([Q2](#q2)).

## What users can do today

- On the System level, a component's box can be opened, but not expanded. To see its build units,
  the architect has to leave the System level.
- On a component's level, build units can be expanded, and so can the code inside them. Another
  component shows up there only as a frame around the build units that are linked to the ones being
  viewed.
- So there's no view that shows a whole component's insides next to the whole of its surroundings.

## Breakdown

### Desktop app

1. **How will the architect expand a component?**
   On the System level, the same three ways as any other box with contents: its +/− toggle, Expand
   in its right-click menu, or Ctrl+E while it's selected. **(C)**
   1. **On which levels will this work?**
      Open question [Q1](#q1). *Suggested: the System level only.* **(C)**
   2. **What happens to opening a component?**
      Nothing changes. Double-click and Open still go to the component's own level. **(A)**
   3. **Can several components be expanded at once?**
      Yes, as with other boxes. That's how the insides of two neighbors can be compared. **(C)**
   4. **What if the component has no build units?**
      It can't be expanded and has no toggle, like any box with nothing inside. **(C)**

2. **How will the architect view the build units inside it?**
   They're shown as boxes inside the component's box, which grows to fit them. **(C)**
   1. **Which build units are shown, and are they expanded?**
      Open question [Q3](#q3). *Suggested: every build unit of the component, each closed.* **(C)**
   2. **What does each build unit's box show?**
      What it shows on the component's level: its name, when its code was last generated, and its
      marks (new, code not found, code problem). **(B)**

3. **How will the architect view the code inside it?**
   By expanding a build unit in the component, then the namespaces or folders, files and types
   inside that, down to members. This works on a component's level today, and will work the same way
   inside an expanded component. **(B)**
   1. **Which code is shown in an expanded build unit?**
      All of its top namespaces or folders, not only the ones linked to something else. The whole
      system is being viewed, so no build unit is an outsider. **(C)**
   2. **How is the code grouped?**
      By namespace or by folder, following the window's Group Code by Folder choice. **(A)**
   3. **What if a build unit's code was never generated?**
      It has nothing to expand and says "Never generated". Expanding never reads code. **(A)**
   4. **How does the architect see a method's flow, or the code itself?**
      As today: opening a method shows its flow on its own level, and Open in Editor opens the code
      in the code editor. Flows aren't shown in place. **(A)**
   5. **Will external packages used by the code be shown?**
      Open question [Q6](#q6). *Suggested: yes, following Show External Packages.* **(C)**

4. **How will the architect see it in the context of its neighbors?**
   The other components stay on the System level while the component is expanded, and the lines show
   how its insides connect to them. **(C)**
   1. **Which neighbors stay?**
      Open question [Q2](#q2). *Suggested: every other component, linked or not.* **(C)**
   2. **What happens to the lines to and from the component?**
      Each line moves to the deepest shown box that holds its end, as when any other box is
      expanded. A line that ended at the component now ends at one of its build units, and once
      that's expanded, at the code inside it. **(B)**
      1. **What does a line look like when the neighbor is closed?**
         It ends at the neighbor's box and is named "references code in", with a count and Show
         Breakdown. **(B)**
      2. **What does a line look like when both are expanded?**
         It joins the two build units, types or members that are shown, named as on other levels:
         "package reference" between build units, "references" when one end is code that's still
         hidden, and "calls", "inherits" or "implements" between shown types and members. **(B)**
      3. **Are links inside the component shown?**
         Yes, between its build units and between the code inside them, as on its own level. **(B)**
      4. **What about hand-made links between build units of different components?**
         Open question [Q4](#q4). *Suggested: they count in the lines between components too.*
         **(B)**
   3. **How will the architect tell the components apart once several are expanded?**
      Each keeps its own frame, with its name in the header. Boxes inside use the darker blue of
      what's being looked at, since the whole system is. **(B)**
   4. **Will the neighbors make room?**
      Yes. Boxes never overlap after a box grows, as on other levels. A box the architect dragged
      keeps its place as far as that allows. **(B)**
   5. **How will the architect cut the picture down when it's too busy?**
      With what's there today: Hide, Hide Everything Else, Show Connected Nodes, Hide All
      Connections, and closing boxes. They'll work on the build units and code shown on the System
      level too. **(B)**
   6. **Is a run of expanded boxes that each show only one box folded into one box?**
      Open question [Q7](#q7). *Suggested: yes for what's inside a component, but the component's own
      box stays separate.* **(B)**

5. **How will the architect close it again?**
   With its toggle, Collapse in its menu, or Ctrl+E. Its lines go back to ending at the component.
   **(C)**
   1. **What happens to what was expanded inside it?**
      It's remembered: expanding the component again shows it as it was. **(B)**

6. **How long will a component stay expanded?**
   As long as any expanded box does today: while the system is open, in that map window. Leaving
   the System level and coming back keeps it. A window split off starts with a copy. It's never
   saved and is never unsaved work. **(B)**

7. **How will the architect act on what's shown inside?**
   1. **Which actions will be offered?**
      Open question [Q5](#q5). *Suggested: everything a build unit or code box offers on a
      component's level.* **(C)**
   2. **How will build units be moved between components there?**
      If [Q5](#q5) is answered as suggested: by dragging a build unit onto another component,
      expanded or closed, with the same checks and blue outline as today, or with Move to
      Component…. Dropped on empty space outside every component, it stays in its component: a build
      unit always belongs to one. **(B)**
   3. **How will a build unit be added there?**
      If [Q5](#q5) is answered as suggested: by right-clicking empty space inside the expanded
      component and picking Add build unit. Right-clicking empty space outside every component
      still offers Add component. **(B)**
   4. **How will Find treat what's shown inside?**
      As today: picking a result goes to that item's own level. **(A)**

8. **How will an expanded component look while a plan is open?**
   As other boxes do: each box and line has its plan color, an expanded component keeps its color in
   its header, and removed build units and code show in red unless Show Removed is off. Show Only
   Diffs hides unchanged boxes inside it too. **(B)**
   1. **Will Expand Diffs work on the System level?**
      It's greyed out there today because nothing on that level could be expanded. That reason goes
      away. Open question [Q8](#q8). *Suggested: yes.* **(B)**
   2. **Can a reviewer comment on what's shown inside?**
      Yes, on any box or line there, as on other levels. **(B)**

### Command-line app

9. **How will an agent see a component expanded among its neighbors?**
   An agent can already ask for a level with some boxes shown expanded, but not components on the
   System level. Open question [Q9](#q9). *Suggested: yes, components too.* **(B)**

### Left out

- Expanding the system's box in the world view, next to the external systems. The request is only
  about components.
- Saving which components are expanded.

## Domain model

| Concept | Status |
|---|---|
| [System](../../docs/domain/map/system.md) (its System level) | documented |
| [Component](../../docs/domain/map/component.md) | documented |
| [Build Unit](../../docs/domain/map/build-unit.md) | documented |
| [Namespace](../../docs/domain/map/code/namespace.md), [Code Folder](../../docs/domain/map/code/code-folder.md), [Code File](../../docs/domain/map/code/code-file.md), [Type](../../docs/domain/map/code/type.md), [Member](../../docs/domain/map/code/member.md) | documented |
| [Method Flow](../../docs/domain/map/code/flow/method-flow.md) | documented |
| [External Package](../../docs/domain/map/external-package.md), [Package Group](../../docs/domain/map/package-group.md) | documented |
| [Integration](../../docs/domain/integration/integration.md) (a link, drawn as a line) | documented |
| [Integration Pattern](../../docs/domain/integration/integration-pattern.md) | documented |
| [Folded Box](../../docs/domain/map/code/folded-box.md) | documented |
| [Map Window](../../docs/domain/workspace/map-window.md) | documented |
| [Edit Lock](../../docs/domain/storage/edit-lock.md) | documented |
| [Plan](../../docs/domain/planning/plan.md), [Plan Change](../../docs/domain/planning/plan-change.md), [Comment](../../docs/domain/planning/feedback/comment.md) | documented |
| [Code Editor](../../docs/domain/tools/code-editor.md) | documented |
| Neighbor | not a concept of its own: another component of the same system, seen next to this one |
| Expanded box, closed box | in the product; how a window shows a box, not a domain concept |

**Expand or close a component** (1, 5, 6)
- Relationships: an architect expands a component *on* the System level. The component shows the
  build units it holds. The map window keeps what's expanded.
- Business policies: a component can be expanded **only if** it holds a build unit. Several can be
  expanded at once. Expanding never changes the system or a plan, never reads code, and is never
  unsaved work.
- Business events: **when** a component is closed, what was expanded inside it is remembered.
  **When** a window is split off, it copies what's expanded. **When** the system closes, it's
  forgotten.

**View build units and code in a component** (2, 3)
- Relationships: a component holds build units; a build unit holds namespaces or folders, files,
  types and members, each expanded *inside* the one that holds it.
- Business policies: a build unit's code is shown **only if** it was generated. The grouping follows
  the map window's choice. Method flows are never shown in place.

**See it among its neighbors** (4)
- Relationships: links join the component's build units and code *to* those of its neighbors. Each
  line is drawn *between* the deepest shown boxes holding its two ends.
- Business policies: a line's pattern is the first one in its roll-up chain that can join the two
  shown boxes. **If** one end is a closed component, that's "references code in".
- Business events: **when** a box is expanded or closed, the lines move to their new ends.

**Act on what's inside** (7)
- Relationships: an architect moves a build unit *from* one component *to* another, adds one *to* an
  expanded component, or links two.
- Business policies: a build unit always belongs to exactly one component. The rules for moving,
  adding and linking are today's. Changes need the edit lock.

**Review a plan on the System level** (8)
- Relationships: a reviewer sees a plan's changes *to* build units and code inside their components,
  and comments *on* them.
- Business policies: colors, Show Only Diffs, Show Removed and comments follow today's rules.

**Read it from the command-line app** (9)
- Relationships: an agent asks *for* the System level with some components expanded.
- Business policies: the answer follows the same rules as the desktop app's map.

## Domain changes

No concept is added, renamed or retired. The changes below assume the suggested answers. Parts that
depend on an open question say so.

### Redefines

- **Component**: `map/component.md`. It's no longer seen inside only by going to its own level. From
  breakdown 1, 2 and 6.
  - **Concept doc**:
    - Description: after the sentence on drilling down, add "Or they expand its box on the System
      level, which shows its build units inside it, with the other components still around it."
    - Rules: add "On the System level, a component that holds a build unit can be expanded in place;
      several can be at once. What's expanded is kept per map window and never saved."
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: change "drilled into to see its build units" to "drilled into, or expanded in
    place, to see its build units".
  - **`ontology.ttl`**: make the same change to `:Component`'s `rdfs:comment`.

- **Build Unit**: `map/build-unit.md`. It's shown on the System level too. From breakdown 2, 3 and 7.
  - **Concept doc**:
    - Description: change "It's shown as a box on its component's level" to "It's shown as a box on
      its component's level, and inside its component's box on the System level when that's
      expanded".
    - Rules: add "Expanded inside its component on the System level, it shows all of its contents,
      not only the nodes linked with something else." Change the rule on dropping a dragged box to
      add "On the System level, dropping it on another component moves it there; dropping it outside
      every component leaves it in its own." *([Q5](#q5))*
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

- **System**: `map/system.md`. Its level can now show what's read from code. From breakdown 2 and 3.
  - **Concept doc**:
    - Description: change "Nothing at the System level comes from the code" to "None of the
      components on the System level come from the code, though expanding one can show code inside
      it".
    - Rules: no change.
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

- **Integration**: `integration/integration.md`. Links between build units are drawn on the System
  level too. From breakdown 4.2 and 7.
  - **Concept doc**:
    - Description: change "between two build units on a component's level" to "between two build
      units on a component's level, or inside expanded components on the System level".
      *([Q5](#q5))*
    - Rules: change "a hand-made one is drawn on a component's level between the build units shown
      there" to include the System level. Add "On the System level, a hand-made link whose ends are
      in two components counts in the 'references code in' line between them while either end is
      hidden in a closed component." *([Q4](#q4))*
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

- **Integration Pattern**: `integration/integration-pattern.md`. On the System level, "references code
  in" isn't only between two components any more. From breakdown 4.2.1.
  - **Concept doc**:
    - Description: change "between components" to "between components, or between a closed component
      and a build unit or code item inside an expanded one".
    - Rules: no change.
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

- **Folded Box**: `map/code/folded-box.md`. It can be drawn on the System level. From breakdown 4.6.
  Changes with the answer to [Q7](#q7), and is dropped if that's (c).
  - **Concept doc**:
    - Description: change "on a code level or a component's level of the map" to "on a code level, a
      component's level or the System level of the map".
    - Rules: add the System level to the rule on which levels it's drawn on. Change "A package group
      never is" to "A package group or a component never is".
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: change "drawn on a code level" to "drawn on a code level, a component's level or
    the System level".
  - **`ontology.ttl`**: add the System level to `:FoldedBox`'s `rdfs:comment`.

- **External Package** and **Package Group**: `map/external-package.md` and `map/package-group.md`.
  They can be seen on the System level. From breakdown 3.5. Dropped if [Q6](#q6) is answered (b).
  - **Concept doc**:
    - Description: for External Package, change "shown in gray on a build unit's map" to "shown in
      gray on a build unit's map, and on the System level when a build unit using it is in an
      expanded component". For Package Group, change "on every code level where one of its packages is
      shown" to "on every level where one of its packages is shown".
    - Rules: for Package Group, change "It's shown on a code level only if one of its packages is
      shown there" to "It's shown on a level only if one of its packages is shown there".
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

## Non-functional requirements

The request states none. One applies from the product's existing rules:

- **Works while the system is read only.** Expanding a component only changes what's on screen, so it
  works while another app holds the edit lock, as expanding any other box does.

## Open questions

Each has a suggested answer, to make it quick to agree or disagree.

<a id="q1"></a>
**Q1.** (Breakdown 1.1) On which levels should a component be expandable this way? On other levels, a
neighboring component's box already shows, already expanded, but with only the build units linked to
what's being viewed.
- (a) The System level only. Other levels stay as they are. *(suggested)*
- (b) Everywhere a component's box shows, with a way to see all of its build units, not only the
  linked ones.

<a id="q2"></a>
**Q2.** (Breakdown 4.1) What are the "neighbors", and what happens to them when a component is
expanded?
- (a) Every other component on the System level. They all stay, linked or not. *(suggested, since
  Hide Everything Else and Show Connected Nodes can narrow it down)*
- (b) Only the components linked to the expanded one. The rest are hidden or faded while it's
  expanded.

<a id="q3"></a>
**Q3.** (Breakdown 2.1) How much shows when a component is first expanded?
- (a) Every build unit in it, each closed. The architect expands further, one box at a time.
  *(suggested, as other boxes do)*
- (b) Every build unit, with its top namespaces or folders already showing.

<a id="q4"></a>
**Q4.** (Breakdown 4.2.4) A hand-made "package reference" can join build units in two different
components with no code link behind it. Today the System level ignores it: only links found in the
code make a line between two components. What should happen now?
- (a) It counts in the line between the components, whether they're expanded or closed. This adds
  lines to today's System level, but a line never vanishes when a box is closed. *(suggested)*
- (b) It shows only while both build units are on the map, and is left out when either component is
  closed.

<a id="q5"></a>
**Q5.** (Breakdown 7.1) What can the architect do with build units and code shown inside an expanded
component?
- (a) Everything they can do on the component's own level: edit, rename, generate, link, move, add and
  remove, and plan changes to the code. *(suggested)*
- (b) Only look: expand, open, hide, comment and Open in Editor. Changes are made on the component's
  own level.

<a id="q6"></a>
**Q6.** (Breakdown 3.5) The System level never shows external packages today. Should they appear when
components are expanded?
- (a) Yes, the ones used by build units in expanded components, while Show External Packages is on.
  *(suggested)*
- (b) No, never on the System level, to keep the focus on the system's own components.

<a id="q7"></a>
**Q7.** (Breakdown 4.6) When an expanded box shows only one box, which is expanded too, the map folds
them into one box to save space. Should that happen on the System level?
- (a) Yes for build units and code, but a component's own box never folds, so the components stay easy
  to compare. *(suggested)*
- (b) Yes, components included.
- (c) No folding on the System level.

<a id="q8"></a>
**Q8.** (Breakdown 8.1) While a plan is open, should Expand Diffs work on the System level?
- (a) Yes. It expands every changed component, and the changes inside it down to members. Components
  also get Expand Diffs From Here and Hide Everything Else in their menu. *(suggested)*
- (b) Expand Diffs only, with no new items in a component's menu.
- (c) No, it stays greyed out there.

<a id="q9"></a>
**Q9.** (Breakdown 9) Should an agent using the command-line app be able to ask for the System level
with components expanded?
- (a) Yes, the same way it asks for other boxes to be shown expanded. *(suggested)*
- (b) No, desktop app only.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and
  nothing else is.
- [ ] C4 every open question has an answer. Q1 to Q9 are unanswered; run `/mich-clarify-request`.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** System, Integration Pattern, External Package and Package Group were added
to **Domain changes**, because their docs describe the System level, or where packages show, in ways
this request would make untrue. Method Flow, Code Editor and Edit Lock were added to the domain
model.
