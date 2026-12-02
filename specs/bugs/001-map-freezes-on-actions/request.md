# Request: Map actions respond without freezing, and show a loading bar while they work

**Source:** reported directly (bug 001)

> When I am viewing a plan in the desktop app, looking in the scope of a class, I click to make a
> method call another method. When I click the source point on the first method, the app freezes
> for a long time. This wait time is unacceptable.
>
> Also, whenever I click to perform an action like adding or removing or when I click to scope
> into or expand a node, the app freezes for a while. This particular freeze is acceptable but
> let's see if we can reduce that wait time. Also, add a loading state during these actions
> processing. For the loading states, use a thin loading bar across the top of the canvas.

The request: a planner working in the desktop app on a real-sized system (such as the MiRead
sample, with about 14,600 code items and 33,700 links) follows the steps in `symptoms.md` and gets
the expected behavior:

- starting a call from a method shows its targets within half a second;
- other map actions finish within 1 second;
- while any action is still being worked on, a thin loading bar across the top of the map shows the
  app is busy.

**Terms used below**

- **Map action**: anything the planner does on the map that makes the app work: adding or
  removing an item, scoping into a box, expanding a box, and starting a link (a call) from a source
  point.
- **Level**: one view of the map: the world, the system, one component, or one code scope (a build
  unit, folder, namespace, file or type). The planner moves between levels by scoping in and out.
- **Starting a call**: clicking the "reference" source point on a type or member, the first step of
  drawing a "calls" link to another type or member.
- **Loading bar**: a thin bar across the top of the map, shown while a map action is being worked
  on.

**Absolute terms:** "whenever" ("whenever I click to perform an action") was clarified with the
reporter when the bug was recorded. It means every add, remove, scope-in and expand, everywhere,
without exception.

## Breakdown

1. **How will a planner start a call from one method to another while a plan is open?** — *B*
   The planner clicks the "reference" source point on the first method. The app works out, for
   every other type and member, whether the call could go there, and shows that while the planner
   picks the target.
   - **Today:** on MiRead this takes about 45 seconds. The window doesn't respond and shows
     nothing in the meantime.
   - **Must change:** the targets are ready within half a second of the click (OQ1), and the
     planner can go on to pick one.
   1. **How will the app decide which items the new call can go to?** — *A*
      The same as today: every type and member of the system's build units and packages, except
      the starting item itself. Each one is allowed through the "calls" pattern, or refused with a
      reason: no pattern fits, or the same call is already there. This rule stays as it is; only
      how long it takes changes.
   2. **How will the planner know the app is still working out the targets?** — *C*
      The loading bar shows from the click until the targets are ready (breakdown 3).

2. **How will other map actions (add, remove, scope into, expand) finish?** — *B*
   - **Today:** after a change (an add, a remove or another plan edit), the app updates every level
     the planner has opened during the session. That includes levels not on screen, and levels
     already closed. A component's level works out its whole overview again each time, even when
     nothing in it changed. On MiRead each change takes about 2–2.5 seconds, and it grows the more
     levels have been opened. Scoping into a large component, or expanding a box in one, takes
     about 2 seconds. Scoping into smaller scopes takes well under a second.
   - **Must change:** each of these actions finishes within 1 second (OQ1). The window keeps
     drawing while they run.
   1. **How will levels that aren't on screen show a change?** — *A*
      When the planner goes back to a level, it shows the system as it is then, with every change
      made since. This must stay true, however the update is timed.
   2. **How will the planner know an action is still being worked on?** — *C*
      The loading bar shows while the action runs (breakdown 3).

3. **How will the planner see that the app is busy during a map action?** — *C*
   A thin loading bar across the top of the map shows while any map action is being worked on, and
   goes away when the action is done. The map already shows a busy state while code is being
   generated or refreshed (*A*); that one stays as it is.
   1. **What can the planner do while the loading bar shows?** — *C*
      They can still pan and zoom the map. Other map actions wait until the current one is done
      (OQ2).
   2. **When should the loading bar appear for an action that finishes quickly?** — *C*
      Only once the action has run longer than a quarter of a second. An action that finishes
      sooner shows no bar, so quick actions don't flicker (OQ3).

## Domain model

### Concepts

