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
      The System level only. Other levels keep showing a neighboring component as they do today,
      with only the build units linked to what's being viewed. *([Q1](#q1))* **(C)**
   2. **What happens to opening a component?**
      Nothing changes. Double-click and Open still go to the component's own level. **(A)**
   3. **Can several components be expanded at once?**
      Yes, as with other boxes. That's how the insides of two neighbors can be compared. **(C)**
   4. **What if the component has no build units?**
      It can't be expanded and has no toggle, like any box with nothing inside. Its menu still
      offers Add build unit (7.3). **(C)**

2. **How will the architect view the build units inside it?**
   They're shown as boxes inside the component's box, which grows to fit them. **(C)**
   1. **Which build units are shown, and are they expanded?**
      Every build unit of the component, each closed at first. The architect expands further, one box
      at a time. *([Q3](#q3))* **(C)**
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
      Yes, while Show External Packages is on: the ones used by build units in expanded components.
      They're gray and sit outside every component. Package groups and Show Platform Libraries work
      as on other levels. With every component closed, no package in use is shown. *([Q6](#q6))*
      **(C)**
      1. **Which components get a line to a shown package?**
         Every one whose code uses it, expanded or closed, so a package never looks like only the
         expanded component uses it. A closed component's line is named "references code in", with a
         count. *([Q10](#q10))* **(C)**

4. **How will the architect see it in the context of its neighbors?**
   The other components stay on the System level while the component is expanded, and the lines show
   how its insides connect to them. **(C)**
   1. **Which neighbors stay?**
      Every other component, linked or not. *([Q2](#q2))* **(C)**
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
         They always count. With both build units shown, the link has its own line, as on a
         component's level. With either one hidden in a closed component, it counts in the
         "references code in" line, and Show Breakdown lists it. This adds lines to today's System
         level, even with every component closed. *([Q4](#q4))* **(B)**
         1. **Can such a link be removed from the line between two components?**
            No. That line may stand for many links. The architect expands both components and removes
            the link's own line. **(A)**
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
      Yes for build units, code and packages, as on other levels. A component's own box never folds,
      so components stay easy to compare. *([Q7](#q7))* **(B)**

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
      Everything a build unit or code box offers on a component's level: edit, rename, set the code
      path, generate, link, move, remove, and plan changes to the code. *([Q5](#q5))* **(C)**
   2. **How will build units be moved between components there?**
      By dragging a build unit onto another component, expanded or closed, with the same checks and
      blue outline as today, or with Move to Component…. Dropped on empty space outside every
      component, it stays in its component: a build unit always belongs to one. **(B)**
   3. **How will a build unit be added there?**
      By right-clicking empty space inside an expanded component, or the component's own box, and
      picking Add build unit. From the component's box it works on an empty, closed or expanded one,
      and expands it so the new build unit shows. Right-clicking empty space outside every component
      still offers Add component. *([Q11](#q11))* **(C)**
   4. **How will build units be linked there?**
      By dragging or clicking from a build unit's link icons to another shown build unit, in the same
      or another expanded component. Let go on empty space inside an expanded component, it adds a
      build unit there first, as today. A closed component, or empty space outside every component,
      can't take a link. **(B)**
   5. **How will Find treat what's shown inside?**
      As today: picking a result goes to that item's own level. **(A)**

8. **How will an expanded component look while a plan is open?**
   As other boxes do: each box and line has its plan color, an expanded component keeps its color in
   its header, and removed build units and code show in red unless Show Removed is off. Show Only
   Diffs hides unchanged boxes inside it too. **(B)**
   1. **Will Expand Diffs work on the System level?**
      Yes. It expands every shown component the plan changes, and the changes inside it down to
      members, by today's rules: hidden boxes stay hidden, nothing is closed, and the map then fits
      the whole level. It's greyed out there today because nothing on that level could be expanded.
      *([Q8](#q8))* **(B)**
      1. **What will a component's menu offer?**
         On the System level, Expand Diffs From Here (only while a plan is open) and Hide Everything
         Else (always), for one component or a mixed selection. Both follow today's rules, with the
         component's build units and their code counting as inside it. **(B)**
   2. **Can a reviewer comment on what's shown inside?**
      Yes, on any box or line there, as on other levels. **(B)**

### Command-line app

9. **How will an agent see a component expanded among its neighbors?**
   By asking for the System level with some components shown expanded, the same way it asks for other
   boxes today. It gets the same boxes and lines the desktop app shows, including lines for hand-made
   links between components. *([Q9](#q9))* **(B)**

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
  types and members, each expanded *inside* the one that holds it. Build units use external packages,
  shown *beside* the components.
- Business policies: a package is shown **only if** a build unit in an expanded component uses it and
  the map window shows external packages. Then **every** component using it has a line to it. A build
  unit's code is shown **only if** it was generated. The grouping follows
  the map window's choice. Method flows are never shown in place.

**See it among its neighbors** (4)
- Relationships: links join the component's build units and code *to* those of its neighbors. Each
  line is drawn *between* the deepest shown boxes holding its two ends.
- Business policies: a line's pattern is the first one in its roll-up chain that can join the two
  shown boxes. **If** one end is a closed component, that's "references code in". Hand-made links
  count as well as links found in the code. A component never folds.
- Business events: **when** a box is expanded or closed, the lines move to their new ends.

**Act on what's inside** (7)
- Relationships: an architect moves a build unit *from* one component *to* another, adds one *to* a
  component, or links two.
- Business policies: a build unit always belongs to exactly one component. A link can only end at a
  shown build unit, **not** at a closed component. The rules for moving,
  adding and linking are today's. Changes need the edit lock.
- Business events: **when** a build unit is added from a component's menu, the component expands.

**Review a plan on the System level** (8)
- Relationships: a reviewer sees a plan's changes *to* build units and code inside their components,
  and comments *on* them.
- Business policies: colors, Show Only Diffs, Show Removed, Expand Diffs, Expand Diffs From Here, Hide
  Everything Else and comments follow today's rules, with components as boxes that can be expanded.
- Business events: **when** Expand Diffs is used, the changed components expand once, and **then** the
  map fits the whole level.

**Read it from the command-line app** (9)
- Relationships: an agent asks *for* the System level with some components expanded.
- Business policies: the answer follows the same rules as the desktop app's map.

## Domain changes

No concept is added, renamed or retired.

### Redefines

- **Component**: `map/component.md`. It's no longer seen inside only by going to its own level. From
  breakdown 1, 2, 4.6, 6 and 7.
  - **Concept doc**:
    - Description: after the sentence on drilling down, add "Or they expand its box on the System
      level, which shows its build units inside it, with the other components still around it."
    - Rules: add "On the System level, a component that holds a build unit can be expanded in place;
      several can be at once. What's expanded is kept per map window and never saved." Add "A build
      unit can be added to it from its box's menu on the System level, which then expands it."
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
      every component leaves it in its own."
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
    - Rules: change "a hand-made one is drawn on a component's level between the build units shown
      there" to include the System level. Add "On the System level, a hand-made link whose ends are
      in two components counts in the 'references code in' line between them while either end is
      hidden in a closed component."
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

- **Integration Pattern**: `integration/integration-pattern.md`. On the System level, "references code
  in" isn't only between two components any more. From breakdown 3.5.1 and 4.2.
  - **Concept doc**:
    - Description: change "between components" to "between components, or between a closed component
      and a build unit or code item inside an expanded one, or an external package or package group
      shown on the System level".
    - Rules: no change.
    - Related: no change.
  - **Related concept docs**: none.
  - **`README.md`**: no change.
  - **`ontology.ttl`**: no change.

- **Folded Box**: `map/code/folded-box.md`. It can be drawn on the System level. From breakdown 4.6.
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
  They can be seen on the System level. From breakdown 3.5.
  - **Concept doc**:
    - Description: for External Package, change "shown in gray on a build unit's map" to "shown in
      gray on a build unit's map, and on the System level when a build unit using it is in an
      expanded component". For Package Group, change "on every code level where one of its packages is
      shown" to "on every level where one of its packages is shown".
    - Rules: for External Package, add "On the System level, every component whose code uses a shown
      package has a line to it, 'references code in' from a closed one." For Package Group, change
      "It's shown on a code level only if one of its packages is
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

Every question is answered.

<a id="q1"></a>
**Q1.** (Breakdown 1.1) On which levels should a component be expandable this way? On other levels, a
neighboring component's box already shows, already expanded, but with only the build units linked to
what's being viewed.
- (a) The System level only. Other levels stay as they are. *(suggested)*
- (b) Everywhere a component's box shows, with a way to see all of its build units, not only the
  linked ones.

> **Answer:** (a) The System level only.

<a id="q2"></a>
**Q2.** (Breakdown 4.1) What are the "neighbors", and what happens to them when a component is
expanded?
- (a) Every other component on the System level. They all stay, linked or not. *(suggested, since
  Hide Everything Else and Show Connected Nodes can narrow it down)*
- (b) Only the components linked to the expanded one. The rest are hidden or faded while it's
  expanded.

> **Answer:** (a) Every other component stays, linked or not.

<a id="q3"></a>
**Q3.** (Breakdown 2.1) How much shows when a component is first expanded?
- (a) Every build unit in it, each closed. The architect expands further, one box at a time.
  *(suggested, as other boxes do)*
- (b) Every build unit, with its top namespaces or folders already showing.

> **Answer:** (a) Every build unit in it, each closed.

<a id="q4"></a>
**Q4.** (Breakdown 4.2.4) A hand-made "package reference" can join build units in two different
components with no code link behind it. Today the System level ignores it: only links found in the
code make a line between two components. What should happen now?
- (a) It counts in the line between the components, whether they're expanded or closed. This adds
  lines to today's System level, but a line never vanishes when a box is closed. *(suggested)*
- (b) It shows only while both build units are on the map, and is left out when either component is
  closed.

> **Answer:** (a) It always counts, whether the components are expanded or closed.

<a id="q5"></a>
**Q5.** (Breakdown 7.1) What can the architect do with build units and code shown inside an expanded
component?
- (a) Everything they can do on the component's own level: edit, rename, generate, link, move, add and
  remove, and plan changes to the code. *(suggested)*
- (b) Only look: expand, open, hide, comment and Open in Editor. Changes are made on the component's
  own level.

> **Answer:** (a) Everything they can do on the component's own level.

<a id="q6"></a>
**Q6.** (Breakdown 3.5) The System level never shows external packages today. Should they appear when
components are expanded?
- (a) Yes, the ones used by build units in expanded components, while Show External Packages is on.
  *(suggested)*
- (b) No, never on the System level, to keep the focus on the system's own components.

> **Answer:** (a) Yes, while Show External Packages is on.

<a id="q7"></a>
**Q7.** (Breakdown 4.6) When an expanded box shows only one box, which is expanded too, the map folds
them into one box to save space. Should that happen on the System level?
- (a) Yes for build units and code, but a component's own box never folds, so the components stay easy
  to compare. *(suggested)*
- (b) Yes, components included.
- (c) No folding on the System level.

> **Answer:** (a) Yes for build units and code, but a component's own box never folds.

<a id="q8"></a>
**Q8.** (Breakdown 8.1) While a plan is open, should Expand Diffs work on the System level?
- (a) Yes. It expands every changed component, and the changes inside it down to members. Components
  also get Expand Diffs From Here and Hide Everything Else in their menu. *(suggested)*
- (b) Expand Diffs only, with no new items in a component's menu.
- (c) No, it stays greyed out there.

> **Answer:** (a) Yes, and components get Expand Diffs From Here and Hide Everything Else in their menu.

<a id="q9"></a>
**Q9.** (Breakdown 9) Should an agent using the command-line app be able to ask for the System level
with components expanded?
- (a) Yes, the same way it asks for other boxes to be shown expanded. *(suggested)*
- (b) No, desktop app only.

> **Answer:** (a) Yes, the same way it asks for other boxes to be shown expanded.

<a id="q10"></a>
**Q10.** (Breakdown 3.5.1, from [Q6](#q6)) Component A is expanded and uses a package, so the package is
on the System level. Component B is closed, and its code uses it too. Is a line drawn from B to it?
- (a) Yes. A shown package gets lines from every component using it. *(suggested)*
- (b) No, only from build units and code in expanded components.

> **Answer:** (a) Yes, from every component using it.

<a id="q11"></a>
**Q11.** (Breakdown 7.3, from [Q5](#q5)) A component with no build units can't be expanded, and a closed
one has no inside to right-click. Does a component's own menu on the System level also offer Add build
unit?
- (a) Yes, on an empty, closed or expanded one, and it expands the component. *(suggested)*
- (b) No. The first build unit is added on the component's own level.

> **Answer:** (a) Yes, and it expands the component so the new build unit shows.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and
  nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** System, Integration Pattern, External Package and Package Group were added
to **Domain changes**, because their docs describe the System level, or where packages show, in ways
this request would make untrue. Method Flow, Code Editor and Edit Lock were added to the domain
model. After Q1 to Q9 were answered, Q10 and Q11 were added and answered, linking on the System level
(7.4) was added to the breakdown, and "references code in" lines to packages were added to **Domain
changes**.
