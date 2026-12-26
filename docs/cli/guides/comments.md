# Comments

Comments let people and agents talk about a plan right on its map. A comment starts a thread, and
anyone can reply under it. The desktop user sees the same threads on the map, so this is how you
answer their questions and ask your own.

Comments live in the plan, so every `comment` command needs one. The examples set it once:

```console
$ export VIZARCHITECT_PLAN=add-payments
```

With no plan, a `comment` command fails as `rule`.

## No lock needed

A note is written straight to the plan file. Unlike other changes, it takes no edit lock, so it
works even while the desktop app or a session holds the lock. It also has no `--session` (giving
one fails as `usage`) and nothing to save. You can comment while the desktop user is mid-edit.

## Who you are

A note written from the command line is marked as an agent's (`isAgent: true`) and signed with
your git email, or your login name when git has none. A note from the desktop app has
`isAgent: false`.

You can change or delete only your own notes: those written from the command line under the same
name. Anyone else's note fails as `rule`.

## Find the threads

```console
$ vizarchitect comment list
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": { "threads": [
  { "id": "t-3f9c2a41", "on": ["component:payments"], "author": { "name": "kim@example.com", "isAgent": false }, "replyCount": 0 },
  { "id": "t-77ab0e15", "on": [], "insideWorld": true, "author": { "name": "kim@example.com", "isAgent": false }, "replyCount": 1,
    "lastReplyBy": { "name": "agent@example.com", "isAgent": true } } ] } }
```

Threads come oldest first. Each says where it is (`on`, `inside` or `insideWorld`), who started
it, how many replies it has, and who wrote the last one. There's no note text here; read a thread
with `comment show`. A thread whose boxes and lines are all gone from the plan is left out.

Two options narrow the list:

| Option | Keeps |
|---|---|
| `--waiting` | Threads waiting for an agent: their last note wasn't written by an agent. Start here to see what needs an answer. |
| `--on <box or line>` | Threads on that box or line. |

```console
$ vizarchitect comment list --waiting
$ vizarchitect comment list --on component:payments
```

## Read a thread

```console
$ vizarchitect comment show t-3f9c2a41
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": { "thread": {
  "id": "t-3f9c2a41", "on": ["component:payments"], "notes": [
    { "id": "n-8b10d7e2", "author": { "name": "kim@example.com", "isAgent": false }, "writtenAt": "2026-12-01T09:30:00-05:00",
      "text": "Should this be its own component, or part of **Orders**?" } ] } } }
```

`notes` holds every note, comment first. `text` is Markdown. `editedAt` shows up only on a note
that was edited. Keep the note IDs (`n-…`): `comment edit` and `comment remove` take them.

## Start a thread

Name the boxes and lines the comment is on, and give the text with `--message` (Markdown; it
can't be blank):

```console
$ vizarchitect comment add component:payments --message "I made Payments its own component. See the thread on Orders."
$ vizarchitect comment add component:payments component:orders --message "These two share a database. Is that on purpose?"
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {} }
```

A comment on several boxes and lines is one thread on all of them. The answer is `{}`; run
`comment list` to find the new thread's ID.

Boxes are written the usual way (see
[answers-and-failures.md](../answers-and-failures.md#text-forms)): `system`, `component:<id>`,
`build-unit:<component>/<id>`, `external-system:<id>`, `package:<name>@<version>`,
`package-group:<id>`, `region:<id>`, `node:<owner>#<key>`, or `"<member> step <key>"` for a step in a method
flow.

### On a line

A line is written `line:<pattern id>:<from box>-><to box>`. The pattern ID comes from
`patterns list`; `map show` prints the pattern's name, not its ID. Quote the whole thing, or the
shell reads `>` as a redirect:

```console
$ vizarchitect patterns list
$ vizarchitect comment add "line:calls-out-to:build-unit:orders/api->build-unit:payments/api" --message "Should this call be a queue instead?"
```

### Inside a box, or the world view

`--inside` puts the thread inside a box instead of on it: a note about what's in the box as a
whole. Give exactly one box. With no box at all, the thread goes inside the world view, for
notes about the whole plan:

```console
$ vizarchitect comment add component:payments --inside --message "Everything in here is new."
$ vizarchitect comment add --inside --message "Done: payments sketched. Ready for review."
```

Two boxes with `--inside`, a line with `--inside`, or no box and no `--inside` all fail as
`usage`.

## Reply

```console
$ vizarchitect comment reply t-3f9c2a41 --message "Its own component: it talks to Stripe, and Orders shouldn't."
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {} }
```

The reply goes at the end of the thread. Once you reply, the thread drops off
`comment list --waiting` until someone else writes in it.

## Change or delete your own note

```console
$ vizarchitect comment edit t-3f9c2a41 n-c41e09aa --message "Its own component: it's the only part that talks to Stripe."
$ vizarchitect comment remove t-3f9c2a41 n-c41e09aa
```

`comment edit` replaces the note's text and sets its `editedAt`. `comment remove` deletes the
note. Deleting a thread's comment (its first note) deletes the whole thread, replies and all, so
check `comment show` first.

Both work only on your own notes. A note that isn't yours fails as `rule`, and nothing changes.

## When a command fails

| Failure | Why | What to do |
|---|---|---|
| `rule` | No plan open, a blank message, a thread, note, box or line that isn't in the plan, or a note that isn't yours. `error.message` says which. | Set `--plan`, fix the ID or text, and try again. |
| `usage` | The command line is wrong: `--session` given, a box or line that can't be read, or the wrong targets for `--inside`. | Fix the command line. |

A `comment` command never fails as `locked`.
