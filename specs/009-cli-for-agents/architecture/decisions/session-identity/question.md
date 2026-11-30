# D8: How are an agent's commands tied to its session?

## Decision (2026-11-30)

Decided: Session token ([session-token.md](session-token.md)).

## What this decision is solving

An agent starts a session with a lock command and ends it with an unlock command (OQ13). Each
command runs as its own process, so later commands must show they belong to the session that holds
the lock, and a command from outside it must be refused (OQ14).

| Today | Where |
|---|---|
| No command-line app | `src/Apps/` |
| The lock record names a `holderId` | D7 |

## Fixed whatever is picked

- `lock` takes the edit lock as a `cli-session` and prints the session's ID; `unlock` lets it go.
- A change command in the session refreshes the session's `lastActivity`.

## The question

> "How does a command say which session it belongs to?"

## Why it matters

Two agents (or an agent and a person at the terminal) could use the command line on one machine.
If any command counted as part of the session, one could change the system under the other's
session.

## Options

| Option | File | Summary |
|---|---|---|
| Session token | [session-token.md](session-token.md) | `lock` prints a token; commands pass it with `--session <token>` or the `VIZARCHITECT_SESSION` environment variable |
| Any command on this machine | [any-command.md](any-command.md) | While a command-line session holds the lock, every command-line change on this machine counts as part of it |

## Recommendation

**Session token.** It's the only option that keeps two agents from writing under each other's
session, and an agent can set the environment variable once. "Any command on this machine" is
simpler and fine if only one agent ever works on a machine at a time.
