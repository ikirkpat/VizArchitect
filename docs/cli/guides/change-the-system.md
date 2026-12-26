# Change the system

Every change command saves to the system folder straight away; there's no unsaved work and no
save command. A change that breaks a rule saves nothing.

## One change

A single change needs no session. It holds the edit lock only while it runs:

```console
$ vizarchitect component add billing --name Billing
{ "ok": true, "result": { "component": { "id": "billing", "name": "Billing" } } }
```

## Several changes: use a session

A session keeps the edit lock between your commands, so the desktop app can't change the system
halfway through your work.

```console
$ vizarchitect lock
{ "ok": true, "result": { "session": "4535b425d0b44d0bb96f5c3d5cd3c368", "since": "2026-12-01T10:00:37.3486599-05:00" } }
$ export VIZARCHITECT_SESSION=4535b425d0b44d0bb96f5c3d5cd3c368
$ vizarchitect system edit --description "Sells things online"
$ vizarchitect component edit payments --new-id pay
{ "ok": true, "result": { "component": { "id": "pay", "name": "Payments" } } }
$ vizarchitect external-system edit stripe --description "Card payments"
$ vizarchitect build-unit remove billing core
{ "ok": true, "result": {} }
$ vizarchitect unlock
{ "ok": true, "result": {} }
```

Pass the token with `--session <token>` instead of the environment variable if you prefer.
Once a session is open, a change **without** its token is refused, even from you:

```console
$ vizarchitect component add payments --name Payments
{ "ok": false, "error": { "kind": "locked", "message": "The command-line app is editing this system (since 10:00).",
  "lock": { "holder": "cli-session", "since": "2026-12-01T10:00:37.3412284-05:00", "machine": "build-box" } } }
```

## Draw the architecture with regions

Make a region, place nodes in it, and connect regions. This draws a Domain circle inside a Ports ring:

```console
$ vizarchitect region add ports --name Ports --shape circle --hollow
$ vizarchitect region add domain --name Domain --shape circle --middle-of ports
$ vizarchitect region place domain component:orders component:billing
$ vizarchitect region add ui --name UI
$ vizarchitect link add region:ui region:ports --source-point dependent-region --target-point needed-region --pattern depends-on
```

The map places regions by itself. Use `region arrange` only when you want one somewhere else. Read
`dropped` in the answer: it lists what the change took out of other regions.

## Edit rules

- An `edit` keeps every field you leave out. An empty value clears an optional field
  (`--description ""`).
- `--new-id` renames an item. A component keeps its build units; an external system's links follow
  it.
- `remove` takes an item's children and links with it: a component's build units, a build unit's
  or external system's links.
- `link remove` removes only links made by hand (`isFromCode: false`).

## When a change fails

| Failure | What happened | What to do |
|---|---|---|
| `rule` | The change breaks a rule; `error.message` says which. Nothing was saved. | Fix the input and run it again. |
| `locked` | Another app holds the edit lock. Nothing was saved. | See [edit-lock.md](edit-lock.md). |
| `usage` | The command line is wrong. Exit code 2. | Check it with `describe`. |

Full list: [../answers-and-failures.md](../answers-and-failures.md#failure-kinds).
