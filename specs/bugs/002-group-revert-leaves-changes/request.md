# Request: a package taken out of a group has nothing more to do with that group

**Source:** reported directly (bug 002, `symptoms.md` and `root-cause.md` in this folder)

An architect with a plan open takes a package out of a package group (and may also change the
group's ID, name or description), then reverts the group's change. Once a package is out of a
group, nothing done to that group may affect it, unless the package is moved back into the group on
purpose. Today the plan's change list lists the package under the group it left and marks that
group "modified", which suggests that reverting the group would take the package back, and a group
that only lost a package offers a revert that then fails.

**Feedback (2026-12-03):** "once it moves out of A, nothing done to A may effect that package. The
package no longer has anything to do with group A unless the package itself get moved into A
purposefuly." This replaces the first version of this request, which had reverting the group take
the package back.

## Breakdown

1. **How will a planner take back a package group's change?** With Revert Change on the group, from
   the change list, the group box's menu, or the command-line app's `revert`, like any other box. It
   takes back the group's own change and the changes of the packages in the group now, after asking
   with a count (the rule from request 012, OQ17). **A**
   1. **Which changes are "under" a package group?** Its own change (new ID, name or description)
      and each package the plan puts into it. A package the plan takes out of it is **not** under
      it. **B** (today the change list puts a package taken out under the group it left)
   2. **What happens to a package taken out of the group when the group is reverted?** Nothing. Its
      change stays in the plan, and it stays out of the group. **A** (revert already leaves it
      alone; it's the change list and status that wrongly tie it to the group)
   3. **What happens when the only change near a group is a package taken out of it?** The group
      has no change: it isn't "modified" and isn't listed in the change list, so there's no revert
      to offer. The package's change is listed on its own. **B** (today the group shows "modified",
      lists the package, and its revert fails with "The plan doesn't change this item or anything
      inside it.")
2. **How will a planner see a package taken out of a group?** In the plan's change list, listed where
   the package is now: inside the group it joined, or on its own at the system level when it's in no
   group. It's taken back with Revert Change on the package itself. **B** (today it's listed under
   the group it left, and only while that group keeps its actual ID)
   1. **Does the group it left show as changed?** No. A group is "modified" only by its own change or
      by a package the plan puts into it. **B** (today the group it left shows "modified")
3. **How will reverting a group's ID change leave its packages?** Each package the plan put into the
   group is taken back out by the same revert, and no package's change is left naming the group's
   new ID. **A**

## Domain model

| Concept | Status |
|---|---|
| Package Group | documented |
| External Package | documented |
| Plan | documented |
| Plan Change | documented |
| Actual State | documented |

**Revert a package group's change** (1)
- Relationships: an architect reverts a Plan Change on a Package Group in the open Plan; that also
  takes back the Plan Changes that put External Packages into it.
- Policies: a package the plan takes out of a group **no longer belongs to it**; nothing done to that
  group affects the package **unless** the package is moved back into it on purpose.
- Events: **when** the revert is done, the group is as in the Actual State except for packages taken
  out of it, which keep their own changes.

**See a package taken out of a group** (2)
- Relationships: the Plan's change list shows a package's Plan Change where the package is now.
- Policies: a group is "modified" **only if** the plan changes its details or puts a package into it.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Redefines | Package Group | 1.1, 2.1 | `map/package-group.md` Rules: the plan sentence becomes "While a plan is open, a group the plan adds, changes or removes keeps its gray fill and takes a green, yellow or red border; a group the plan puts a package into is modified. A package the plan takes out of a group no longer belongs to it: the group isn't changed by that, and reverting the group leaves the package alone." No change to Related, `README.md` or `ontology.ttl`. |
| Redefines | Plan Change | 1.1, 2.1 | `planning/plan-change.md` Rules: "A package group whose packages change in a plan is modified." becomes "A package group the plan puts a package into is modified. A package the plan takes out of a group is listed where it is now, not under the group it left, and reverting that group doesn't take it back." No change to Related, `README.md` or `ontology.ttl`. |

## Non-functional requirements

None.

## Open questions

None. The feedback above answers how a package taken out of a group relates to that group.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase (classes, files, tables, endpoints, services, frameworks). Everything is in domain language.

**Fixed while checking:** C3: the feedback changes what a package group's plan changes include,
so Package Group and Plan Change are now redefines in **Domain changes**. C5: replaced the internal
names for membership entries with "a package the plan puts into or takes out of the group".