| Concept | Status | Notes |
|---|---|---|
| Plan | documented ([planning/plan.md](../../../docs/domain/planning/plan.md)) | The map is being viewed and changed under an open plan. |
| Plan Change | documented ([planning/plan-change.md](../../../docs/domain/planning/plan-change.md)) | Each add, remove or edit under a plan is one; every level must show it. |
| Member | documented ([map/code/member.md](../../../docs/domain/map/code/member.md)) | The method a call starts from, and a possible target. |
| Type | documented ([map/code/type.md](../../../docs/domain/map/code/type.md)) | The class the planner has scoped into; also a possible target. |
| Integration | documented ([integration/integration.md](../../../docs/domain/integration/integration.md)) | The "calls" link being drawn, and the links already there that a new call is checked against. |
| Integration Pattern | documented ([integration/integration-pattern.md](../../../docs/domain/integration/integration-pattern.md)) | "calls", which decides which targets a call can go to. |
| Source Integration Point | documented ([integration/source-integration-point.md](../../../docs/domain/integration/source-integration-point.md)) | "reference", the point clicked to start a call. |
| Component | documented ([map/component.md](../../../docs/domain/map/component.md)) | A component's level is the slowest level to update. |
| Build Unit | documented ([map/build-unit.md](../../../docs/domain/map/build-unit.md)) | Holds the code items; its code and its links are what the app works through. |
| External Package | documented ([map/external-package.md](../../../docs/domain/map/external-package.md)) | Its types and members are also possible call targets. |
| Map level | used by the map docs, not its own concept doc | The world, system, component and code views the planner moves between. |
| Map action | not a domain concept | The request's word for what a planner does on the map; it names a behavior, not something the system keeps. |
| Loading bar | not a domain concept | A sign on screen; nothing in the system's records changes. |

### Behavior

- **Starting a call** (breakdown 1)
  - **Relationships:** a planner starts a call *from* a member's source point; the app checks it
    *against* every other type and member and *against* the links already there.
  - **Business policies:**
    - a target is allowed **only if** the "calls" pattern fits it;
    - a target is refused **if** the same call is already there;
    - the starting item is never a target.
  - **Business events:** **when** the planner clicks the source point, the app works out the
    targets. **Once** they're ready (within half a second), the planner can pick one.
- **Changing the plan** (breakdown 2)
  - **Relationships:** a plan change *updates* the levels the planner has opened.
  - **Business policies:** a level the planner goes back to shows every change made since.
  - **Business events:** **after** each change, the shown level reflects it.
- **Showing the app is busy** (breakdown 3)
  - **Business events:** **when** a map action has run for a quarter of a second, the loading bar
    shows. **Once** it's done, the bar goes away.
  - **Business policies:**
    - while a map action runs, the planner can pan and zoom, and other map actions wait until it's
      done;
    - an action that finishes within a quarter of a second shows no bar;
    - while code is generated or refreshed, the existing busy state shows instead.

## Domain changes

None. The request changes how fast map actions run and adds a busy sign on screen. It doesn't
change what any concept means, how concepts relate, or which calls are allowed.

## Non-functional requirements

- **Starting a call feels immediate** (explicit: "this wait time is unacceptable"): on a system the
  size of MiRead (about 14,600 code items, 33,700 links) with a plan open, the targets are ready
  within **0.5 seconds** of clicking the source point, in a release build of the app (OQ1).
- **Other map actions take less time** (explicit: "let's see if we can reduce that wait time"):
  adding, removing, scoping in and expanding on a system the size of MiRead each finish within
  **1 second** in a release build of the app, down from today's 1–3 seconds (OQ1).
- **The app never looks hung** (explicit: "add a loading state"): while any map action is being
  worked on, the window keeps drawing, the planner can still pan and zoom (OQ2), and the loading
  bar shows once the action has run longer than **a quarter of a second** (OQ3).
- **Size isn't a cliff** (implied by the request's real-sized sample): the waits mustn't grow
  sharply as a system gains code items and links, or as the planner opens more levels in one
  session.
- **Behavior stays the same** (implied: this is a fix): which targets a call may go to, what each
  level shows, and the plan changes made are exactly as today. Only how long they take, and the
  loading bar, change.

## Open questions

- **OQ1** (breakdown 1, 2): How fast should these actions be on a system the size of MiRead?
  Suggested: starting a call shows its targets within 1 second; add, remove, scope in and expand
  finish within 1 second.
  - **Answer:** starting a call: 0.5 seconds. Everything else: 1 second. Both times are for a
    release build of the app.
- **OQ2** (breakdown 3.1): While the loading bar shows, what can the planner do? Suggested: they
  can still pan and zoom the map, but other map actions wait until the current one is done.
  - **Answer:** as suggested. Pan and zoom only; other map actions wait until the current one is
    done.
- **OQ3** (breakdown 3.2): Should the loading bar show for every action, even ones that finish
  almost at once, or only once an action has taken a moment? Suggested: show it only once an
  action has taken longer than a quarter of a second, so quick actions don't flicker.
  - **Answer:** as suggested. Show it only after a quarter of a second.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:** C2: added External Package, since its types and members are also call
targets (breakdown 1.1). C5: the reporter's notes about async/await and parallel work were left
out of the quoted request. They're technical, and they stay as leads in `root-cause.md`.
