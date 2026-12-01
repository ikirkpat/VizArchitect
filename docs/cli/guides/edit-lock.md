# The edit lock

The desktop app and the command-line app can work on the same system folder at the same time.
They take turns changing it: **one app at a time holds the system's edit lock, and only that app
can change the system.** Reads never need the lock.

## Who holds it, and when

| Holder (`lock.holder`) | Holds the lock |
|---|---|
| `desktop` | From the desktop user's first unsaved change until they save or discard. With nothing unsaved, the desktop doesn't hold it. |
| `cli-session` | From `vizarchitect lock` until `vizarchitect unlock`, or until 10 minutes pass with no command from the session, or until the desktop user takes it over. |
| `cli-command` | One change command run outside a session, only while it runs. |

The lock is the file `.vizarchitect.lock` in the system folder. Keep it out of version control.
Don't edit or delete it by hand.

## Sessions

```console
$ vizarchitect lock
{ "ok": true, "result": { "session": "4535b425d0b44d0bb96f5c3d5cd3c368", "since": "2026-12-01T10:00:37.3486599-05:00" } }
$ export VIZARCHITECT_SESSION=4535b425d0b44d0bb96f5c3d5cd3c368
  ... change commands ...
$ vizarchitect unlock
{ "ok": true, "result": {} }
```

- Pass the token to every change: `--session <token>`, or `VIZARCHITECT_SESSION`.
- Each command in the session keeps it alive. After 10 minutes with no command it lapses, and
  another app can take the lock. If your work isn't done, start a new session with `lock`.
- While your session is open, the desktop app is read-only, with a banner saying the command-line
  app is editing. Its user can **take over**; your next command in that session then fails with
  `locked`.
- Always `unlock` when you're done, so the desktop user can work.

## When a change is refused: `locked`

```console
$ vizarchitect component add payments --name Payments
{ "ok": false, "error": { "kind": "locked", "message": "The command-line app is editing this system (since 10:00).",
  "lock": { "holder": "cli-session", "since": "2026-12-01T10:00:37.3412284-05:00", "machine": "build-box" } } }
```

Nothing was saved. What to do depends on `error.lock.holder`:

| Holder | What to do |
|---|---|
| `desktop` | The desktop user has unsaved work. You can't take the lock from them. Wait for them to save or discard, then try again. Reads still work. |
| `cli-session` | Is it your session? Pass its token. If you lost the token, wait for it to lapse (10 minutes after its last command), or ask the desktop user to take it over. |
| `cli-command` | Another one-off change is running. Try again in a moment. |

`lock` itself fails the same way while another app holds the lock.

## What the desktop sees

When you change the folder, a desktop app with nothing unsaved reloads the system on its own,
keeping its user's place on the map. Its unsaved work is never in the folder, so you never see
it.
