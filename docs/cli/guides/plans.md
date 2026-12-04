# Plans

A plan is a set of changes you want to make to a system, kept apart from the system as it is. Use
one to sketch a design (new components, build units, code items, packages, links) before the code
exists. The system itself never changes under a plan; the plan holds only what's different.

## Start a plan

```console
$ vizarchitect system edit --start-plan add-payments --plan-title "Add payments" --plan-link https://tickets.example/PAY-1
{ "ok": true, "planId": "add-payments", "result": { "id": "shop", "name": "Shop", "codeGrouping": "namespace",
  "plan": { "id": "add-payments", "title": "Add payments", "links": ["https://tickets.example/PAY-1"], "createdAt": "2026-12-01T09:00:00-05:00", "updatedAt": "2026-12-01T09:00:00-05:00" } } }
$ export VIZARCHITECT_PLAN=add-payments
```

`system show` lists every plan as `plans`.

## Work under a plan

Pass `--plan <id>` to each command, or set `VIZARCHITECT_PLAN`. `--no-plan` turns it off for one
command. Under a plan:

- **Reads show the system as planned.** Every item carries `planStatus`, such as `["new"]` or
  `["renamed", "moved"]`, and the answer carries `planId`.
- **Changes go into the plan.** `component add`, `link add`, `build-unit edit` and the rest work as
  usual, but the change is saved in the plan, not in the system.
- **Some commands work only under a plan**: `build-unit move`, `code add/edit/move/remove`,
  `package add/edit/remove`, and every `revert`. Without a plan they fail as `rule`.
- Changes still need the edit lock, as in [edit-lock.md](edit-lock.md). Reads never do.

## Plan code

```console
$ vizarchitect code kinds build-unit:orders/api
$ vizarchitect code add build-unit:orders/api Invoice --kind class --parent node:build-unit:orders/api#N:Shop.Orders
$ vizarchitect code add build-unit:orders/api Total --kind method --parent node:build-unit:orders/api#T:Shop.Orders.Invoice --detail returnType=decimal
$ vizarchitect package add Stripe.net --version 45.0.0
```

`code kinds` says which kinds an owner can hold and which `--detail`s each takes.

## Group packages

Package groups work under a plan too. Making, changing or removing a group, and moving packages
in or out of one, are saved in the plan:

```console
$ vizarchitect package-group add payments --name Payments --package Stripe.net
$ vizarchitect package-group join payments Polly
$ vizarchitect package-group leave Polly
```

In `system show`, the group shows as a `package-group:<id>` change, with each package the plan put
in it as a `package-in-group:<package name>` change inside it.

## See the changes

```console
$ vizarchitect system show
```

Under a plan, `result.changes` is the plan's change tree. It follows the map: the system, then
components, build units, namespaces or folders, and types. Each entry has `item`, `kind`, `name`,
`planStatus`, `what` (what a rename or move was from), `level` (the `map show --scope` that shows
it) and `children`. See [answers-and-failures.md](../answers-and-failures.md#plans).

## Focus on the changes

```console
$ vizarchitect map show --scope component:orders --diffs-only
```

With `--diffs-only`, a level shows only what the plan changes or flags, the boxes a line the plan
adds, removes or changes joins to those (one step out, either way), and the boxes holding them. A
box joined to a change only by unchanged lines is left out, and so is a step next to a changed
step in a method flow. Every box shown carries
`hasLeftOutNeighbors`: when it's `true`, a box joined to it was left out; run `map show` without
`--diffs-only` to see it. `flow show --diffs-only` does the same for a method flow. With no plan
open, both fail with `rule`: "Diffs only needs an open plan."

## When a change no longer lines up

The system can change after you plan, for example when code is generated or refreshed. Each time a
plan is read, its changes are checked against the system as it is then. A change that doesn't
line up any more is left out of the planned view, and its item carries `planProblem`:

| `planProblem` | What to do |
|---|---|
| `This already exists in the code.` | Good news: the code has caught up. Revert the change. |
| Any other message, such as an item that's gone | Edit the change so it lines up again, or revert it. |

Nothing in a plan changes on its own.

## Take a change back

Each group has a `revert` that drops the plan's change to one item, and every change inside it:

```console
$ vizarchitect component revert payments
$ vizarchitect link revert component:orders component:payments
$ vizarchitect code revert node:build-unit:orders/api#T:Shop.Orders.Invoice
$ vizarchitect package-group revert payments
$ vizarchitect package-group revert payments --package Polly
$ vizarchitect system revert
```

`package-group revert` drops the group's change and the changes that put packages in it; with
`--package`, only that package's change of group. `system revert` drops every change in the plan.

## Change or delete the plan

```console
$ vizarchitect system edit --plan-title "Take payments" --plan-description "Card payments through Stripe"
$ vizarchitect system edit --plan-new-id take-payments
$ vizarchitect system edit --delete-plan
```

`--plan-link` replaces the plan's links with the ones given; repeat it for several. Deleting a plan
removes it from the system folder straight away. It never touches the system or other plans.
