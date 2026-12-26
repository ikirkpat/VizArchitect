# Plans

A plan is a set of changes you want to make to a system, kept apart from the system as it is. Use
one to sketch a design (new components, build units, code items, packages, links) before the code
exists. The system itself never changes under a plan; the plan holds only what's different.

## Start a plan

```console
$ vizarchitect plan start add-payments --title "Add payments" --link https://tickets.example/PAY-1
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {
  "id": "add-payments", "title": "Add payments", "links": ["https://tickets.example/PAY-1"], "createdAt": "2026-12-01T09:00:00-05:00", "updatedAt": "2026-12-01T09:00:00-05:00",
  "file": "/home/me/systems/shop/plans/add-payments.vap", "recent": false, "changes": [] } }
$ export VIZARCHITECT_PLAN=add-payments
```

A plan is saved as its own file, `<id>.vap`. By default it goes in the system's plans folder
(`plans/` beside the system file). `--path` puts it somewhere else: give a folder for `<id>.vap`
in it, or a `.vap` file. A file that's already there fails as `rule`.

`plan list` lists the plans in the plans folder, then the plan files outside it that this machine
has used recently (`recent: true`).

## Name a plan

A plan is named by its ID when it's in the plans folder, or by its `.vap` file path wherever it
is. With a `.vap` file and no `--system`, the command opens the system the plan file names; if
that system file isn't there, it fails as `folder`.

The `plan` commands take the plan as their first argument, such as `plan show add-payments` or
`plan show ~/sketches/try-queues.vap`. They ignore `VIZARCHITECT_PLAN`, and giving `--plan` to
one fails as `usage`.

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

In `plan show`, the group shows as a `package-group:<id>` change, with each package the plan put
in it as a `package-in-group:<package name>` change inside it.

## Plan regions

Regions work under a plan too: making one, placing nodes in it, arranging it and connecting it are all
saved in the plan. In `plan show`, a region shows as a `region:<id>` change, with each node the plan put
in it as a `node-in-region:<box>` change inside it.

## See the changes

```console
$ vizarchitect plan show add-payments
```

`result.changes` is the plan's change tree. It follows the map: the system, then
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
$ vizarchitect region revert domain
$ vizarchitect region revert domain --node component:orders
$ vizarchitect plan revert add-payments
```

`package-group revert` drops the group's change and the changes that put packages in it; with
`--package`, only that package's change of group. `region revert` does the same for a region and the nodes
put in it, with `--node`. `plan revert` drops every change in the plan and keeps the plan.

## Change, copy or delete the plan

```console
$ vizarchitect plan edit add-payments --title "Take payments" --description "Card payments through Stripe"
$ vizarchitect plan edit add-payments --new-id take-payments
$ vizarchitect plan copy take-payments ~/sketches
$ vizarchitect plan remove take-payments
```

`plan edit` needs at least one option. `--link` replaces the plan's links with the ones given;
repeat it for several. A new ID renames a plan file named after the old ID.

`plan copy` copies the plan's file to a folder (as `<id>.vap`) or to a `.vap` file. The copy names
the same system, by its path from its new place. It takes no edit lock. A file already at the
target fails as `rule` unless you pass `--overwrite`.

`plan remove` deletes the plan and its file straight away. It never touches the system or other
plans.

## Talk about the plan

People and agents can leave comments on a plan's boxes and lines, and reply to each other. See
[comments.md](comments.md).
