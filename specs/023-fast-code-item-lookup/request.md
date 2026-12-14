# Request: Fast code item lookup by key

**Source:** reported directly. It follows up on the "left for later" note in
`specs/bugs/001-map-freezes-on-actions/tasks.md` (T031).

## Refactor goal

`SoftwareSystem.CodeNodeOf(owner, key)` finds a code node with two scans that check one item at a time:

1. It finds the owner. For a build unit, it goes through every component's build units. For a
   package, it goes through every external package (`CodeNodesOf`).
2. It goes through the owner's whole `Nodes` list until the key matches (`BuildUnitCode.Nodes`,
   `ExternalPackage.Nodes`).

It's called for every step up the tree while `PlannedSystem.WholeStatusOf` walks a link's parents
(`PlanItemRef.CodeParentOf` calls it twice per step). That makes working out plan statuses for every
link on MiRead (33,685 links) cost about 1 s on the first map after a change.

The goal: make both scans direct lookups (by owner id, and by code key within the owner), so this
lookup no longer depends on how many build units, packages or code items there are. Every other
caller of `CodeNodeOf` / `CodeNodesOf` gets the speed-up too. The new structure is for
`/mich-architect` to design. Caching the "removed or added?" answer per parent is **not** part of
this request.

## Behavior changes

| Change | Action it affects | Decision |
|---|---|---|
| Things that look up a code item by its key get faster: the first map after a change, plan status tags on boxes and links, the plan change list, moving code, method flows. Nothing users see, the results, or the messages change. | 1, 2, 3, 4, 5, 6 (timing only) | Approved |

## Behavior to preserve

1. **How will the map show plan status tags on code boxes and links?**
   The map tags each box and link as new, removed, renamed, moved, changed or unchanged under the
   open plan. A link counts as new or removed when it, or anything it sits inside (its source code
   item, that item's type, file, folder, build unit, component), is new or removed. **A**
   1.1. **How will the map know what a code item sits inside?** Each code item sits inside a parent
   code item, chosen by the system's code grouping (folders or namespaces). At the top it sits
   inside its build unit or package. **A**
2. **How will the plan's list of changes name and label code items?**
   Each change shows the code item's name and kind (type, member, …). When the item is no longer
   found, it shows its key instead of a name, and an empty kind. **A**
3. **How will a plan's changes be kept or dropped when the plan is opened against the actual code?**
   A planned change to a code item counts as built when the code now has that item, or one named
   like it. **A**
4. **How will a user move a code item to another parent?**
   Moving checks that the item and the new parent exist. When an item isn't there, the user sees
   "There's no code item with the key "<key>"." **A**
5. **How will a user see a member's method flow?**
   Selecting a member shows its flow. When there's no such member, or it has no flow, nothing is
   shown. **A**
6. **How will a user start a link from a code item, or add a planned link or comment on one?**
   Each checks that the code item exists. When it doesn't, the user sees "There's no code item with
   the key "<key>"." **A**
7. **How will the system treat code items with the same key?**
   A code item's key is unique within its build unit or package. If a saved system ever holds two
   with the same key, the first one keeps being the one found, as today. **A**
8. **How will a system's code change, for example by generating it again or applying a plan?**
   Generating code, editing it under a plan, renaming a package or moving code gives the build unit
   or package new contents. Every lookup after that finds the new contents, never stale ones. **A**

## Domain model

| Concept | Status | Notes |
|---|---|---|
| Code item (type, member, code file, code folder, namespace) | documented (`map/code/`) | Found by its key within its owner. Has a parent code item by the code grouping. |
| Build Unit | documented (`map/build-unit.md`) | Owns code items. Found by its id within its component. |
| External Package | documented (`map/external-package.md`) | Owns code items. Found by its key. |
| Component | documented (`map/component.md`) | Holds build units. |
| Integration (link) | documented (`integration/integration.md`) | Sits inside its source. |
| Plan, Plan Change | documented (`planning/`) | Gives each item and link a status. |
| Method Flow | documented (`map/code/flow/method-flow.md`) | Belongs to a member. |
| Actual State | documented (`map/actual-state.md`) | A planned change the code now matches counts as built. |

- **Relationships:** a code item belongs to one build unit or package. A link sits inside its
  source. A plan change gives a status to an item and to everything inside it.
- **Business policies:**
  - A link or item is new or removed if anything it sits inside is (1).
  - A missing code item is refused with the "no code item" message (4, 6).
  - The first code item with a key wins (7).
- **Business events:** when code is generated, edited under a plan or moved, later lookups see the
  new contents (8).

## Domain changes

None.

## Non-functional requirements

- The existing time targets from bug 001 stay met: call targets within 0.5 s, and the component map
  and plan-change redraw within 1 s, in a Release build on MiRead.
- Working out plan statuses for every link in MiRead gets clearly faster than today's ~1 s. The
  first component map after a change is timed on MiRead before and after, and both numbers are
  reported.
- Memory use grows only by the lookups themselves, with no copy of the code items.

## Open questions

None.

- *Answered:* should finding the build unit or package by its id also become direct, or only the
  code item lookup? **Both** (user, 2026-12-14). See the Refactor goal.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing outside the Refactor goal cites or refers to code or parts of the codebase.
- [x] C6 every behavior change the refactor goal causes is in **Behavior changes**, approved or rejected by the user, and every answer marked B or C comes from an approved one.
- [x] C7 every domain change comes from an approved behavior change.

Fixed while checking: none. The speed-up affects timing only, so no answer needed a B mark.
