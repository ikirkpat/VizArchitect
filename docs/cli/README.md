# VizArchitect command-line app: reference docs

`vizarchitect` lets an AI agent look at and change a VizArchitect system from the command line.
Each run is one command; it prints one JSON answer and exits. These docs are written for agents.

This folder is in the project at `docs/cli/`, and ships beside the `vizarchitect` executable as
`docs/`. `vizarchitect describe` prints its full path as `result.docs.folder`.

## Where to start

1. **The man page**, for the whole app in brief: `vizarchitect man` (roff text),
   `vizarchitect man --json` (inside a JSON answer), or `man vizarchitect` after
   `vizarchitect man --install`. The file is [vizarchitect.1](vizarchitect.1).
2. **A guide** for the task at hand.
3. **The references** when you need the details.

## The docs

| Doc | What it's for |
|---|---|
| [vizarchitect.1](vizarchitect.1) | The man page: commands, options, exit codes, the edit lock, files, examples. |
| [commands.md](commands.md) | Every command: what it does, what it takes, what it prints, how it fails, with an example. |
| [answers-and-failures.md](answers-and-failures.md) | The answer's shape, every result and what its fields mean, the five failure kinds and what to do about each, exit codes, and text forms such as `component:<id>`. |
| [guides/create-a-system.md](guides/create-a-system.md) | Make a new system and add its parts and links. |
| [guides/look-around-the-map.md](guides/look-around-the-map.md) | Move between map levels, open boxes, read lines, find things by name. |
| [guides/change-the-system.md](guides/change-the-system.md) | Make one change, or several in a session; what to do when a change fails. |
| [guides/read-code.md](guides/read-code.md) | Set the code location and code paths, read code, check for problems, find a box's file and line. |
| [guides/plans.md](guides/plans.md) | Start a plan, sketch changes and code under it, see its changes, revert them, and fix changes that no longer line up. |
| [guides/comments.md](guides/comments.md) | Read and answer the comments on a plan: list threads, read one, start one on boxes, lines or inside a box, reply, and change or delete your own notes. |
| [guides/edit-lock.md](guides/edit-lock.md) | How the two apps take turns, sessions, and what to do about a `locked` failure. |

`vizarchitect describe` gives the same command details as `commands.md`, as JSON, straight from
the app.
