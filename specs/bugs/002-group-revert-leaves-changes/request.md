# Request: reverting a package group takes back every change listed under it

**Source:** reported directly (bug 002, `symptoms.md` and `root-cause.md` in this folder)

An architect with a plan open takes a package out of a package group (and may also change the
group's ID, name or description), then reverts the group's change. They should get the group back
exactly as it is in the actual state, with every change listed under it gone from the plan. Today a
package taken out of the group keeps its change, and a group that only lost a package can't be
reverted at all.

## Breakdown

1. **How will a planner take back a package group's change?** With Revert Change on the group, from
   the change list, the group box's menu, or the command-line app's `revert`, like any other box. It
   takes back the group's own change and every change listed under the group, after asking with a
   count, as for any box (the rule from request 012, OQ17). **B** (today it leaves out packages
   taken out of the group)
   1. **Which changes are "under" a package group?** Its own change (new ID, name or description),
      each package the plan puts into it, and each package the plan takes out of it. **B** (the
      change list already shows packages taken out under the group, but Revert Change leaves them
      out)
   2. **What happens when the only change is a package taken out of the group?** The group shows
      as "modified", the package is listed under it, and Revert Change on the group puts the package
      back in the group, leaving the plan with no change for either. **B** (today it fails with "The
      plan doesn't change this item or anything inside it.")
   3. **What happens when the group's own change is reverted and a package was also taken out?**
      Both are taken back: the group gets its old details and the package is back in it. **B**
      (today the package's change stays listed under the group, which stays "modified")
2. **How will a planner see which changes belong to a package group?** In the plan's change list,
   where each package the plan takes out of the group is listed under the group, and on the map,
   where the group shows as "modified" when the plan takes a package out of it. **B**
   1. **Does that still hold when the plan also changes the group's ID?** Yes. The package taken out
      is listed under the group, and the group shows "modified" as well as "renamed", whatever ID
      the plan gives the group. **B** (today, after an ID change, the package is listed beside the
      group instead of under it, and the group shows only "renamed")
3. **How will reverting a group's ID change leave its packages?** Each package the plan put into
   the group is taken back out by the same revert (rule 1.1), and no package's change is left
   naming the group's new ID. **A** (this already works; the bug title's guess was wrong)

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
  takes back the Plan Changes that put External Packages into it or took them out of it.
- Policies: a package taken out of a group counts as a change under the group it left, **whatever
  ID** the plan gives that group. Revert Change asks first with a count, as for any box.
- Events: **when** the revert is done, the group and its packages are as in the Actual State, and
  the plan holds no change for them.

**See a group's changes** (2)
- Relationships: the Plan's change list shows a Package Group's Plan Changes under it, and the map
  shows the group's plan status.
- Policies: the group is "modified" **if** the plan puts a package into it or takes one out of it,
  **whatever ID** the plan gives it.

## Domain changes

None. This makes Revert Change and the change list agree on what is under a package group; it
doesn't change what a Package Group or a Plan Change means.

## Non-functional requirements

None.

## Open questions

None. Whether reverting a group should take back a package taken out of it is answered by the
existing rule that reverting a box takes back every change inside it (request 012, OQ17), and by the
change list, which already lists such a package under the group.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase (classes, files, tables, endpoints, services, frameworks). Everything is in domain language.

**Fixed while checking:** C5: replaced the internal names for membership entries with "a package
the plan puts into or takes out of the group".
